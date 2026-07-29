# ClassService

Lớp học + ghi danh học viên, đồng bộ RabbitMQ với StudentService, cache Redis. Port **5003** → **ClassDb**. Gateway: `/api/classes`.

## Cấu trúc thư mục

```
ClassService/
├── ClassService.csproj
├── Program.cs
├── appsettings.json
├── README.md
├── Controllers/
│   └── ClassesController.cs        ← api/classes (+ students enroll, import/export)
├── Dto/
│   └── ClassDtos.cs                ← ClassRoomDto/Detail, Create/Update, EnrollStudents
├── Entities/
│   └── ClassRoom.cs                ← ClassRoom + ClassEnrollment
├── Data/
│   ├── ClassDbContext.cs
│   └── DatabaseBootstrap.cs        ← ClassDb, EnsureCreated
├── Repositories/
│   ├── IClassRepository.cs
│   └── ClassRepository.cs          ← CRUD lớp, enroll/unenroll, search
├── Services/
│   ├── IClassAppService.cs
│   └── ClassAppService.cs          ← business + Redis + publish events
├── Messaging/
│   └── Messaging.cs                ← StudentApiClient, cache invalidator, consumers
└── Properties/
    └── launchSettings.json         ← Port 5003
```

## Luồng tổng

`Controller` → `ClassAppService` → `ClassRepository` → `ClassDb`  
Enrich HV: `StudentApiClient` → StudentService (`:5001`)  
Publish/consume: MassTransit → RabbitMQ.

---

## Phân tích Class Diagram

Ký hiệu visibility: `+` public · `-` private · `#` protected · `~` internal · «interface» / «record» / «static». `$` = static, `*` = extension method.

### Sơ đồ tổng quan (Mermaid)

```mermaid
classDiagram
    direction TB

    class ClassesController {
        -IClassAppService _service
        +GetAll() ActionResult
        +GetPaged(int, int, string?) ActionResult
        +Export(string, string?) IActionResult
        +ImportTemplate(string) IActionResult
        +Import(IFormFile, string?) ActionResult
        +GetById(int) ActionResult
        +Create(CreateClassRoomDto) ActionResult
        +Update(int, UpdateClassRoomDto) ActionResult
        +Delete(int) IActionResult
        +EnrollStudents(int, EnrollStudentsDto) ActionResult
        +UnenrollStudent(int, int) IActionResult
        -ResolveFormat(string, string?) TabularFormat$
    }

    class IClassAppService {
        <<interface>>
        +GetAllAsync()
        +GetPagedAsync(PagedQuery)
        +ExportAsync(string?, TabularFormat)
        +GetImportTemplateAsync(TabularFormat)
        +ImportAsync(Stream, TabularFormat)
        +GetDetailAsync(int)
        +CreateAsync(CreateClassRoomDto)
        +UpdateAsync(int, UpdateClassRoomDto)
        +DeleteAsync(int)
        +EnrollStudentsAsync(int, EnrollStudentsDto)
        +UnenrollStudentAsync(int, int)
    }

    class ClassAppService {
        +ImportHeaders string[]$
        -IClassRepository _repository
        -IStudentApiClient _studentApi
        -IPublishEndpoint _publishEndpoint
        -IDistributedCache _cache
        -IClassCacheInvalidator _cacheInvalidator
        -BuildStudentListAsync(ClassRoom)
        -MapToDto(ClassRoom)$
        -MapToDetailDto(ClassRoom, IEnumerable)$
    }

    class IClassRepository {
        <<interface>>
        +GetPagedAsync(int, int, string?)
        +SearchAllAsync(string?)
        +GetAllAsync()
        +GetByIdAsync(int)
        +GetByIdWithEnrollmentsAsync(int)
        +GetByClassCodeAsync(string)
        +CreateAsync(ClassRoom)
        +UpdateAsync(int, ClassRoom)
        +DeleteAsync(int)
        +IsStudentEnrolledAsync(int, int)
        +EnrollStudentAsync(int, int)
        +UnenrollStudentAsync(int, int)
        +GetClassIdByStudentIdAsync(int)
        +GetEnrollmentCountAsync(int)
    }

    class ClassRepository {
        -ClassDbContext _context
        -ApplySearch(IQueryable, string?)$
    }

    class ClassRoom {
        +int Id
        +string ClassCode
        +string Name
        +string? Description
        +string? Department
        +int MaxCapacity
        +DateTime CreatedAt
        +DateTime? UpdatedAt
        +ICollection~ClassEnrollment~ Enrollments
    }

    class ClassEnrollment {
        +int Id
        +int ClassRoomId
        +int StudentId
        +DateTime EnrolledAt
        +ClassRoom ClassRoom
    }

    class ClassDbContext {
        +DbSet~ClassRoom~ ClassRooms
        +DbSet~ClassEnrollment~ ClassEnrollments
        #OnModelCreating(ModelBuilder)
    }

    class DatabaseBootstrap {
        <<static>>
        +ServiceDatabase Database$
        +AddClassDatabase()*
        +InitializeClassDatabaseAsync()*
    }

    class IClassCacheInvalidator {
        <<interface>>
        +InvalidateAsync(int?)
    }
    class ClassCacheInvalidator {
        -IDistributedCache _cache
    }

    class IStudentApiClient {
        <<interface>>
        +GetByIdAsync(int)
        +GetAllAsync()
        +InvalidateAsync(int?)
    }
    class StudentApiClient {
        -HttpClient _http
        -IDistributedCache _cache
    }

    class ExternalStudentDto {
        <<record>>
        +int Id
        +string StudentCode
        +string FullName
        +string Email
        +string? Phone
    }

    class StudentClassChangedConsumer {
        <<consumer>>
        +Consume(ConsumeContext) 
    }
    class StudentDeletedEnrollmentConsumer {
        <<consumer>>
        +Consume(ConsumeContext)
    }

    class ClassRoomDto {
        <<record>>
        +int Id
        +string ClassCode
        +int StudentCount
    }
    class ClassRoomDetailDto {
        <<record>>
        +IEnumerable~ClassStudentDto~ Students
    }
    class ClassStudentDto {
        <<record>>
        +int StudentId
        +DateTime EnrolledAt
    }
    class CreateClassRoomDto {
        <<record>>
        +string ClassCode
        +int MaxCapacity
    }
    class UpdateClassRoomDto {
        <<record>>
        +string ClassCode
        +int MaxCapacity
    }
    class EnrollStudentsDto {
        <<record>>
        +IEnumerable~int~ StudentIds
    }

    ClassesController --> IClassAppService : dependency
    IClassAppService <|.. ClassAppService : realization
    ClassAppService --> IClassRepository : uses
    ClassAppService --> IStudentApiClient : uses
    ClassAppService --> IClassCacheInvalidator : uses
    ClassAppService --> IPublishEndpoint : publishes
    ClassAppService --> IDistributedCache : read-through
    ClassAppService ..> ClassRoom : creates
    ClassAppService ..> ClassRoomDetailDto : maps
    IClassRepository <|.. ClassRepository : realization
    ClassRepository --> ClassDbContext : uses
    ClassDbContext "1" --> "*" ClassRoom : manages
    ClassDbContext "1" --> "*" ClassEnrollment : manages
    ClassRoom "1" *-- "*" ClassEnrollment : composition (cascade)
    DatabaseBootstrap ..> ClassDbContext : configures
    IClassCacheInvalidator <|.. ClassCacheInvalidator : realization
    IStudentApiClient <|.. StudentApiClient : realization
    StudentApiClient ..> ExternalStudentDto : caches
    StudentClassChangedConsumer --> IClassRepository : sync enroll
    StudentClassChangedConsumer --> IClassCacheInvalidator : uses
    StudentDeletedEnrollmentConsumer --> IClassRepository : unenroll
    ClassesController ..> CreateClassRoomDto : receives
    ClassesController ..> ClassRoomDetailDto : returns
```

### Quan hệ tổng hợp

| Quan hệ (UML) | Từ → Đến | Ý nghĩa |
|---------------|----------|---------|
| **Dependency** | `ClassesController` → `IClassAppService` | Controller ủy thác nghiệp vụ |
| **Realization** | `ClassAppService` → `IClassAppService` | Application service |
| **Realization** | `ClassRepository` → `IClassRepository` | Persist lớp + enrollment |
| **Realization** | `ClassCacheInvalidator` → `IClassCacheInvalidator` | Xóa key Redis |
| **Realization** | `StudentApiClient` → `IStudentApiClient` | HTTP + cache StudentService |
| **Composition** | `ClassRoom` ◆— `ClassEnrollment` | Cascade delete; vòng đời enrollment phụ thuộc lớp |
| **Association (EF)** | `ClassDbContext` → `ClassRoom` / `ClassEnrollment` | 2 DbSet |
| **Dependency** | `ClassAppService` → `IPublishEndpoint` | Publish `Class*Event`, `Student(Un)EnrolledEvent` |
| **Dependency** | `ClassAppService` / `StudentApiClient` → `IDistributedCache` | Read-through Redis |
| **Dependency** | Consumers → `IClassRepository`, `IClassCacheInvalidator`, `IStudentApiClient` | Đồng bộ khi nhận event từ Student |
| **Dependency (DTO)** | Controller/Service ↔ DTO records | Request/Response |
| **Uses (Shared)** | Controller → `AppRoles` / `PagedQuery` / `TabularIO` | Role, phân trang, import-export |
| **Generalization** | `ClassesController` → `ControllerBase`; `ClassDbContext` → `DbContext`; Consumers → `IConsumer<T>` | Khung ASP.NET / EF / MassTransit |

---

### 1. `ClassesController` — Presentation

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `ClassesController` |
| **Namespace** | `ClassService.Controllers` |
| **Kế thừa / Stereotype** | `ControllerBase`; `[ApiController]`, `[Route("api/[controller]")]`, `[Authorize]` |

**Thuộc tính**

| Visibility | Tên | Kiểu | Ghi chú |
|------------|-----|------|---------|
| `-` private readonly | `_service` | `IClassAppService` | DI |

**Phương thức**

| Visibility | Signature | Role | Vai trò |
|------------|-----------|------|---------|
| `+` | `GetAll()` | All | List (cache) |
| `+` | `GetPaged(page, pageSize, q)` | All | Phân trang + search |
| `+` | `GetById(int id)` | All | Detail + danh sách HV |
| `+` | `Create(CreateClassRoomDto)` | Admin/Teacher | 201 / 409 |
| `+` | `Update(int, UpdateClassRoomDto)` | Admin/Teacher | 200 / 404 / 409 |
| `+` | `Delete(int)` | Admin/Teacher | 204 |
| `+` | `EnrollStudents(int, EnrollStudentsDto)` | Admin/Teacher | Batch enroll |
| `+` | `UnenrollStudent(int, int)` | Admin/Teacher | 204 |
| `+` | `Export` / `ImportTemplate` / `Import` | Admin | Tabular |
| `-` static | `ResolveFormat(fileName, format?)` | — | Query hoặc đuôi file |

**Mối quan hệ**: Dependency → `IClassAppService`; Dependency → DTO + Shared (`AppRoles`, `PagedQuery`, `TabularFormatParser`). Không đụng Repository / DbContext.

---

### 2. `IClassAppService` / `ClassAppService` — Application

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `IClassAppService` («interface»), `ClassAppService` |
| **Namespace** | `ClassService.Services` |

**Thuộc tính `ClassAppService`**

| Visibility | Tên | Kiểu | Ghi chú |
|------------|-----|------|---------|
| `+` static readonly | `ImportHeaders` | `string[]` | ClassCode, Name, Description, MaxCapacity, Department |
| `-` private readonly | `_repository` | `IClassRepository` | Persist |
| `-` private readonly | `_studentApi` | `IStudentApiClient` | Enrich HV |
| `-` private readonly | `_publishEndpoint` | `IPublishEndpoint` | MassTransit publish |
| `-` private readonly | `_cache` | `IDistributedCache` | Read-through Redis |
| `-` private readonly | `_cacheInvalidator` | `IClassCacheInvalidator` | Xóa cache khi ghi |

**Phương thức public (interface)**

| Visibility | Signature | Kết quả |
|------------|-----------|---------|
| `+` | `GetAllAsync()` | List (cache `classes:all`) |
| `+` | `GetPagedAsync(PagedQuery)` | `PagedResultDto<ClassRoomDto>` |
| `+` | `GetDetailAsync(int)` | `ClassRoomDetailDto?` (cache detail) |
| `+` | `CreateAsync` / `UpdateAsync` / `DeleteAsync` | Persist + publish event + invalidate |
| `+` | `EnrollStudentsAsync(classId, dto)` | Capacity + 1 lớp/HV + `StudentEnrolledEvent` |
| `+` | `UnenrollStudentAsync(classId, studentId)` | Xóa + `StudentUnenrolledEvent` |
| `+` | `ExportAsync` / `GetImportTemplateAsync` / `ImportAsync` | Tabular; import upsert theo `ClassCode` |

**Phương thức private**

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `-` | `BuildStudentListAsync(ClassRoom)` | Join enrollment ↔ `GetAllAsync` HV |
| `-` static | `MapToDto(ClassRoom)` | `StudentCount = Enrollments.Count` |
| `-` static | `MapToDetailDto(ClassRoom, students)` | + `Students[]` |

**Mối quan hệ**: Realization interface; Uses Repository / StudentApi / cache / publish; Creates `ClassRoom`; Maps to DTO.

---

### 3. `ClassRoom` / `ClassEnrollment` — Entities

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `ClassRoom`, `ClassEnrollment` |
| **Namespace** | `ClassService.Entities` |

**`ClassRoom`**

| Visibility | Tên | Kiểu | Ghi chú |
|------------|-----|------|---------|
| `+` | `Id` | `int` | PK identity |
| `+` | `ClassCode` | `string` | unique, max 20 |
| `+` | `Name` | `string` | max 100 |
| `+` | `Description` | `string?` | max 500 |
| `+` | `Department` | `string?` | max 100 |
| `+` | `MaxCapacity` | `int` | default 50 |
| `+` | `CreatedAt` / `UpdatedAt` | `DateTime` / `DateTime?` | UTC |
| `+` | `Enrollments` | `ICollection<ClassEnrollment>` | Navigation 1–N |

**`ClassEnrollment`**

| Visibility | Tên | Kiểu | Ghi chú |
|------------|-----|------|---------|
| `+` | `Id` | `int` | PK |
| `+` | `ClassRoomId` | `int` | FK cascade |
| `+` | `StudentId` | `int` | Logic → StudentService |
| `+` | `EnrolledAt` | `DateTime` | UTC |
| `+` | `ClassRoom` | `ClassRoom` | Navigation ngược |

**Ràng buộc**: unique `(ClassRoomId, StudentId)`; composition cascade. Không method nghiệp vụ.

---

### 4. `IClassRepository` / `ClassRepository` — Persistence

| Visibility | Thành viên | Vai trò |
|------------|------------|---------|
| `-` | `_context : ClassDbContext` | EF context |
| `+` | `GetPagedAsync` / `SearchAllAsync` / `GetAllAsync` | `Include(Enrollments)` + `ApplySearch` |
| `+` | `GetByIdAsync` / `GetByIdWithEnrollmentsAsync` / `GetByClassCodeAsync` | Lookup |
| `+` | `CreateAsync` / `UpdateAsync` / `DeleteAsync` | CUD (Update set `UpdatedAt`) |
| `+` | `IsStudentEnrolledAsync` / `EnrollStudentAsync` / `UnenrollStudentAsync` | Ghi danh |
| `+` | `GetClassIdByStudentIdAsync` | Lớp hiện tại của HV (1 lớp) |
| `+` | `GetEnrollmentCountAsync` | Sĩ số |
| `-` static | `ApplySearch(query, q)` | `WhereApproximate` Code/Name/Description/Department |

**Mối quan hệ**: Realization interface; Association → `ClassDbContext`; operates on `ClassRoom` / `ClassEnrollment`.

---

### 5. `ClassDbContext` / `DatabaseBootstrap`

| Class | Visibility members | Quan hệ |
|-------|-------------------|---------|
| `ClassDbContext` | `+ ClassRooms`, `+ ClassEnrollments`; `# OnModelCreating` (unique `ClassCode`, unique `(ClassRoomId,StudentId)`, cascade) | Extends `DbContext` |
| `DatabaseBootstrap` «static» | `+ Database`, `+ AddClassDatabase`, `+ InitializeClassDatabaseAsync` | Configures → `ClassDb` |

---

### 6. Messaging (`Messaging.cs`)

| Class / Interface | Visibility members | Vai trò |
|-------------------|--------------------|---------|
| `IClassCacheInvalidator` / `ClassCacheInvalidator` | `- _cache`; `+ InvalidateAsync(int?)` | Xóa `classes:all` (+ `detail:{id}`) |
| `IStudentApiClient` / `StudentApiClient` | `- _http`, `- _cache`; `+ GetByIdAsync`, `+ GetAllAsync`, `+ InvalidateAsync` | HTTP Student + cache `ext:student*` |
| `ExternalStudentDto` «record» | Id, StudentCode, FullName, Email, Phone? | Mirror HV |
| `StudentClassChangedConsumer` | `+ Consume(ConsumeContext<StudentClassChangedEvent>)` | Đồng bộ đổi lớp |
| `StudentDeletedEnrollmentConsumer` | `+ Consume(ConsumeContext<StudentDeletedEvent>)` | Gỡ enrollment khi HV xóa |
| `RabbitMqSetup` «static» | `+ AddClassMessaging()*` | Đăng ký consumers + host |

**Sự kiện (Shared.Events)** — publish: `ClassCreatedEvent`, `ClassUpdatedEvent`, `ClassDeletedEvent`, `StudentEnrolledEvent`, `StudentUnenrolledEvent`; consume: `StudentClassChangedEvent`, `StudentDeletedEvent`.

---

### 7. DTO layer (`ClassDtos.cs`)

| Class Name | Stereotype | Attributes chính | Quan hệ |
|------------|------------|------------------|---------|
| `ClassRoomDto` | «record» | Id, ClassCode, Name, Description, Department, MaxCapacity, **StudentCount**, timestamps | Output list |
| `ClassRoomDetailDto` | «record» | như trên + `Students: ClassStudentDto[]` | Output detail (composition) |
| `ClassStudentDto` | «record» | StudentId, StudentCode, FullName, Email, Phone?, EnrolledAt | Nested |
| `CreateClassRoomDto` / `UpdateClassRoomDto` | «record» | ClassCode, Name, Description?, Department?, MaxCapacity | Input |
| `EnrollStudentsDto` | «record» | `StudentIds: IEnumerable<int>` | Input enroll |

Toàn bộ là `+` public, không method.

---

### Ma trận phụ thuộc (tóm tắt)

```
┌──────────────────┐        RabbitMQ (Shared.Events)
│ ClassesController│      ┌──────────────────────────────┐
└────────┬─────────┘      │ StudentClassChangedConsumer  │
         │ «dependency»   │ StudentDeletedEnrollmentCons.│
         ▼                └───────────────┬──────────────┘
┌──────────────────┐                      │
│ IClassAppService │◁···· ClassAppService │ uses
└──────────────────┘         │            ▼
        ┌────────────────────┼─────────────────┬──────────────┐
        ▼                    ▼                 ▼              ▼
 IClassRepository    IStudentApiClient  IClassCacheInvalidator  IPublishEndpoint
        │                    │                 │
        ▼                    ▼                 ▼
 ClassRepository     StudentApiClient    ClassCacheInvalidator → Redis
        │            → StudentService        (classes:all / detail)
        ▼
 ClassDbContext ──▶ ClassRoom ◆──▶ ClassEnrollment
        ▲
 DatabaseBootstrap
```

---

## Các sơ đồ phân tích (UML & User Story)

### 1. Sơ đồ Trình tự — Sequence Diagram

#### 1.1 Ghi danh học viên (`POST /api/classes/{id}/students`)

```mermaid
sequenceDiagram
    autonumber
    actor T as Admin / Teacher
    participant GW as Gateway :5000
    participant C as ClassesController
    participant S as ClassAppService
    participant R as ClassRepository
    participant SA as StudentApiClient
    participant SS as StudentService :5001
    participant Bus as RabbitMQ
    participant Cache as Redis

    T->>GW: POST {id}/students { studentIds }
    GW->>C: forward (role Admin/Teacher)
    C->>S: EnrollStudentsAsync(classId, dto)
    S->>R: GetByIdWithEnrollmentsAsync(classId)
    alt Không tìm thấy lớp
        S-->>C: (null, "Không tìm thấy lớp") → 404
    else Đủ chỗ
        S->>S: Distinct + kiểm tra capacity
        loop mỗi studentId
            S->>R: IsStudentEnrolledAsync?
            S->>SA: GetByIdAsync(studentId)
            SA->>SS: GET api/students/{id} (cache)
            SS-->>SA: ExternalStudentDto | null
            alt HV không tồn tại
                S-->>C: (null, error) → 400
            else OK
                S->>R: GetClassIdByStudentIdAsync (lớp cũ?)
                opt Đang ở lớp khác
                    S->>R: UnenrollStudentAsync(old, studentId)
                end
                S->>R: EnrollStudentAsync(classId, studentId)
                S->>Bus: Publish StudentEnrolledEvent
            end
        end
        S->>Cache: InvalidateAsync(classId)
        S->>S: GetDetailAsync(classId)
        S-->>C: ClassRoomDetailDto
        C-->>T: 200 OK
    end
```

#### 1.2 Đọc chi tiết lớp có cache (`GET /api/classes/{id}`)

```mermaid
sequenceDiagram
    autonumber
    actor Client
    participant C as ClassesController
    participant S as ClassAppService
    participant Cache as Redis
    participant R as ClassRepository
    participant SA as StudentApiClient

    Client->>C: GET /api/classes/{id}
    C->>S: GetDetailAsync(id)
    S->>Cache: GetJson classes:detail:{id}
    alt Cache hit
        Cache-->>S: ClassRoomDetailDto
    else Cache miss
        S->>R: GetByIdWithEnrollmentsAsync(id)
        R-->>S: ClassRoom + Enrollments
        S->>SA: GetAllAsync() (cache ext:students:all)
        SA-->>S: danh sách HV
        S->>S: BuildStudentListAsync + MapToDetailDto
        S->>Cache: SetJson detail (TTL Detail)
    end
    S-->>Client: 200 ClassRoomDetailDto | 404
```

#### 1.3 Đồng bộ đổi lớp từ StudentService (consumer)

```mermaid
sequenceDiagram
    autonumber
    participant SS as StudentService
    participant Bus as RabbitMQ
    participant K as StudentClassChangedConsumer
    participant R as ClassRepository
    participant Cache as Redis

    SS->>Bus: StudentClassChangedEvent {StudentId, Old, New}
    Bus->>K: Consume(event)
    opt OldClassRoomId != null
        K->>R: UnenrollStudentAsync(old, studentId)
    end
    alt NewClassRoomId == null
        K->>Cache: Invalidate(old) + ext:student
    else NewClassRoomId = X
        K->>R: GetClassIdByStudentIdAsync (unenroll nơi khác nếu cần)
        K->>R: EnrollStudentAsync(X, studentId) nếu chưa có
        K->>Cache: Invalidate(new) + Invalidate(old) + ext:student
    end
```

---

### 2. Sơ đồ Hoạt động — Activity Diagram

#### 2.1 Tạo / cập nhật lớp

```mermaid
flowchart TD
    A([Create/Update lớp]) --> B{Role Admin/Teacher?}
    B -->|Không| Z0([403])
    B -->|Có| C[GetByClassCodeAsync]
    C --> D{ClassCode trùng<br/>lớp khác?}
    D -->|Có| Z1([409 Conflict])
    D -->|Không| E{Create hay Update?}
    E -->|Create| F[Repository.CreateAsync]
    E -->|Update| G[Repository.UpdateAsync]
    G --> H{Sĩ số hiện tại ><br/>MaxCapacity mới?}
    H -->|Có| Z2([409 Conflict])
    H -->|Không| I[Publish ClassUpdatedEvent]
    F --> J[Publish ClassCreatedEvent]
    I --> K[InvalidateAsync cache]
    J --> K
    K --> L([200 / 201])
```

#### 2.2 Ghi danh (kiểm tra sức chứa & 1 lớp/HV)

```mermaid
flowchart TD
    A([EnrollStudents]) --> B[GetByIdWithEnrollments]
    B --> C{Lớp tồn tại?}
    C -->|Không| Z0([404])
    C -->|Có| D[Distinct studentIds]
    D --> E{Danh sách rỗng?}
    E -->|Có| Z1([400])
    E -->|Không| F{current + new<br/>≤ MaxCapacity?}
    F -->|Không| Z2([400 hết chỗ])
    F -->|Có| G[Với mỗi studentId]
    G --> H{Đã trong lớp?}
    H -->|Có| G
    H -->|Không| I[StudentApi.GetById]
    I --> J{HV tồn tại?}
    J -->|Không| Z3([400])
    J -->|Có| K{Đang ở lớp khác?}
    K -->|Có| L[Unenroll lớp cũ]
    K -->|Không| M[Enroll + Publish StudentEnrolledEvent]
    L --> M
    M --> G
    G --> N[Invalidate cache + GetDetail]
    N --> O([200 Detail])
```

---

### 3. Sơ đồ Trạng thái — State Machine Diagram

#### 3.1 Vòng đời `ClassEnrollment` (một học viên trong một lớp)

```mermaid
stateDiagram-v2
    [*] --> NotEnrolled

    NotEnrolled --> Enrolled: EnrollStudentAsync\n(API hoặc StudentClassChangedEvent)
    note right of Enrolled
      unique (ClassRoomId, StudentId)
      1 HV ↔ tối đa 1 lớp
    end note

    Enrolled --> Moved: Ghi danh lớp mới\n→ tự unenroll lớp cũ
    Moved --> Enrolled: (ở lớp mới)

    Enrolled --> NotEnrolled: UnenrollStudentAsync\n/ StudentUnenrolledEvent
    Enrolled --> [*]: Xóa lớp (cascade delete)\nhoặc StudentDeletedEvent
```

#### 3.2 Vòng đời `ClassRoom`

```mermaid
stateDiagram-v2
    [*] --> Draft: CreateAsync
    Draft --> Active: INSERT + ClassCreatedEvent
    Draft --> [*]: ClassCode trùng (409)

    Active --> Active: UpdateAsync (ClassUpdatedEvent)\nEnroll/Unenroll (đổi sĩ số)
    Active --> [*]: DeleteAsync\n→ ClassDeletedEvent + cascade enrollments

    note right of Active
      Không giảm MaxCapacity
      dưới sĩ số hiện tại
    end note
```

---

### 4. Sơ đồ Triển khai — Deployment Diagram

```mermaid
flowchart TB
    subgraph ClientNode["Nút Client"]
        Browser["Web / SPA"]
    end

    subgraph EdgeNode["Nút Edge"]
        GW["Gateway YARP :5000<br/>/api/classes/**"]
    end

    subgraph AppNodes["Nút Application"]
        Class["«artifact» ClassService.dll<br/>Kestrel :5003"]
        Student["«artifact» StudentService.dll<br/>Kestrel :5001"]
    end

    subgraph Infra["Nút Hạ tầng"]
        MQ[["RabbitMQ<br/>MassTransit bus"]]
        Redis[("Redis<br/>instance: class")]
    end

    subgraph DataNodes["Nút Data"]
        ClassDb[("SQL Server<br/>ClassDb<br/>ClassRooms / ClassEnrollments")]
        StudentDb[("SQL Server<br/>StudentDb")]
    end

    Browser -->|"JWT Bearer"| GW
    GW -->|"class-cluster"| Class
    Class -->|"HTTP + InternalServiceKey"| Student
    Class -->|"EF Core"| ClassDb
    Class -->|"cache read-through"| Redis
    Class <-->|"publish / consume"| MQ
    Student <-->|"publish / consume"| MQ
    Student --> StudentDb
```

| Node / Artifact | Cổng / tài nguyên |
|-----------------|-------------------|
| Gateway | `:5000` → ClassService |
| ClassService | `:5003` |
| StudentService | `:5001` (`STUDENT_SERVICE_URL`) |
| ClassDb | SQL — `ClassRooms`, `ClassEnrollments` |
| Redis | instance `class` + `ext:student*` |
| RabbitMQ | MassTransit — đồng bộ 2 chiều với Student |

---

### 5. Sơ đồ Thành phần — Component Diagram

```mermaid
flowchart TB
    subgraph Ext["External"]
        FE[Frontend]
        GW[Gateway]
        SS[StudentService]
        MQ[[RabbitMQ]]
        Redis[(Redis)]
        SQL[(ClassDb)]
    end

    subgraph ClassService["«component» ClassService"]
        API["«component» API<br/>ClassesController"]
        App["«component» Application<br/>ClassAppService"]
        Msg["«component» Messaging<br/>StudentApiClient<br/>CacheInvalidator<br/>Consumers"]
        Dal["«component» Persistence<br/>ClassRepository<br/>ClassDbContext"]
        Dto["«component» Contracts<br/>ClassDtos"]
        Ent["«component» Domain<br/>ClassRoom + ClassEnrollment"]
    end

    subgraph SharedComp["«component» Shared"]
        Jwt[JWT / AppRoles]
        Ev[Events]
        Cache[Cache helpers / CacheKeys]
        Tab[ImportExport / Pagination]
    end

    FE --> GW --> API
    API --> App
    API -.-> Jwt
    API -.-> Dto
    App --> Dal
    App --> Msg
    App -.-> Cache
    App -.-> Tab
    App -.-> Ent
    Dal --> Ent
    Dal --> SQL
    Msg --> SS
    Msg --> Redis
    Msg <--> MQ
    Msg -.-> Ev
    App <--> MQ
```

| Thành phần | Trách nhiệm |
|------------|-------------|
| **API** | HTTP, role Admin/Teacher/All |
| **Application** | CRUD, enroll, cache read-through, publish event |
| **Messaging** | Student API + cache, consumers đồng bộ, invalidator |
| **Persistence** | Lớp + enrollment, unique + cascade |
| **Domain / Contracts** | Entity + DTO |

---

### 6. Sơ đồ Đối tượng — Object Diagram (snapshot)

Lớp `CS101` sức chứa 50, vừa ghi danh học viên `HV#7`; hiện có 2 học viên.

```mermaid
classDiagram
    direction LR

    class enrollDto {
        <<object : EnrollStudentsDto>>
        StudentIds = [7]
    }
    class appSvc {
        <<object : ClassAppService>>
    }
    class cs101 {
        <<object : ClassRoom>>
        Id = 1
        ClassCode = "CS101"
        Name = "Nhập môn CNTT"
        MaxCapacity = 50
    }
    class enr1 {
        <<object : ClassEnrollment>>
        Id = 10
        ClassRoomId = 1
        StudentId = 5
    }
    class enr2 {
        <<object : ClassEnrollment>>
        Id = 11
        ClassRoomId = 1
        StudentId = 7
        EnrolledAt = now
    }
    class extStu {
        <<object : ExternalStudentDto>>
        Id = 7
        StudentCode = "SV007"
        FullName = "Trần Thị B"
    }
    class detail {
        <<object : ClassRoomDetailDto>>
        Id = 1
        StudentCount = 2
        Students = [.., ..]
    }
    class evt {
        <<object : StudentEnrolledEvent>>
        ClassId = 1
        ClassCode = "CS101"
        StudentId = 7
        StudentName = "Trần Thị B"
    }

    enrollDto --> appSvc : input
    appSvc --> cs101 : loads
    cs101 *-- enr1 : enrollment
    cs101 *-- enr2 : enrollment (new)
    appSvc --> extStu : validate via StudentApi
    enr2 ..> extStu : StudentId links
    appSvc --> evt : publishes
    appSvc --> detail : returns
    detail ..> cs101 : maps
```

| Object | Điểm nổi bật |
|--------|----------------|
| `cs101` | `MaxCapacity=50`, giữ 2 `ClassEnrollment` (composition) |
| `enr2` | Bản ghi mới, unique `(1, 7)` |
| `extStu` | Chỉ dùng enrich tên/mã — không lưu trong ClassDb |
| `evt` | `StudentEnrolledEvent` đẩy sang RabbitMQ cho Student đồng bộ |

---

### 7. Sơ đồ Use Case — Use Case Diagram

**Hệ thống:** ClassService (lớp học, ghi danh, cache Redis, đồng bộ RabbitMQ)  
**Actors chính:** Người dùng đã login, Giảng viên / Admin.  
**Actors phụ (supporting):** StudentService, Redis, RabbitMQ (và consumer nội bộ nhận event từ Student).

### 7.1 Sơ đồ tổng quan

```mermaid
flowchart TB
    subgraph Actors["Actors"]
        User(["«actor»<br/>Người dùng đã login"])
        Teacher(["«actor»<br/>Giảng viên / Admin"])
        Admin(["«actor»<br/>Admin"])
        Student(["«actor»<br/>StudentService"])
        Redis(["«actor»<br/>Redis"])
        MQ(["«actor»<br/>RabbitMQ"])
    end

    subgraph System["«system» ClassService"]
        UC01(["UC-01 Xem danh sách lớp"])
        UC02(["UC-02 Xem phân trang / tìm kiếm"])
        UC03(["UC-03 Xem chi tiết lớp + học viên"])
        UC04(["UC-04 Tạo lớp"])
        UC05(["UC-05 Cập nhật lớp"])
        UC06(["UC-06 Xóa lớp"])
        UC07(["UC-07 Ghi danh học viên"])
        UC08(["UC-08 Hủy ghi danh học viên"])
        UC09(["UC-09 Export CSV/XLSX"])
        UC10(["UC-10 Tải template import"])
        UC11(["UC-11 Import upsert lớp"])
        UC12(["UC-12 Đồng bộ enrollment từ Student"])
        UC13(["UC-13 Kiểm tra sức khỏe dịch vụ"])
    end

    User --> UC01
    User --> UC02
    User --> UC03

    Teacher --> UC01
    Teacher --> UC02
    Teacher --> UC03
    Teacher --> UC04
    Teacher --> UC05
    Teacher --> UC06
    Teacher --> UC07
    Teacher --> UC08

    Admin --> UC09
    Admin --> UC10
    Admin --> UC11

    Student -.->|event ClassChanged / Deleted| UC12

    UC01 -.->|«include» cache classes:all| Redis
    UC02 -.->|«include» cache paged| Redis
    UC03 -.->|«include» cache detail + enrich HV| Redis
    UC03 -.->|«include» enrich từ Student| Student
    UC04 -.->|«include» ClassCreatedEvent| MQ
    UC05 -.->|«include» ClassUpdatedEvent| MQ
    UC06 -.->|«include» ClassDeletedEvent| MQ
    UC07 -.->|«include» validate Student + chỗ trống| Student
    UC07 -.->|«include» StudentEnrolledEvent| MQ
    UC08 -.->|«include» StudentUnenrolledEvent| MQ
    UC11 -.->|«include»| UC04
    UC11 -.->|«include»| UC05
    UC04 -.->|«include» invalidate cache| Redis
    UC05 -.->|«include» invalidate cache| Redis
    UC06 -.->|«include» invalidate cache| Redis
    UC07 -.->|«include» invalidate cache| Redis
    UC08 -.->|«include» invalidate cache| Redis
```

> Mermaid không có kiểu `usecaseDiagram` chuẩn UML; sơ đồ trên dùng flowchart với stereotype «actor» / «system» / quan hệ `include` / `extend`.

### 7.2 Sơ đồ theo gói chức năng

```mermaid
flowchart LR
    User(["User đã login"])
    Teacher(["Admin/Teacher"])
    Admin(["Admin"])
    Student(["StudentService"])

    subgraph Browse["Gói: Tra cứu lớp"]
        B1([List / paged])
        B2([Chi tiết + danh sách HV])
        B3([Redis read-through])
    end

    subgraph Manage["Gói: Quản trị lớp"]
        M1([Tạo / sửa / xóa])
        M2([ClassCode unique])
        M3([MaxCapacity ≥ sĩ số])
        M4([Publish Class*Event])
    end

    subgraph Enroll["Gói: Ghi danh"]
        E1([Enroll batch])
        E2([1 HV ↔ tối đa 1 lớp])
        E3([Unenroll])
        E4([Publish Enroll/Unenroll])
    end

    subgraph Sync["Gói: Đồng bộ liên service"]
        S1([Consume StudentClassChanged])
        S2([Consume StudentDeleted])
        S3([Import / Export lớp])
    end

    User --> Browse
    Teacher --> Browse
    Teacher --> Manage
    Teacher --> Enroll
    Admin --> S3
    Student --> Sync
    Browse --> B3
    Manage --> M4
    Enroll --> E4
```

### 7.3 Actors

| Actor | Loại | Mô tả |
|-------|------|--------|
| **Người dùng đã login** | Primary | `AppRoles.All`; xem list/paged/detail — không ownership theo userId |
| **Giảng viên / Admin** | Primary | `AppRoles.AdminOrTeacher`; CRUD lớp + enroll/unenroll |
| **Admin** | Primary | Chỉ Admin: import/export/template |
| **StudentService** | Supporting | Validate/enrich học viên; nhận Class*/Enroll events; phát StudentClassChanged / StudentDeleted |
| **Redis** | Supporting | Cache list/paged/detail; invalidate khi ghi |
| **RabbitMQ** | Supporting | MassTransit publish/consume giữa Class ↔ Student |
| **Gateway / Auth** *(ngầm)* | Supporting | JWT edge; tiền điều kiện mọi UC API (trừ `/health`) |

### 7.4 Danh sách Use Case

| ID | Use Case | Actor chính | Include / Extend | API / cơ chế |
|----|----------|-------------|------------------|--------------|
| UC-01 | Xem danh sách lớp | User, Teacher | include → Redis `classes:all` | `GET /api/classes` |
| UC-02 | Xem phân trang / tìm kiếm | User, Teacher | include → Redis paged key; `q` | `GET /api/classes/paged` |
| UC-03 | Xem chi tiết lớp + HV | User, Teacher | include → Redis detail; enrich StudentApiClient | `GET /api/classes/{id}` |
| UC-04 | Tạo lớp | Admin/Teacher | ClassCode unique; ClassCreatedEvent; invalidate cache | `POST /api/classes` |
| UC-05 | Cập nhật lớp | Admin/Teacher | không giảm MaxCapacity dưới sĩ số; ClassUpdatedEvent | `PUT /api/classes/{id}` |
| UC-06 | Xóa lớp | Admin/Teacher | cascade enrollments; ClassDeletedEvent | `DELETE /api/classes/{id}` |
| UC-07 | Ghi danh học viên | Admin/Teacher | validate Student; chỗ trống; 1 lớp/HV; EnrolledEvent | `POST /api/classes/{id}/students` |
| UC-08 | Hủy ghi danh học viên | Admin/Teacher | UnenrolledEvent; invalidate | `DELETE /api/classes/{id}/students/{studentId}` |
| UC-09 | Export CSV/XLSX | Admin | headers ClassCode…Department | `GET /api/classes/export` |
| UC-10 | Tải template import | Admin | — | `GET /api/classes/import-template` |
| UC-11 | Import upsert lớp | Admin | upsert theo ClassCode → UC-04/UC-05 | `POST /api/classes/import` |
| UC-12 | Đồng bộ enrollment từ Student | StudentService *(MQ)* | ClassChanged → chuyển lớp; Deleted → gỡ enrollment | Consumers MassTransit |
| UC-13 | Health check | Ops | SQL + Redis phải OK | `GET /health` |

### 7.5 Quan hệ Include / Extend

| Quan hệ | Từ → Đến | Ý nghĩa |
|---------|----------|---------|
| «include» | UC-01…UC-03 → Redis | Read-through; miss → DB → SetJson |
| «include» | UC-03 → StudentApiClient | Map Enrollment.StudentId → mã/tên/email HV |
| «include» | UC-04…UC-08 → Invalidate cache | Xóa `classes:all` + detail liên quan |
| «include» | UC-04…UC-06 → Class*Event | Notify Student/Notification qua RabbitMQ |
| «include» | UC-07 → Validate capacity | `current + new ≤ MaxCapacity` |
| «include» | UC-07 → 1 lớp/HV | Nếu đã ở lớp khác → Unenroll lớp cũ rồi Enroll |
| «include» | UC-07/UC-08 → Enroll/Unenroll Event | Student cập nhật `ClassRoomId` ngược |
| «include» | UC-11 → UC-04 hoặc UC-05 | Upsert theo `ClassCode` |
| «extend» | UC-12 ← StudentClassChanged | Consumer cập nhật enrollment khi HV đổi lớp bên Student |
| «extend» | UC-12 ← StudentDeleted | Consumer gỡ enrollment khi HV bị xóa |

### 7.6 Ràng buộc nghiệp vụ gắn Use Case

```text
«precondition» mọi UC API (trừ /health, trừ UC-12 consumer)
  └─ JWT hợp lệ HOẶC X-Internal-Service-Key

UC-01…UC-03 Đọc
  └─ Authorize AppRoles.All — lớp dùng chung, không filter theo sub

UC-04…UC-08 Ghi
  └─ Authorize AdminOrTeacher

UC-04 Create
  ├─ ClassCode unique
  └─ MaxCapacity (default 50 khi không set ở entity)

UC-05 Update
  ├─ ClassCode không trùng lớp khác
  └─ MaxCapacity mới ≥ sĩ số hiện tại → Conflict nếu vi phạm

UC-06 Delete
  └─ Cascade xóa ClassEnrollments (EF OnDelete Cascade)

UC-07 Enroll
  ├─ studentIds không rỗng, Distinct
  ├─ Còn chỗ trống
  ├─ Mỗi StudentId phải tồn tại trên StudentService
  ├─ 1 HV ↔ tối đa 1 lớp (tự chuyển)
  └─ Đã trong lớp → skip (idempotent)

UC-09 / UC-10 / UC-11
  └─ Role Admin; import max 10 MB; upsert khóa = ClassCode
     Headers: ClassCode, Name, Description, MaxCapacity, Department

UC-13 Health
  └─ CanConnect SQL + Redis ping — cả hai OK mới healthy
```

---

### 8. User Story Mapping

**Persona:** Quản trị viên (Admin), Giảng viên (Teacher), Người dùng đã đăng nhập (All), StudentService (hệ thống đồng bộ).

```
EPIC: Quản lý lớp học & ghi danh (ClassService)
│
├─ ACTIVITY: Xem lớp
│   ├─ US-01  Là người dùng, tôi muốn xem danh sách lớp (list/paged, tìm kiếm).
│   ├─ US-02  Là người dùng, tôi muốn xem chi tiết lớp kèm danh sách học viên.
│   └─ US-03  Là hệ thống, tôi muốn phản hồi nhanh nhờ cache Redis.
│
├─ ACTIVITY: Quản trị lớp (Admin/Teacher)
│   ├─ US-04  Tạo lớp mới với mã lớp duy nhất.
│   ├─ US-05  Sửa thông tin lớp; không giảm sức chứa dưới sĩ số.
│   └─ US-06  Xóa lớp (cascade xóa ghi danh).
│
├─ ACTIVITY: Ghi danh học viên (Admin/Teacher)
│   ├─ US-07  Ghi danh nhiều học viên một lần, kiểm tra còn chỗ.
│   ├─ US-08  Một học viên chỉ ở tối đa một lớp (tự chuyển lớp).
│   └─ US-09  Hủy ghi danh một học viên khỏi lớp.
│
├─ ACTIVITY: Đồng bộ liên service
│   ├─ US-10  Khi HV đổi lớp bên Student, enrollment bên Class tự cập nhật.
│   ├─ US-11  Khi HV bị xóa bên Student, gỡ khỏi lớp tương ứng.
│   └─ US-12  Class phát event enroll/unenroll để Student cập nhật ngược.
│
└─ ACTIVITY: Nhập/Xuất dữ liệu (Admin)
    ├─ US-13  Export danh sách lớp CSV/XLSX.
    └─ US-14  Import hàng loạt (upsert theo ClassCode) + template.
```

#### MoSCoW

| ID | Story (rút gọn) | Priority | Endpoint / Cơ chế |
|----|-----------------|----------|-------------------|
| US-01 | List / paged / search | Must | `GET /`, `GET /paged` |
| US-02 | Chi tiết + học viên | Must | `GET /{id}` |
| US-03 | Cache Redis | Should | read-through |
| US-04 | Tạo lớp | Must | `POST /` |
| US-05 | Sửa lớp + ràng buộc sức chứa | Must | `PUT /{id}` |
| US-06 | Xóa lớp cascade | Must | `DELETE /{id}` |
| US-07 | Ghi danh batch | Must | `POST /{id}/students` |
| US-08 | 1 lớp/HV, tự chuyển | Must | trong AppService |
| US-09 | Hủy ghi danh | Must | `DELETE /{id}/students/{sid}` |
| US-10 | Sync đổi lớp | Must | `StudentClassChangedConsumer` |
| US-11 | Sync xóa HV | Must | `StudentDeletedEnrollmentConsumer` |
| US-12 | Publish enroll events | Must | MassTransit |
| US-13 | Export | Should | `GET /export` |
| US-14 | Import + template | Should | `POST /import` |

#### Story → Component

```mermaid
flowchart LR
    subgraph Stories
        US07[US-07 Enroll]
        US08[US-08 1 lớp/HV]
        US10[US-10 Sync đổi lớp]
        US05[US-05 Sửa sức chứa]
    end
    subgraph Components
        C[ClassesController]
        S[ClassAppService]
        R[ClassRepository]
        SA[StudentApiClient]
        K[Consumers]
        MQ[[RabbitMQ]]
    end
    US07 --> C --> S
    US07 --> SA
    US07 --> R
    US07 --> MQ
    US08 --> S --> R
    US05 --> S --> R
    US10 --> K --> R
    US10 --> MQ
```

---

## Nguyên lý hoạt động

### 1. Khởi động service

```
EnvLoader.Load()
      │
      ├─ SQL_*, JWT_*, REDIS_*, RabbitMQ:*, STUDENT_SERVICE_URL,
      │  INTERNAL_SERVICE_KEY
      ▼
WebApplicationBuilder
      ├─ AddControllers + JSON camelCase
      ├─ AddSharedJwtAuthentication (JWT / Internal Key)
      ├─ AddAppRedisCache(..., instance "class")
      ├─ AddFrontendCors
      ├─ AddClassDatabase → ClassDbContext → ClassDb
      ├─ AddHttpClient<IStudentApiClient> → StudentService :5001
      │     + InternalServiceKeyHandler
      ├─ AddScoped<IClassRepository, ClassRepository>
      ├─ AddScoped<IClassAppService, ClassAppService>
      ├─ AddSingleton<IClassCacheInvalidator, ClassCacheInvalidator>
      └─ AddClassMessaging → MassTransit + RabbitMQ
            ├─ StudentClassChangedConsumer
            └─ StudentDeletedEnrollmentConsumer
      ▼
InitializeClassDatabaseAsync()  → EnsureCreated (retry)
      ▼
CORS → Authentication → Authorization → Controllers
GET /health  → CanConnectAsync(ClassDb) + Redis ping
```

Health trả `{ status, service, database, redis }` — cả SQL lẫn Redis phải OK.

### 2. Phân quyền

| Hành động | Role |
|-----------|------|
| List / paged / get detail | `AppRoles.All` (đã login) |
| Create / Update / Delete | Admin hoặc Teacher |
| Enroll / Unenroll | Admin hoặc Teacher |
| Export / Import / Template | Admin |

Không có ownership theo userId — lớp là tài nguyên dùng chung theo role.

### 3. Mô hình dữ liệu

```
ClassDb
├── ClassRooms          (Id int, ClassCode unique, MaxCapacity, …)
└── ClassEnrollments    (ClassRoomId FK cascade, StudentId, unique(ClassRoomId,StudentId))
                              │
                              └─ StudentId → StudentService (không FK SQL)
```

Quy tắc nghiệp vụ:

- **1 học viên ↔ tối đa 1 lớp** (`GetClassIdByStudentIdAsync` lấy lớp hiện tại).
- Ghi danh vào lớp mới → tự unenroll lớp cũ (nếu có).
- `MaxCapacity` default **50**; không được giảm dưới sĩ số hiện tại.
- Xóa lớp → cascade xóa enrollments (EF `OnDelete Cascade`).

### 4. CRUD lớp

```
POST /api/classes
        ├─ ClassCode chưa tồn tại
        ├─ Repository.CreateAsync
        ├─ Publish ClassCreatedEvent { ClassId, ClassCode, Name }
        └─ Invalidate cache classes:all (+ detail nếu có)

PUT /api/classes/{id}
        ├─ ClassCode không trùng lớp khác
        ├─ Repository.UpdateAsync
        ├─ Nếu sĩ số > MaxCapacity mới → Conflict
        ├─ Publish ClassUpdatedEvent
        └─ Invalidate classes:all + classes:detail:{id}

DELETE /api/classes/{id}
        ├─ Publish ClassDeletedEvent
        └─ Invalidate cache
```

### 5. Đọc danh sách & chi tiết (Redis)

| Endpoint | Cache key | TTL |
|----------|-----------|-----|
| `GET /api/classes` | `classes:all` | `CacheTtl.List` |
| `GET /api/classes/paged` | `classes:p:{page}:{size}:q:…` | List |
| `GET /api/classes/{id}` | `classes:detail:{id}` | `CacheTtl.Detail` |

Chi tiết:

```
GetDetailAsync(id)
      ├─ cache hit → trả ClassRoomDetailDto
      ├─ GetByIdWithEnrollmentsAsync
      ├─ BuildStudentListAsync
      │     └─ StudentApiClient.GetAllAsync() (cache ext:students:all)
      │           → map Enrollment.StudentId → ClassStudentDto
      └─ cache miss → SetJson detail
```

`StudentCount` = `Enrollments.Count` (không đếm qua StudentService).

### 6. Ghi danh / hủy ghi danh

```
POST /api/classes/{id}/students
Body: { studentIds: int[] }
        │
        ├─ Distinct studentIds; rỗng → 400
        ├─ chỗ trống: current + new ≤ MaxCapacity
        ├─ mỗi studentId:
        │     ├─ đã trong lớp → skip
        │     ├─ StudentApiClient.GetByIdAsync → phải tồn tại
        │     ├─ nếu đang ở lớp khác → Unenroll lớp cũ
        │     ├─ EnrollStudentAsync
        │     └─ Publish StudentEnrolledEvent
        │           { ClassId, ClassCode, ClassName, StudentId, StudentName }
        └─ Invalidate cache → trả Detail mới

DELETE /api/classes/{id}/students/{studentId}
        ├─ UnenrollStudentAsync
        ├─ Publish StudentUnenrolledEvent
        └─ Invalidate cache → 204
```

### 7. Đồng bộ RabbitMQ với StudentService

**Publish (Class → bus)**

| Event | Khi nào |
|-------|---------|
| `ClassCreatedEvent` | Tạo lớp |
| `ClassUpdatedEvent` | Sửa lớp |
| `ClassDeletedEvent` | Xóa lớp |
| `StudentEnrolledEvent` | Ghi danh từ Class API |
| `StudentUnenrolledEvent` | Hủy ghi danh từ Class API |

**Consume (Student → Class)**

```
StudentClassChangedEvent
      ├─ OldClassRoomId ≠ null → Unenroll(old, studentId)
      ├─ NewClassRoomId = null → chỉ invalidate cache
      └─ NewClassRoomId = X
            ├─ unenroll chỗ khác nếu cần
            └─ Enroll(X, studentId) nếu chưa có
      + Invalidate class cache + ext:student cache

StudentDeletedEvent
      ├─ tìm lớp của StudentId → Unenroll
      └─ Invalidate cache
```

Hai phía giữ enrollment nhất quán: đổi lớp từ StudentService cũng cập nhật `ClassEnrollments`.

### 8. Gọi chéo StudentService

```
ClassService
      │  HttpClient + X-Internal-Service-Key
      ▼
StudentService :5001
      GET api/students/{id}
      GET api/students?page=1&pageSize=100   ← lấy items[] cho name map
```

Redis phía Class:

| Key | Việc |
|-----|------|
| `ext:student:{id}` | Cache 1 HV |
| `ext:students:all` | Cache list (pageSize 100) |

`StudentApiClient.InvalidateAsync` xóa các key này khi consumer nhận sự kiện HV đổi/xóa.

### 9. Import / Export

**Headers:** `ClassCode`, `Name`, `Description`, `MaxCapacity`, `Department`

```
Import (Admin, ≤ 10 MB)
      ├─ bắt buộc: ClassCode, Name; MaxCapacity > 0
      ├─ có ClassCode → UpdateAsync
      └─ chưa có     → CreateAsync
           (mỗi lần Create/Update vẫn publish event + invalidate)

Export / Template → TabularIO xlsx|csv
```

### 10. Phân loại lỗi

| Trường hợp | HTTP |
|------------|------|
| Chưa login / JWT invalid | `401` |
| Role không đủ (Teacher/Admin) | `403` |
| Không tìm thấy lớp / HV không trong lớp | `404` |
| Mã lớp trùng / sức chứa < sĩ số | `409 Conflict` |
| Enroll: hết chỗ, HV không tồn tại, list trống | `400` |
| File import sai / trống | `400` |
| Health SQL hoặc Redis lỗi | `503` |

---

## Chi tiết từng file & biến / trường

### `Program.cs`
| Bước | Việc |
|------|------|
| `EnvLoader.Load()` | Đọc `.env` |
| `AddAppRedisCache(..., "class")` | Prefix instance Redis |
| `AddClassDatabase` | `ClassDb` |
| `AddHttpClient<IStudentApiClient>` | Base `STUDENT_SERVICE_URL` / `StudentService:BaseUrl` / `:5001` |
| `AddClassMessaging` | MassTransit consumers |
| `/health` | SQL + Redis write ping |

### `Controllers/ClassesController.cs`
| Action | Route / body | Việc |
|--------|--------------|------|
| `GetAll` | `GET /` | List (cache) |
| `GetPaged` | `?page&pageSize&q` | Phân trang + search |
| `GetById` | `{id}` | Detail + danh sách HV |
| `Create` | `CreateClassRoomDto` | Admin/Teacher → 201 |
| `Update` | `{id}`, `UpdateClassRoomDto` | 200 / 404 / 409 |
| `Delete` | `{id}` | 204 |
| `EnrollStudents` | `{id}/students`, `{ studentIds }` | Batch enroll |
| `UnenrollStudent` | `{id}/students/{studentId}` | 204 |
| `Export` / `Import` / `ImportTemplate` | Admin | Tabular |

`ResolveFormat`: query `format` hoặc đuôi `.csv` / `.xlsx`.

### `Entities/ClassRoom.cs` — `ClassRoom`
| Field | Ý nghĩa |
|-------|---------|
| `Id` | int PK identity |
| `ClassCode` | Mã lớp, unique, max 20 |
| `Name` | Tên lớp, max 100 |
| `Description` | max 500 |
| `Department` | Khoa/bộ môn, max 100 |
| `MaxCapacity` | Sức chứa (default 50) |
| `CreatedAt` / `UpdatedAt` | UTC |
| `Enrollments` | Navigation → `ClassEnrollment` |

### `Entities/ClassRoom.cs` — `ClassEnrollment`
| Field | Ý nghĩa |
|-------|---------|
| `Id` | int PK |
| `ClassRoomId` | FK → ClassRooms (cascade delete) |
| `StudentId` | int từ StudentService (không FK SQL) |
| `EnrolledAt` | UTC lúc ghi danh |
| Unique | `(ClassRoomId, StudentId)` |

### `Dto/ClassDtos.cs`
| Record | Trường chính |
|--------|----------------|
| `ClassRoomDto` | Id, Code, Name, Description, Department, MaxCapacity, **StudentCount**, timestamps |
| `ClassRoomDetailDto` | Như trên + `Students: ClassStudentDto[]` |
| `ClassStudentDto` | StudentId, Code, FullName, Email, Phone, EnrolledAt |
| `CreateClassRoomDto` / `UpdateClassRoomDto` | Code, Name, Description, Department, MaxCapacity |
| `EnrollStudentsDto` | `StudentIds: IEnumerable<int>` |

### `Data/ClassDbContext.cs`
| Cấu hình | Việc |
|----------|------|
| `DbSet ClassRooms` / `ClassEnrollments` | Hai bảng |
| Index unique `ClassCode` | Tránh trùng mã |
| Index unique `(ClassRoomId, StudentId)` | Không ghi danh trùng |
| Cascade delete | Xóa lớp → xóa enrollments |

### `Data/DatabaseBootstrap.cs`
`ServiceDatabase.Class` → `ClassDb`; `EnsureCreated`.

### `Repositories/ClassRepository.cs`
| Method | Cơ chế |
|--------|--------|
| `GetPaged` / `SearchAll` / `GetAll` | `Include(Enrollments)` + `WhereApproximate` (Code, Name, Description, Department) |
| `GetByClassCodeAsync` | Lookup unique |
| `Create` / `Update` / `Delete` | EF SaveChanges; Update set `UpdatedAt` |
| `EnrollStudentAsync` | Insert `ClassEnrollment` |
| `UnenrollStudentAsync` | Xóa theo (classId, studentId) |
| `GetClassIdByStudentIdAsync` | Lớp hiện tại của HV (1 lớp) |
| `GetEnrollmentCountAsync` | Đếm sĩ số |
| `IsStudentEnrolledAsync` | Kiểm tra đã trong lớp |

### `Services/IClassAppService.cs`
Contract: list/paged/detail, CRUD, enroll/unenroll, import/export/template.

### `Services/ClassAppService.cs`
| Thành viên | Việc |
|------------|------|
| `ImportHeaders` | Cột CSV/XLSX cố định |
| `GetAll` / `GetPaged` / `GetDetail` | Read-through Redis |
| `Create` / `Update` / `Delete` | Persist + publish Class*Event + invalidate |
| `EnrollStudentsAsync` | Capacity + Student API + 1 lớp/HV + `StudentEnrolledEvent` |
| `UnenrollStudentAsync` | Xóa + `StudentUnenrolledEvent` |
| `ImportAsync` | Upsert theo `ClassCode` |
| `BuildStudentListAsync` | Join enrollment ↔ StudentApiClient |
| `MapToDto` / `MapToDetailDto` | Entity → DTO |

Deps: `IClassRepository`, `IStudentApiClient`, `IPublishEndpoint`, `IDistributedCache`, `IClassCacheInvalidator`.

### `Messaging/Messaging.cs`
| Thành phần | Việc |
|------------|------|
| `IClassCacheInvalidator` / `ClassCacheInvalidator` | Xóa `classes:all` và `classes:detail:{id}` |
| `IStudentApiClient` / `StudentApiClient` | HTTP Student + cache `ext:student*` |
| `ExternalStudentDto` | Id, StudentCode, FullName, Email, Phone |
| `StudentClassChangedConsumer` | Đồng bộ enrollment khi HV đổi lớp từ Student |
| `StudentDeletedEnrollmentConsumer` | Gỡ enrollment khi HV bị xóa |
| `RabbitMqSetup.AddClassMessaging` | Đăng ký consumers + host RabbitMQ |

### `appsettings.json`
Fallback `StudentService:BaseUrl` = `http://localhost:5001/` (ưu tiên env `STUDENT_SERVICE_URL`).

### `Properties/launchSettings.json`
`applicationUrl`: `http://localhost:5003`.

Chi tiết kiến trúc chung: [`../README.md`](../README.md).
