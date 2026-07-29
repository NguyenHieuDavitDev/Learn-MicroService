# StudentService

Học viên + đồng bộ lớp với ClassService (RabbitMQ) + Redis. Port **5001** → **StudentDb**. Gateway: `/api/students`.

## Cấu trúc thư mục

```
StudentService/
├── StudentService.csproj
├── Program.cs
├── appsettings.json
├── README.md
├── Controllers/
│   └── StudentsController.cs       ← api/students (+ next-code, class-room, import/export)
├── Dto/
│   └── StudentDtos.cs              ← StudentDto, Create/Update, Patch class, NextCode
├── Entities/
│   └── Student.cs                  ← HV + ClassRoomId denormalize Code/Name
├── Data/
│   ├── StudentDbContext.cs
│   └── DatabaseBootstrap.cs        ← StudentDb, EnsureCreated
├── Repositories/
│   ├── IStudentRepository.cs
│   └── StudentRepository.cs        ← CRUD, mã HV, sync class fields
├── Services/
│   ├── IStudentAppService.cs
│   ├── StudentAppService.cs        ← business + Redis + publish events
│   └── StudentCodeGenerator.cs     ← HV001, HV002…
├── Messaging/
│   └── Messaging.cs                ← ClassApiClient, cache invalidator, consumers
└── Properties/
    └── launchSettings.json         ← Port 5001
```

## Luồng tổng

`Controller` → `StudentAppService` → `StudentRepository` → `StudentDb`  
Enrich lớp: `ClassApiClient` → ClassService (`:5003`)  
Publish/consume: MassTransit → RabbitMQ (đồng bộ với Class + Notification).

---

## Phân tích Class Diagram

Ký hiệu visibility: `+` public · `-` private · `#` protected · «interface» / «record» / «static» / «consumer». `$` = static, `*` = extension method.

### Sơ đồ tổng quan

```mermaid
classDiagram
    direction TB

    class StudentsController {
        -IStudentAppService _studentService
        +GetAll() ActionResult
        +GetPaged(...) ActionResult
        +Export(...) IActionResult
        +ImportTemplate(string) IActionResult
        +Import(IFormFile, string?) ActionResult
        +GetNextCode() ActionResult
        +GetById(int) ActionResult
        +Create(CreateStudentDto) ActionResult
        +Update(int, UpdateStudentDto) ActionResult
        +PatchClassRoom(int, UpdateStudentClassRoomDto) ActionResult
        +Delete(int) IActionResult
        -ResolveFormat(string, string?) TabularFormat$
    }

    class IStudentAppService {
        <<interface>>
        +GetAllAsync()
        +GetPagedAsync(PagedQuery)
        +GetByIdAsync(int)
        +GetNextStudentCodeAsync()
        +CreateAsync(CreateStudentDto)
        +UpdateAsync(int, UpdateStudentDto)
        +UpdateClassRoomIdAsync(int, int?)
        +DeleteAsync(int)
        +ExportAsync(string?, TabularFormat)
        +GetImportTemplateAsync(TabularFormat)
        +ImportAsync(Stream, TabularFormat)
    }

    class StudentAppService {
        +ImportHeaders string[]$
        -IStudentRepository _repository
        -IClassApiClient _classApi
        -IPublishEndpoint _publishEndpoint
        -IDistributedCache _cache
        -IStudentCacheInvalidator _cacheInvalidator
        -ResolveClassInfoAsync(int?)
        -MapToDto(Student)$
    }

    class StudentCodeGenerator {
        <<static>>
        -Prefix string$
        +Format(int) string$
        +GetMaxSequence(IEnumerable~string~) int$
        -StudentCodePattern() Regex$
    }

    class IStudentRepository {
        <<interface>>
        +GetPagedAsync(...)
        +SearchAllAsync(string?)
        +GetAllAsync()
        +GetByIdAsync(int)
        +GetByStudentCodeAsync(string)
        +GetNextStudentCodeAsync()
        +CreateAsync(Student)
        +UpdateAsync(int, Student)
        +UpdateClassAssignmentAsync(...)
        +UpdateClassInfoByClassRoomIdAsync(...)
        +ClearClassByClassRoomIdAsync(int)
        +DeleteAsync(int)
    }

    class StudentRepository {
        -StudentDbContext _context
        -ApplySearch(IQueryable, string?)$
    }

    class Student {
        +int Id
        +string StudentCode
        +string FullName
        +string Email
        +string? Phone
        +DateOnly DateOfBirth
        +string? Address
        +int? ClassRoomId
        +string? ClassCode
        +string? ClassName
        +DateTime CreatedAt
        +DateTime? UpdatedAt
    }

    class StudentDbContext {
        +DbSet~Student~ Students
        #OnModelCreating(ModelBuilder)
    }

    class DatabaseBootstrap {
        <<static>>
        +ServiceDatabase Database$
        +string DatabaseName$
        +AddStudentDatabase()*
        +InitializeStudentDatabaseAsync()*
    }

    class IClassApiClient {
        <<interface>>
        +GetByIdAsync(int)
        +GetAllAsync()
        +InvalidateAsync(int)
        +InvalidateAllAsync()
    }

    class ClassApiClient {
        -HttpClient _http
        -IDistributedCache _cache
        -FetchByIdAsync(int)
    }

    class ExternalClassRoomDto {
        <<record>>
        +int Id
        +string ClassCode
        +string Name
    }

    class IStudentCacheInvalidator {
        <<interface>>
        +InvalidateAsync(int?)
    }

    class StudentCacheInvalidator {
        -IDistributedCache _cache
    }

    class RabbitMqSetup {
        <<static>>
        +AddStudentMessaging()*
    }

    class StudentEnrolledSyncConsumer {
        <<consumer>>
        -IStudentRepository _repository
        -IStudentCacheInvalidator _cacheInvalidator
        +Consume(ConsumeContext) Task
    }

    class StudentUnenrolledSyncConsumer {
        <<consumer>>
        -IStudentRepository _repository
        -IStudentCacheInvalidator _cacheInvalidator
        +Consume(ConsumeContext) Task
    }

    class ClassUpdatedSyncConsumer {
        <<consumer>>
        -IStudentRepository _repository
        -IClassApiClient _classApi
        -IStudentCacheInvalidator _cacheInvalidator
        +Consume(ConsumeContext) Task
    }

    class ClassDeletedSyncConsumer {
        <<consumer>>
        -IStudentRepository _repository
        -IClassApiClient _classApi
        -IStudentCacheInvalidator _cacheInvalidator
        +Consume(ConsumeContext) Task
    }

    class StudentDto {
        <<record>>
        +int Id
        +string StudentCode
        +string FullName
        +string Email
        +string? Phone
        +DateOnly DateOfBirth
        +string? Address
        +int? ClassRoomId
        +string? ClassCode
        +string? ClassName
        +DateTime CreatedAt
        +DateTime? UpdatedAt
    }

    class CreateStudentDto {
        <<record>>
        +string? StudentCode
        +string FullName
        +string Email
        +string? Phone
        +DateOnly DateOfBirth
        +string? Address
        +int? ClassRoomId
    }

    class UpdateStudentDto {
        <<record>>
        +string StudentCode
        +string FullName
        +string Email
        +string? Phone
        +DateOnly DateOfBirth
        +string? Address
        +int? ClassRoomId
    }

    class UpdateStudentClassRoomDto {
        <<record>>
        +int? ClassRoomId
    }

    class NextStudentCodeDto {
        <<record>>
        +string StudentCode
    }

    StudentsController --> IStudentAppService : dependency
    IStudentAppService <|.. StudentAppService : realization
    StudentAppService --> IStudentRepository : uses
    StudentAppService --> IClassApiClient : validates class
    StudentAppService --> IStudentCacheInvalidator : invalidates
    StudentAppService ..> Student : creates
    StudentAppService ..> StudentDto : maps
    StudentRepository ..> StudentCodeGenerator : next code
    IStudentRepository <|.. StudentRepository : realization
    StudentRepository --> StudentDbContext : uses
    StudentDbContext "1" --> "*" Student : manages
    DatabaseBootstrap ..> StudentDbContext : configures
    IClassApiClient <|.. ClassApiClient : realization
    ClassApiClient ..> ExternalClassRoomDto : deserializes
    IStudentCacheInvalidator <|.. StudentCacheInvalidator : realization
    StudentEnrolledSyncConsumer --> IStudentRepository : sync
    StudentUnenrolledSyncConsumer --> IStudentRepository : sync
    ClassUpdatedSyncConsumer --> IStudentRepository : bulk update
    ClassDeletedSyncConsumer --> IStudentRepository : clear class
    RabbitMqSetup ..> StudentEnrolledSyncConsumer : registers
    StudentsController ..> CreateStudentDto : receives
    StudentsController ..> StudentDto : returns
```

### Quan hệ tổng hợp

| Quan hệ | Từ → Đến | Ý nghĩa |
|---------|----------|---------|
| **Dependency** | `StudentsController` → `IStudentAppService` | Controller ủy thác CRUD / patch class / import |
| **Realization** | `StudentAppService` → `IStudentAppService` | Business + Redis + publish events |
| **Realization** | `StudentRepository` → `IStudentRepository` | Persist + bulk sync class fields |
| **Realization** | `ClassApiClient` → `IClassApiClient` | HTTP Class + Redis `ext:class*` |
| **Realization** | `StudentCacheInvalidator` → `IStudentCacheInvalidator` | Xóa detail + paged 20/100 |
| **Association (EF)** | `StudentDbContext` → `Student` | Một bảng |
| **Dependency logic** | `ClassRoomId` → ClassService | Không FK SQL; denormalize `ClassCode`/`ClassName` |
| **Publish** | AppService → `IPublishEndpoint` | `StudentCreated/Updated/Deleted/ClassChanged` |
| **Consume** | 4 consumer → Repository | Đồng bộ enrollment / đổi tên lớp / xóa lớp |
| **Uses (Shared)** | Cache → `CacheKeys.Students`, `CacheTtl` | Read-through list/detail |
| **Uses (Shared)** | Controller → `AppRoles` | All đọc; AdminOrTeacher ghi; Admin import |
| **Generalization** | Controller → `ControllerBase`; consumer → `IConsumer<T>` | ASP.NET / MassTransit |

Một HV tối đa một lớp; ClassService giữ enrollment — hai phía đồng bộ qua RabbitMQ.

---

### 1. `StudentsController` — Presentation

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `StudentsController` |
| **Namespace** | `StudentService.Controllers` |
| **Kế thừa / stereotype** | `ControllerBase`; `[ApiController]`, `[Route("api/[controller]")]`, `[Authorize]` |

**Thuộc tính**

| Visibility | Tên | Kiểu |
|------------|-----|------|
| `-` private readonly | `_studentService` | `IStudentAppService` |

**Phương thức**

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `+` | `GetAll` / `GetPaged` / `GetById` | All; paged/detail có Redis |
| `+` | `GetNextCode` | AdminOrTeacher — mã gợi ý HV### |
| `+` | `Create` / `Update` / `Delete` | AdminOrTeacher; mã trùng → `409` |
| `+` | `PatchClassRoom` | Chỉ đổi lớp; **không** publish ClassChanged |
| `+` | `Export` / `Import` / `ImportTemplate` | Admin |
| `-` static | `ResolveFormat` | csv/xlsx |

Không ownership theo userId — tài nguyên đào tạo theo role.

---

### 2. `IStudentAppService` / `StudentAppService` — Application

**Thuộc tính**

| Visibility | Tên | Kiểu | Vai trò |
|------------|-----|------|---------|
| `+` static readonly | `ImportHeaders` | `string[]` | 7 cột CSV/XLSX |
| `-` | `_repository` | `IStudentRepository` | Persistence |
| `-` | `_classApi` | `IClassApiClient` | Validate/enrich lớp |
| `-` | `_publishEndpoint` | `IPublishEndpoint` | MassTransit publish |
| `-` | `_cache` | `IDistributedCache` | Redis read-through |
| `-` | `_cacheInvalidator` | `IStudentCacheInvalidator` | Xóa cache sau ghi |

**Phương thức public (tóm tắt)**

| Visibility | Signature | Cơ chế nổi bật |
|------------|-----------|----------------|
| `+` | `GetPagedAsync` / `GetByIdAsync` | Redis hit/miss |
| `+` | `CreateAsync` | Auto-code nếu trống; publish ClassChanged + Created |
| `+` | `UpdateAsync` | Nếu đổi lớp → ClassChanged; + Updated |
| `+` | `UpdateClassRoomIdAsync` | Patch lớp; **không** publish ClassChanged |
| `+` | `DeleteAsync` | Publish Deleted |
| `+` | `ImportAsync` | Upsert theo StudentCode; ClassCode → Id |

**Private:** `ResolveClassInfoAsync`, `MapToDto`.

---

### 3. `StudentCodeGenerator` — Domain helper

| Visibility | Thành viên | Vai trò |
|------------|------------|---------|
| `-` const | `Prefix` | `"HV"` |
| `+` static | `Format(n)` | `HV{n:D3}` |
| `+` static | `GetMaxSequence(codes)` | Regex `^(HV\|SV)(\d+)$` — chấp nhận legacy `SV` |
| `-` static partial | `StudentCodePattern()` | GeneratedRegex |

---

### 4. `Student` — Domain

| Visibility | Tên | Kiểu | Ràng buộc / ý nghĩa |
|------------|-----|------|---------------------|
| `+` | `Id` | `int` | PK identity |
| `+` | `StudentCode` | `string` | Unique, ≤ 20 |
| `+` | `FullName` / `Email` | `string` | Required, ≤ 100 |
| `+` | `Phone` / `Address` | `string?` | Optional |
| `+` | `DateOfBirth` | `DateOnly` | Bắt buộc |
| `+` | `ClassRoomId` | `int?` | Logic → ClassService |
| `+` | `ClassCode` / `ClassName` | `string?` | Denormalize snapshot |
| `+` | `CreatedAt` / `UpdatedAt` | `DateTime` / `DateTime?` | UTC |

Entity không có method nghiệp vụ.

---

### 5. `IStudentRepository` / `StudentRepository`

| Visibility | Thành viên | Cơ chế |
|------------|------------|--------|
| `-` | `_context` | EF Core |
| `+` | `GetPaged` / `SearchAll` / `GetAll` | Approximate nhiều field; OrderBy CreatedAt DESC |
| `+` | `GetById` / `GetByStudentCode` / `GetNextStudentCode` | Lookup + generator |
| `+` | `Create` / `Update` / `Delete` | CUD |
| `+` | `UpdateClassAssignmentAsync` | Chỉ field lớp |
| `+` | `UpdateClassInfoByClassRoomIdAsync` | Bulk `ExecuteUpdate` Code/Name |
| `+` | `ClearClassByClassRoomIdAsync` | Bulk clear khi lớp bị xóa |
| `-` static | `ApplySearch` | Code/Name/Email/Phone/Address/ClassCode/Name |

---

### 6. Messaging — ClassApiClient, Cache, Consumers

**`ClassApiClient`:** HTTP `:5003` + cache `ext:class:{id}` / `ext:classes:all` (TTL ExternalApi).

**`StudentCacheInvalidator`:** xóa `students:id:{id}`; paged page 1..20 với size 20 và 100 (không kèm `q`).

| Consumer | Event | Hành vi |
|----------|-------|---------|
| `StudentEnrolledSyncConsumer` | `StudentEnrolledEvent` | Set lớp nếu khác hiện tại |
| `StudentUnenrolledSyncConsumer` | `StudentUnenrolledEvent` | Clear nếu đang đúng ClassId |
| `ClassUpdatedSyncConsumer` | `ClassUpdatedEvent` | Bulk cập nhật Code/Name + invalidate class cache |
| `ClassDeletedSyncConsumer` | `ClassDeletedEvent` | Clear mọi HV thuộc lớp |

**`RabbitMqSetup`:** đăng ký 4 consumer + host RabbitMQ.

---

### 7. DTO layer

| Class Name | Stereotype | Vai trò |
|------------|------------|---------|
| `StudentDto` | «record» | Output đầy đủ entity |
| `CreateStudentDto` | «record» | `StudentCode?` + profile + ClassRoomId? |
| `UpdateStudentDto` | «record» | `StudentCode` bắt buộc |
| `UpdateStudentClassRoomDto` | «record» | Chỉ ClassRoomId? |
| `NextStudentCodeDto` | «record» | Mã gợi ý |
| `ExternalClassRoomDto` | «record» | Id, ClassCode, Name từ Class |

---

### Ma trận phụ thuộc

```text
StudentsController
        │
        ▼
IStudentAppService ◁·· StudentAppService
                              │
     ┌────────────┬───────────┼────────────┬──────────────┐
     ▼            ▼           ▼            ▼              ▼
IStudentRepo  IClassApi  IPublishEndpoint  Redis   IStudentCacheInvalidator
     │            │           │
     ▼            ▼           ▼
StudentRepo   ClassApi    RabbitMQ ──▶ ClassService / Notification
     │         (:5003)
     ▼
StudentDbContext ──▶ Student
     ▲                    ▲
DatabaseBootstrap    StudentCodeGenerator
                              ▲
              4 × IConsumer sync từ Class events
```

---

## Các sơ đồ phân tích (UML & User Story)

### 1. Sơ đồ Trình tự — Sequence Diagram

#### 1.1 Tạo học viên có lớp

```mermaid
sequenceDiagram
    autonumber
    actor Teacher as Admin / Teacher
    participant GW as Gateway :5000
    participant C as StudentsController
    participant S as StudentAppService
    participant Cl as ClassApiClient
    participant CS as ClassService :5003
    participant R as StudentRepository
    participant DB as StudentDb
    participant MQ as RabbitMQ
    participant Inv as StudentCacheInvalidator

    Teacher->>GW: POST /api/students + JWT + DTO
    GW->>C: forward
    C->>S: CreateAsync(dto)
    alt StudentCode trống
        S->>R: GetNextStudentCodeAsync → HV###
    end
    S->>R: GetByStudentCodeAsync (unique)
    S->>Cl: GetByIdAsync(ClassRoomId)
    Cl->>CS: GET api/classes/{id} (+ Redis ext:class)
    S->>R: CreateAsync(Student + denormalize Code/Name)
    R->>DB: INSERT
    S->>MQ: Publish StudentClassChangedEvent
    S->>MQ: Publish StudentCreatedEvent
    S->>Inv: InvalidateAsync()
    S-->>Teacher: 201 StudentDto
```

#### 1.2 Đọc paged — cache hit/miss

```mermaid
sequenceDiagram
    autonumber
    actor Client
    participant C as StudentsController
    participant S as StudentAppService
    participant Redis as Redis
    participant R as StudentRepository

    Client->>C: GET /paged?page=1&pageSize=20
    C->>S: GetPagedAsync
    S->>Redis: GetJson(students:p:…)
    alt hit
        Redis-->>S: PagedResultDto
    else miss
        S->>R: GetPagedAsync
        S->>Redis: SetJson(TTL List)
    end
    S-->>Client: 200
```

#### 1.3 Đồng bộ từ Class enroll

```mermaid
sequenceDiagram
    autonumber
    participant CS as ClassService
    participant MQ as RabbitMQ
    participant Cons as StudentEnrolledSyncConsumer
    participant R as StudentRepository
    participant Inv as StudentCacheInvalidator

    CS->>MQ: Publish StudentEnrolledEvent
    MQ->>Cons: Consume
    Cons->>R: GetByIdAsync(StudentId)
    alt ClassRoomId đã = ClassId
        Cons->>Cons: return (no-op)
    else khác
        Cons->>R: UpdateClassAssignmentAsync
        Cons->>Inv: InvalidateAsync(studentId)
    end
```

---

### 2. Sơ đồ Hoạt động — Activity Diagram

#### 2.1 Create / Update / Patch class

```mermaid
flowchart TD
    A([Create / Update / Patch]) --> B{JWT + AdminOrTeacher?}
    B -->|Không| Z0([401 / 403])
    B -->|Có| C{Loại?}

    C -->|Create| D[Resolve mã HV + unique]
    D --> E[ResolveClassInfo]
    E --> F{Lớp OK?}
    F -->|Không| Z1([409 Conflict])
    F -->|Có| G[Insert + denormalize]
    G --> H{Có ClassRoomId?}
    H -->|Có| I[Publish ClassChanged]
    H -->|Không| J[Publish Created]
    I --> J
    J --> K[Invalidate cache]
    K --> L([201])

    C -->|Update| M[Unique code + ResolveClass]
    M --> N[Update fields]
    N --> O{ClassRoomId đổi?}
    O -->|Có| P[Publish ClassChanged]
    O -->|Không| Q[Publish Updated]
    P --> Q
    Q --> K2[Invalidate by id]
    K2 --> R([200])

    C -->|Patch class| S[ResolveClass / clear]
    S --> T[UpdateClassAssignment]
    T --> U[Invalidate — KHÔNG publish ClassChanged]
    U --> V([200])
```

#### 2.2 Import upsert

```mermaid
flowchart TD
    A([POST /import Admin]) --> B[Load ClassApi GetAll → map ClassCode]
    B --> C[Đọc từng dòng]
    C --> D{FullName + Email + DOB?}
    D -->|Không| E[ImportRowError]
    D -->|Có| F{ClassCode?}
    F -->|Có và không tìm thấy| E
    F -->|OK / trống| G{StudentCode đã tồn tại?}
    G -->|Không| H[CreateAsync → created++]
    G -->|Có| I[UpdateAsync → updated++]
    H --> J{Còn dòng?}
    I --> J
    E --> J
    J -->|Có| C
    J -->|Hết| K([200 ImportResult])
```

---

### 3. Sơ đồ Trạng thái — State Machine Diagram

#### 3.1 Vòng đời học viên & lớp

```mermaid
stateDiagram-v2
    [*] --> Unassigned: Create ClassRoomId = null

    Unassigned --> Assigned: Create có lớp / Update / Patch / EnrolledEvent
    Assigned --> Assigned: Đổi lớp (Update ClassChanged)\nhoặc Enrolled sang lớp khác
    Assigned --> Unassigned: Update/Patch clear / UnenrolledEvent / ClassDeleted
    Unassigned --> Deleted: DeleteAsync
    Assigned --> Deleted: DeleteAsync
    Deleted --> [*]: Publish StudentDeletedEvent

    state Assigned {
        [*] --> SnapshotFresh: denormalize Code/Name từ Class API
        SnapshotFresh --> SnapshotStale: Class đổi tên (chưa sync)
        SnapshotStale --> SnapshotFresh: ClassUpdatedEvent bulk update
    }

    note right of Assigned
      PATCH /class-room không publish
      StudentClassChanged → Class enrollment
      có thể lệch nếu chỉ dùng PATCH
    end note
```

| Trạng thái | Ý nghĩa |
|------------|---------|
| **Unassigned** | Chưa thuộc lớp |
| **Assigned** | Có `ClassRoomId` + snapshot Code/Name |
| **SnapshotStale** | Tên lớp đã đổi ở ClassService, chờ event |
| **Deleted** | Hard delete + event cho Class/Notification |

---

### 4. Sơ đồ Triển khai — Deployment Diagram

```mermaid
flowchart TB
    subgraph ClientNode["Nút Client"]
        Browser["Web / SPA — quản lý học viên"]
    end

    subgraph EdgeNode["Nút Edge"]
        GW["Gateway YARP :5000<br/>/api/students/**"]
    end

    subgraph AppNodes["Nút Application"]
        Stu["«artifact» StudentService.dll<br/>Kestrel :5001<br/>+ 4 MassTransit consumers"]
        Cls["«artifact» ClassService.dll :5003"]
        Notif["«artifact» NotificationService :5002"]
    end

    subgraph InfraNodes["Nút Infrastructure"]
        MQ[["RabbitMQ :5672"]]
        Redis[("Redis :6379<br/>instance 'student'")]
    end

    subgraph DataNodes["Nút Data"]
        SDb[("SQL Server<br/>StudentDb<br/>Table: Students")]
    end

    Browser -->|"JWT Bearer"| GW
    GW -->|"student-cluster"| Stu
    Stu -->|"HTTP + Internal Key"| Cls
    Stu -->|"Publish *Event"| MQ
    Cls -->|"Enroll / Class events"| MQ
    MQ -->|"Consume"| Stu
    MQ -->|"Audit"| Notif
    Stu -->|"EF Core"| SDb
    Stu -->|"Read / Invalidate"| Redis
```

| Node | Cổng / tài nguyên |
|------|-------------------|
| Gateway | `:5000` |
| StudentService | `:5001` |
| ClassService | `:5003` |
| Redis | prefix `student` |
| StudentDb | unique `StudentCode`, index `ClassRoomId` |

---

### 5. Sơ đồ Thành phần — Component Diagram

```mermaid
flowchart TB
    subgraph Ext["External"]
        FE[Frontend]
        GW[Gateway]
        ClassSvc[ClassService]
        MQ[[RabbitMQ]]
        Redis[(Redis)]
        SQL[(StudentDb)]
    end

    subgraph StudentService["«component» StudentService"]
        API["«component» API<br/>StudentsController"]
        App["«component» Application<br/>StudentAppService"]
        Code["«component» Domain helper<br/>StudentCodeGenerator"]
        Msg["«component» Messaging<br/>ClassApiClient + 4 consumers"]
        Inv["«component» Cache<br/>StudentCacheInvalidator"]
        Dal["«component» Persistence<br/>StudentRepository"]
        Dom["«component» Domain<br/>Student"]
        Dto["«component» Contracts<br/>StudentDtos"]
    end

    subgraph SharedComp["«component» Shared"]
        Jwt[JWT / AppRoles]
        Events[Events]
        Cache[CacheKeys / CacheTtl]
        Common[ImportExport / Pagination / Search]
    end

    FE --> GW --> API
    API --> App
    API -.-> Jwt
    API -.-> Dto
    App --> Dal --> SQL
    App --> Msg
    Msg --> ClassSvc
    App --> MQ
    MQ --> Msg
    Msg -.-> Events
    App --> Redis
    App --> Inv --> Redis
    Msg --> Inv
    Dal --> Code
    App -.-> Common
    App -.-> Cache
    Dal --> Dom
```

| Thành phần | Trách nhiệm |
|------------|-------------|
| **API** | HTTP theo role; Conflict khi mã trùng |
| **Application** | CRUD, Redis, publish events, import |
| **Messaging** | Class HTTP + sync consumers |
| **Cache** | Invalidate detail + paged phổ biến |
| **Domain helper** | Sinh mã HV### |
| **Persistence** | Unique code, bulk sync class fields |

---

### 6. Sơ đồ Đối tượng — Object Diagram

Snapshot: HV vừa tạo vào lớp K24-A, ClassService sẽ nhận ClassChanged.

```mermaid
classDiagram
    direction LR

    class createDto {
        <<object : CreateStudentDto>>
        StudentCode = null
        FullName = "Trần Thị B"
        Email = "b@example.com"
        ClassRoomId = 7
    }

    class stu1 {
        <<object : Student>>
        Id = 512
        StudentCode = "HV042"
        FullName = "Trần Thị B"
        ClassRoomId = 7
        ClassCode = "K24-A"
        ClassName = "Lập trình C#"
    }

    class classExt {
        <<object : ExternalClassRoomDto>>
        Id = 7
        ClassCode = "K24-A"
        Name = "Lập trình C#"
    }

    class evt1 {
        <<object : StudentClassChangedEvent>>
        StudentId = 512
        OldClassRoomId = null
        NewClassRoomId = 7
    }

    class evt2 {
        <<object : StudentCreatedEvent>>
        StudentId = 512
        StudentCode = "HV042"
        FullName = "Trần Thị B"
    }

    class dto1 {
        <<object : StudentDto>>
        Id = 512
        StudentCode = "HV042"
        ClassCode = "K24-A"
    }

    createDto --> stu1 : creates + auto code
    classExt --> stu1 : denormalize
    stu1 --> evt1 : publish
    stu1 --> evt2 : publish
    stu1 --> dto1 : maps
```

| Object | Điểm nổi bật |
|--------|---------------|
| `stu1` | Mã tự sinh `HV042`; snapshot lớp để list không gọi Class |
| `evt1` | ClassService dùng để cập nhật enrollment |
| `evt2` | NotificationService ghi audit |

---

### 7. User Story Mapping

**Persona:** Admin, Teacher (Giáo vụ), Frontend, ClassService / Notification (consumer).

```text
EPIC: Quản lý học viên & đồng bộ lớp (StudentService)
│
├─ ACTIVITY: Xem học viên
│   ├─ US-01  User đã login xem list / paged / chi tiết.
│   ├─ US-02  Tìm kiếm Approximate theo mã, tên, email, lớp…
│   └─ US-03  List hiển thị ClassCode/Name không cần gọi Class mỗi lần.
│
├─ ACTIVITY: Quản lý hồ sơ HV
│   ├─ US-04  Admin/Teacher tạo HV (tự sinh hoặc nhập mã).
│   ├─ US-05  Sửa thông tin / đổi lớp (publish ClassChanged).
│   ├─ US-06  Patch chỉ đổi lớp (nhanh, không publish ClassChanged).
│   ├─ US-07  Xóa HV (publish Deleted).
│   └─ US-08  Lấy next-code HV###.
│
├─ ACTIVITY: Đồng bộ hệ thống
│   ├─ US-09  Class enroll/unenroll cập nhật ClassRoomId trên Student.
│   ├─ US-10  Đổi tên/xóa lớp → bulk sync / clear snapshot.
│   └─ US-11  Notification nhận audit từ Student* events.
│
├─ ACTIVITY: Import / hiệu năng
│   ├─ US-12  Admin import/export CSV/XLSX.
│   └─ US-13  Redis cache paged + detail; invalidate sau ghi.
│
└─ ACTIVITY: Bảo mật
    └─ US-14  Phân quyền All / AdminOrTeacher / Admin đúng endpoint.
```

#### MoSCoW

| ID | Story | Priority | Endpoint / cơ chế |
|----|-------|----------|-------------------|
| US-01 | List / detail | Must | `GET /`, `/paged`, `/{id}` |
| US-02 | Search | Should | `q` Approximate |
| US-03 | Denormalize lớp | Must | ClassCode/Name |
| US-04 | Create + auto code | Must | `POST /` |
| US-05 | Update + ClassChanged | Must | `PUT /{id}` |
| US-06 | Patch class | Should | `PATCH /{id}/class-room` |
| US-07 | Delete + event | Must | `DELETE /{id}` |
| US-08 | Next code | Must | `GET /next-code` |
| US-09 | Sync enroll | Must | Enrolled/Unenrolled consumers |
| US-10 | Sync class meta | Must | ClassUpdated/Deleted consumers |
| US-11 | Audit | Should | Publish Created/Updated/Deleted |
| US-12 | Import / Export | Should | Admin tabular |
| US-13 | Redis | Should | Cache + invalidator |
| US-14 | Roles | Must | `[Authorize(Roles=…)]` |

Chưa đáp ứng (backlog): PATCH cũng publish ClassChanged; invalidate mọi pageSize/`q`; unique Email; soft delete.

#### Story → Component

```mermaid
flowchart LR
    subgraph Stories
        US04[US-04 Create]
        US09[US-09 Enroll sync]
        US13[US-13 Redis]
        US05[US-05 Update lớp]
    end
    subgraph Components
        C[StudentsController]
        S[StudentAppService]
        Cons[StudentEnrolledSyncConsumer]
        R[StudentRepository]
        Inv[StudentCacheInvalidator]
        Cl[ClassApiClient]
    end

    US04 --> C --> S
    US04 --> Cl
    US04 --> R
    US05 --> S
    US13 --> S --> Inv
    US09 --> Cons --> R
    US09 --> Cons --> Inv
```

---

## Nguyên lý hoạt động

### 1. Khởi động service

```
EnvLoader.Load()
      │
      ├─ SQL_*, JWT_*, REDIS_*, RabbitMQ:*, CLASS_SERVICE_URL,
      │  INTERNAL_SERVICE_KEY
      ▼
WebApplicationBuilder
      ├─ AddControllers + JSON camelCase
      ├─ AddSharedJwtAuthentication (JWT / Internal Key)
      ├─ AddAppRedisCache(..., instance "student")
      ├─ AddFrontendCors
      ├─ AddStudentDatabase → StudentDbContext → StudentDb
      ├─ AddHttpClient<IClassApiClient> → ClassService :5003
      │     + InternalServiceKeyHandler
      ├─ AddScoped<IStudentRepository, StudentRepository>
      ├─ AddScoped<IStudentAppService, StudentAppService>
      ├─ AddSingleton<IStudentCacheInvalidator, StudentCacheInvalidator>
      └─ AddStudentMessaging → MassTransit + RabbitMQ
            ├─ StudentEnrolledSyncConsumer
            ├─ StudentUnenrolledSyncConsumer
            ├─ ClassUpdatedSyncConsumer
            └─ ClassDeletedSyncConsumer
      ▼
InitializeStudentDatabaseAsync()  → EnsureCreated (retry)
      ▼
CORS → Authentication → Authorization → Controllers
GET /health  → CanConnectAsync(StudentDb) + Redis ping
```

Health trả `{ status, service, database, redis }` — SQL hoặc Redis lỗi → `503`.

### 2. Phân quyền

| Hành động | Role |
|-----------|------|
| List / paged / get by id | `AppRoles.All` |
| next-code / Create / Update / Delete / Patch class | Admin hoặc Teacher |
| Export / Import / Template | Admin |

Không có ownership theo userId — học viên là tài nguyên đào tạo theo role.

### 3. Mô hình dữ liệu

```
StudentDb.Students
      ├─ Id (int)
      ├─ StudentCode unique (HV001…)
      ├─ FullName, Email, Phone?, DateOfBirth, Address?
      ├─ ClassRoomId?     → ClassService (không FK SQL)
      ├─ ClassCode? / ClassName?   ← denormalize để list không gọi Class
      └─ CreatedAt / UpdatedAt
```

Một HV có tối đa một `ClassRoomId`. ClassService giữ bảng enrollment; hai phía đồng bộ qua events.

### 4. Mã học viên

```
GET /api/students/next-code
      └─ max(HV|SV + số) trong DB + 1 → Format "HV{n:D3}"
```

Create: `StudentCode` trống → tự sinh; có gửi → kiểm unique.  
`StudentCodeGenerator` nhận cả prefix `HV` (mới) và `SV` (legacy) khi tính sequence.

### 5. CRUD + đổi lớp

```
POST /api/students
      ├─ ResolveClassInfo (ClassApiClient) nếu có ClassRoomId
      ├─ Create + denormalize ClassCode/Name
      ├─ nếu có lớp → Publish StudentClassChangedEvent (Old=null)
      ├─ Publish StudentCreatedEvent
      └─ Invalidate cache

PUT /api/students/{id}
      ├─ StudentCode unique (exclude chính nó)
      ├─ ResolveClassInfo
      ├─ nếu ClassRoomId đổi → StudentClassChangedEvent
      ├─ Publish StudentUpdatedEvent
      └─ Invalidate cache (byId + paged)

PATCH /api/students/{id}/class-room
      ├─ ResolveClassInfo / clear
      ├─ UpdateClassAssignmentAsync
      └─ Invalidate cache
         ⚠ Hiện không publish StudentClassChangedEvent
           (đồng bộ Class enrollment chủ yếu khi đổi qua PUT hoặc từ Class API)

DELETE
      ├─ Publish StudentDeletedEvent
      └─ Invalidate cache
```

### 6. Cache Redis

| Endpoint | Key | TTL |
|----------|-----|-----|
| `GET /paged` | `students:p:{page}:{size}:q:…` | `CacheTtl.List` |
| `GET /{id}` | `students:id:{id}` | `CacheTtl.Detail` |
| `GET /` (all) | **không cache** | — |

Invalidator:

- Xóa `students:id:{id}` nếu có
- Xóa paged `page=1..20` với `pageSize` **20** và **100** (không kèm `q`)

Paged có `q` hoặc pageSize khác có thể stale đến khi TTL hết.

Class HTTP cache (phía Student):

| Key | Việc |
|-----|------|
| `ext:class:{id}` | Một lớp |
| `ext:classes:all` | List lớp |

### 7. Đồng bộ RabbitMQ với ClassService

**Publish (Student → bus)**

| Event | Khi nào |
|-------|---------|
| `StudentCreatedEvent` | Tạo HV |
| `StudentUpdatedEvent` | Sửa HV |
| `StudentDeletedEvent` | Xóa HV |
| `StudentClassChangedEvent` | Create có lớp / Update đổi ClassRoomId |

**Consume (Class / enroll → Student)**

```
StudentEnrolledEvent
      └─ set ClassRoomId/Code/Name nếu khác hiện tại

StudentUnenrolledEvent
      └─ clear lớp nếu ClassRoomId đang = ClassId event

ClassUpdatedEvent
      └─ UpdateClassInfoByClassRoomId (mọi HV cùng lớp) + invalidate class cache

ClassDeletedEvent
      └─ ClearClassByClassRoomId + invalidate
```

ClassService consume `StudentClassChanged` / `StudentDeleted` để cập nhật `ClassEnrollments`. NotificationService ghi audit từ Student*/Enroll* events.

### 8. Gọi chéo ClassService

```
StudentService
      │  HttpClient + X-Internal-Service-Key
      ▼
ClassService :5003
      GET api/classes/{id}     → validate + lấy Code/Name
      GET api/classes          → import map ClassCode → Id
```

Không đi Gateway.

### 9. Import / Export

**Headers:** `StudentCode`, `FullName`, `Email`, `Phone`, `DateOfBirth`, `Address`, `ClassCode`

```
Import (Admin, ≤ 10 MB)
      ├─ bắt buộc: FullName, Email, DateOfBirth (yyyy-MM-dd)
      ├─ ClassCode (optional) → ClassApiClient.GetAll → ClassRoomId
      ├─ có StudentCode và đã tồn tại → UpdateAsync
      └─ không có / chưa có mã → CreateAsync (tự sinh mã nếu trống)

Export: ClassCode (không ClassRoomId)
```

### 10. Phân loại lỗi

| Trường hợp | HTTP |
|------------|------|
| Chưa login | `401` |
| Role không đủ | `403` |
| Không tìm thấy HV | `404` |
| Mã HV trùng | `409 Conflict` |
| Lớp không tồn tại (create/update/patch) | `400` / Conflict tùy action |
| File import sai / trống | `400` |
| Health SQL hoặc Redis lỗi | `503` |

---

## Chi tiết từng file & biến / trường

### `Program.cs`
| Bước | Việc |
|------|------|
| `AddAppRedisCache(..., "student")` | Prefix Redis |
| `AddStudentDatabase` | `StudentDb` |
| `AddHttpClient<IClassApiClient>` | `CLASS_SERVICE_URL` / `:5003` |
| `AddStudentMessaging` | MassTransit consumers |
| `/health` | SQL + Redis write ping |

### `Controllers/StudentsController.cs`
| Action | Route / body | Việc |
|--------|--------------|------|
| `GetAll` | `GET /` | List không cache |
| `GetPaged` | `?page&pageSize&q` | Redis read-through |
| `GetById` | `{id}` | Redis detail |
| `GetNextCode` | `next-code` | Mã gợi ý |
| `Create` / `Update` / `Delete` | Admin/Teacher | CRUD + events |
| `PatchClassRoom` | `{id}/class-room` | Chỉ đổi lớp |
| `Export` / `Import` / `ImportTemplate` | Admin | Tabular |

### `Entities/Student.cs`
| Field | Ý nghĩa |
|-------|---------|
| `Id` | int PK |
| `StudentCode` | Unique, max 20 |
| `FullName` / `Email` | Bắt buộc |
| `Phone` / `Address` | Optional |
| `DateOfBirth` | DateOnly |
| `ClassRoomId` | int? logic Class |
| `ClassCode` / `ClassName` | Snapshot tên lớp |
| `CreatedAt` / `UpdatedAt` | UTC |

### `Dto/StudentDtos.cs`
| Record | Trường chính |
|--------|----------------|
| `StudentDto` | Toàn bộ field entity |
| `CreateStudentDto` | StudentCode? + profile + ClassRoomId? |
| `UpdateStudentDto` | StudentCode bắt buộc + profile + ClassRoomId? |
| `UpdateStudentClassRoomDto` | ClassRoomId? |
| `NextStudentCodeDto` | StudentCode |

### `Data/StudentDbContext.cs`
Unique `StudentCode`; index `ClassRoomId`; max lengths khớp entity.

### `Data/DatabaseBootstrap.cs`
`ServiceDatabase.Student` → `StudentDb`; `EnsureCreated`.

### `Repositories/StudentRepository.cs`
| Method | Cơ chế |
|--------|--------|
| Paged/Search/GetAll | Approximate Code/Name/Email/Phone/Address/ClassCode/Name |
| `GetNextStudentCodeAsync` | Max sequence + Format HV |
| `UpdateClassAssignmentAsync` | Chỉ field lớp |
| `UpdateClassInfoByClassRoomIdAsync` | Bulk ExecuteUpdate Code/Name |
| `ClearClassByClassRoomIdAsync` | Bulk clear khi lớp bị xóa |
| CRUD | EF SaveChanges |

### `Services/StudentCodeGenerator.cs`
| Thành viên | Việc |
|------------|------|
| `Format(n)` | `HV` + 3 chữ số |
| `GetMaxSequence` | Regex `^(HV\|SV)(\d+)$` |

### `Services/IStudentAppService.cs`
Contract: list/paged/detail, next-code, CRUD, patch class, import/export.

### `Services/StudentAppService.cs`
| Thành viên | Việc |
|------------|------|
| `ImportHeaders` | 7 cột cố định |
| `GetPaged` / `GetById` | Redis |
| `Create` / `Update` / `Delete` | Persist + publish + invalidate |
| `UpdateClassRoomIdAsync` | Đổi lớp không publish ClassChanged |
| `ResolveClassInfoAsync` | ClassApiClient.GetById |
| `ImportAsync` | ClassCode → Id; upsert theo StudentCode |

Deps: Repository, ClassApiClient, `IPublishEndpoint`, cache, invalidator.

### `Messaging/Messaging.cs`
| Thành phần | Việc |
|------------|------|
| `ClassApiClient` | HTTP Class + Redis `ext:class*` |
| `StudentCacheInvalidator` | Xóa detail + paged 20/100 |
| `StudentEnrolledSyncConsumer` | Ghi lớp từ Class enroll |
| `StudentUnenrolledSyncConsumer` | Gỡ lớp |
| `ClassUpdatedSyncConsumer` | Đồng bộ tên/mã lớp |
| `ClassDeletedSyncConsumer` | Clear HV thuộc lớp |
| `RabbitMqSetup` | Host RabbitMQ + endpoints |

### `appsettings.json`
Fallback `ClassService:BaseUrl` = `http://localhost:5003/` (ưu tiên env `CLASS_SERVICE_URL`).

### `Properties/launchSettings.json`
`applicationUrl`: `http://localhost:5001`.

Chi tiết kiến trúc chung: [`../README.md`](../README.md).
