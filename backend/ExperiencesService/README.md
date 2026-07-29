# ExperiencesService

Kinh nghiệm làm việc gắn nhân sự. Port **5015** → **ExperiencesDb**. Gateway: `/api/experiences`.

## Cấu trúc thư mục

```
ExperiencesService/
├── ExperiencesService.csproj
├── Program.cs
├── appsettings.json
├── README.md
├── Controllers/
│   └── ExperiencesController.cs    ← api/experiences (+ currentOnly, import/export)
├── Dto/
│   └── ExperienceDtos.cs           ← ExperienceDto, Create/Update
├── Entities/
│   └── Experience.cs
├── Data/
│   ├── ExperiencesDbContext.cs
│   └── DatabaseBootstrap.cs        ← ExperiencesDb, EnsureCreated
├── Repositories/
│   ├── IExperienceRepository.cs
│   └── ExperienceRepository.cs     ← filter staff/current, search, upsert key
├── Services/
│   └── ExperienceAppService.cs     ← validate, CRUD, import/export, map DTO
├── Messaging/
│   └── UsersApiClient.cs           ← HTTP → UsersService :5005
└── Properties/
    └── launchSettings.json         ← Port 5015
```

## Luồng tổng

`Controller` → `ExperienceAppService` → `ExperienceRepository` → `ExperiencesDb`  
Validate / enrich nhân sự: `UsersApiClient` → UsersService (`:5005`).

---

## Phân tích Class Diagram

Ký hiệu visibility: `+` public · `-` private · `#` protected · «interface» / «record» / «static». `$` = static, `*` = extension method.

### Sơ đồ tổng quan

```mermaid
classDiagram
    direction TB

    class ExperiencesController {
        -IExperienceAppService _experiences
        +GetAll(Guid?, bool?) IActionResult
        +GetPaged(int, int, string?, Guid?, bool?) ActionResult
        +Export(string, string?, Guid?, bool?) IActionResult
        +ImportTemplate(string) IActionResult
        +Import(IFormFile, string?) ActionResult
        +GetById(Guid) IActionResult
        +Create(CreateExperienceDto) IActionResult
        +Update(Guid, UpdateExperienceDto) IActionResult
        +Delete(Guid) IActionResult
        -ResolveFormat(string, string?) TabularFormat$
    }

    class IExperienceAppService {
        <<interface>>
        +GetAllAsync(Guid?, bool?)
        +GetPagedAsync(PagedQuery, Guid?, bool?)
        +ExportAsync(string?, TabularFormat, Guid?, bool?)
        +GetImportTemplateAsync(TabularFormat)
        +ImportAsync(Stream, TabularFormat)
        +GetByIdAsync(Guid)
        +CreateAsync(CreateExperienceDto)
        +UpdateAsync(Guid, UpdateExperienceDto)
        +DeleteAsync(Guid)
    }

    class ExperienceAppService {
        +ImportHeaders string[]$
        -IExperienceRepository _experiences
        -IUsersApiClient _users
        -ValidateAsync(...)
        -MapListAsync(List~Experience~)
        -MapOneAsync(Experience)
        -ToDto(Experience, string?) ExperienceDto$
    }

    class IExperienceRepository {
        <<interface>>
        +GetPagedAsync(int, int, string?, Guid?, bool?)
        +SearchAllAsync(string?, Guid?, bool?)
        +GetAllAsync(Guid?, bool?)
        +GetByIdAsync(Guid)
        +GetByStaffWorkplaceStartDateAsync(Guid, string, DateOnly)
        +AddAsync(Experience)
        +UpdateAsync(Experience)
        +DeleteAsync(Guid)
    }

    class ExperienceRepository {
        -ExperiencesDbContext _db
        -ApplyFilters(IQueryable, Guid?, bool?)$
        -ApplySearch(IQueryable, string?)$
    }

    class Experience {
        +Guid Id
        +Guid StaffId
        +string Workplace
        +string Position
        +int IcuExperienceYears
        +DateOnly StartDate
        +DateOnly? EndDate
        +string Description
        +DateTime CreatedAt
    }

    class ExperiencesDbContext {
        +DbSet~Experience~ Experiences
        #OnModelCreating(ModelBuilder)
    }

    class DatabaseBootstrap {
        <<static>>
        +ServiceDatabase Database$
        +string DatabaseName$
        +AddExperiencesDatabase()* 
        +InitializeExperiencesDatabaseAsync()*
    }

    class IUsersApiClient {
        <<interface>>
        +GetByIdAsync(Guid)
        +GetByUsernameAsync(string)
        +GetAllAsync()
        +GetNameMapAsync()
    }

    class UsersApiClient {
        -HttpClient _http
        +GetByIdAsync(Guid)
        +GetByUsernameAsync(string)
        +GetAllAsync()
        +GetNameMapAsync()
    }

    class ExternalUserDto {
        <<record>>
        +Guid Id
        +string Username
        +string FullName
        +string? Email
    }

    class ExperienceDto {
        <<record>>
        +Guid Id
        +Guid StaffId
        +string? StaffFullName
        +string Workplace
        +string Position
        +int IcuExperienceYears
        +DateOnly StartDate
        +DateOnly? EndDate
        +string Description
        +bool IsCurrent
        +int? DurationMonths
        +DateTime CreatedAt
    }

    class CreateExperienceDto {
        <<record>>
        +Guid StaffId
        +string Workplace
        +string Position
        +int IcuExperienceYears
        +DateOnly StartDate
        +DateOnly? EndDate
        +string? Description
    }

    class UpdateExperienceDto {
        <<record>>
        +Guid StaffId
        +string Workplace
        +string Position
        +int IcuExperienceYears
        +DateOnly StartDate
        +DateOnly? EndDate
        +string? Description
    }

    ExperiencesController --> IExperienceAppService : dependency
    IExperienceAppService <|.. ExperienceAppService : realization
    ExperienceAppService --> IExperienceRepository : uses
    ExperienceAppService --> IUsersApiClient : validates / enriches
    ExperienceAppService ..> Experience : creates / updates
    ExperienceAppService ..> ExperienceDto : maps
    IExperienceRepository <|.. ExperienceRepository : realization
    ExperienceRepository --> ExperiencesDbContext : uses
    ExperiencesDbContext "1" --> "*" Experience : manages
    DatabaseBootstrap ..> ExperiencesDbContext : configures
    IUsersApiClient <|.. UsersApiClient : realization
    UsersApiClient ..> ExternalUserDto : deserializes
    ExperiencesController ..> CreateExperienceDto : receives
    ExperiencesController ..> UpdateExperienceDto : receives
    ExperiencesController ..> ExperienceDto : returns
```

### Quan hệ tổng hợp

| Quan hệ | Từ → Đến | Ý nghĩa |
|---------|----------|---------|
| **Dependency** | `ExperiencesController` → `IExperienceAppService` | Controller ủy thác nghiệp vụ |
| **Realization** | `ExperienceAppService` → `IExperienceAppService` | Application service |
| **Realization** | `ExperienceRepository` → `IExperienceRepository` | Data access EF Core |
| **Realization** | `UsersApiClient` → `IUsersApiClient` | HTTP nội bộ tới UsersService |
| **Association (EF)** | `ExperiencesDbContext` → `Experience` | Một context quản lý nhiều kinh nghiệm |
| **Dependency** | AppService → `Experience` / DTO | Tạo, cập nhật và ánh xạ |
| **Dependency logic** | `Experience.StaffId` → User | Tham chiếu cross-service, không có FK SQL |
| **Uses (Shared)** | Controller → `AppRoles`, `CanManageStaff` | Kiểm tra Admin hoặc chủ sở hữu |
| **Uses (Shared)** | AppService/Repository → ImportExport, Pagination, Search | Import/export, phân trang, tìm kiếm |
| **Generalization** | Controller → `ControllerBase`; DbContext → `DbContext` | ASP.NET Core / EF Core |

---

### 1. `ExperiencesController` — Presentation

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `ExperiencesController` |
| **Namespace** | `ExperiencesService.Controllers` |
| **Kế thừa / stereotype** | `ControllerBase`; `[ApiController]`, `[Route("api/experiences")]`, `[Authorize]` |

**Thuộc tính**

| Visibility | Tên | Kiểu |
|------------|-----|------|
| `-` private readonly | `_experiences` | `IExperienceAppService` |

**Phương thức**

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `+` | `GetAll(staffId?, currentOnly?)` | Non-Admin bị ép `staffId = me` |
| `+` | `GetPaged(page, pageSize, q, staffId?, currentOnly?)` | Phân trang, search và filter |
| `+` | `GetById(Guid)` | Chỉ chủ sở hữu hoặc Admin |
| `+` | `Create(CreateExperienceDto)` | Kiểm tra quyền trên `StaffId` |
| `+` | `Update(Guid, UpdateExperienceDto)` | Kiểm tra cả StaffId cũ và mới |
| `+` | `Delete(Guid)` | Hard delete sau ownership check |
| `+` | `Export` / `ImportTemplate` / `Import` | Chỉ Admin |
| `-` static | `ResolveFormat(fileName, format?)` | Query format hoặc phần mở rộng file |

**Mối quan hệ:** phụ thuộc `IExperienceAppService`, DTO và Shared Auth; không gọi Repository/DbContext trực tiếp.

---

### 2. `IExperienceAppService` / `ExperienceAppService` — Application

**Thuộc tính**

| Visibility | Tên | Kiểu | Vai trò |
|------------|-----|------|---------|
| `+` static readonly | `ImportHeaders` | `string[]` | 7 cột CSV/XLSX |
| `-` private readonly | `_experiences` | `IExperienceRepository` | Persistence |
| `-` private readonly | `_users` | `IUsersApiClient` | Validate / enrich nhân sự |

**Phương thức public**

| Visibility | Signature | Kết quả |
|------------|-----------|---------|
| `+` | `GetAllAsync` / `GetPagedAsync` | Filter, map tên nhân sự, trả DTO |
| `+` | `GetByIdAsync(Guid)` | `(ExperienceDto?, Error?)` |
| `+` | `CreateAsync(CreateExperienceDto)` | Validate → tạo entity → persist |
| `+` | `UpdateAsync(Guid, UpdateExperienceDto)` | Validate → cập nhật |
| `+` | `DeleteAsync(Guid)` | Hard delete |
| `+` | `ExportAsync` / `GetImportTemplateAsync` / `ImportAsync` | Tabular; upsert theo staff + workplace + start date |

**Phương thức private**

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `-` | `ValidateAsync(...)` | Staff tồn tại, độ dài, năm ICU, khoảng ngày |
| `-` | `MapListAsync(List<Experience>)` | `GetNameMapAsync` rồi map DTO |
| `-` | `MapOneAsync(Experience)` | Lấy một user để enrich |
| `-` static | `ToDto(Experience, staffName?)` | Tính `IsCurrent`, `DurationMonths` |

**Mối quan hệ:** realization interface; uses Repository + Users client; creates `Experience`; maps `ExperienceDto`.

---

### 3. `Experience` — Entity

| Visibility | Thuộc tính | Kiểu | Ghi chú |
|------------|------------|------|---------|
| `+` | `Id` | `Guid` | PK |
| `+` | `StaffId` | `Guid` | Logic → Users/UserProfiles |
| `+` | `Workplace` | `string` | 1–150 ký tự |
| `+` | `Position` | `string` | 1–100 ký tự |
| `+` | `IcuExperienceYears` | `int` | ≥ 0; cột `ICUExperienceYears` |
| `+` | `StartDate` | `DateOnly` | Ngày bắt đầu |
| `+` | `EndDate` | `DateOnly?` | null = đang làm |
| `+` | `Description` | `string` | ≤ 500 |
| `+` | `CreatedAt` | `DateTime` | UTC |

Entity không có method nghiệp vụ. `IsCurrent` và `DurationMonths` chỉ được tính khi map DTO.

---

### 4. `IExperienceRepository` / `ExperienceRepository` — Persistence

| Visibility | Thành viên | Vai trò |
|------------|------------|---------|
| `-` | `_db : ExperiencesDbContext` | EF context |
| `+` | `GetAllAsync` / `GetPagedAsync` / `SearchAllAsync` | Filter + search + sort |
| `+` | `GetByIdAsync(Guid)` | Lookup PK |
| `+` | `GetByStaffWorkplaceStartDateAsync(...)` | Khóa upsert import |
| `+` | `AddAsync` / `UpdateAsync` / `DeleteAsync` | CUD |
| `-` static | `ApplyFilters` | StaffId; `currentOnly=true` → `EndDate == null` |
| `-` static | `ApplySearch` | Approximate Workplace/Position/Description |

**Mối quan hệ:** realization interface; association với `ExperiencesDbContext`; thao tác `Experience`.

---

### 5. `ExperiencesDbContext` / `DatabaseBootstrap`

| Class | Members | Quan hệ |
|-------|---------|---------|
| `ExperiencesDbContext` | `+ Experiences`; `# OnModelCreating` | Quản lý bảng `Experiences`; index StaffId, StartDate, composite upsert |
| `DatabaseBootstrap` «static» | `+ Database`, `+ DatabaseName`, `+ AddExperiencesDatabase`, `+ InitializeExperiencesDatabaseAsync` | Cấu hình `ExperiencesDb` |

---

### 6. `IUsersApiClient` / `UsersApiClient` — Messaging

| Visibility | Thành viên | HTTP / hành vi |
|------------|------------|----------------|
| `-` | `_http : HttpClient` | Base URL UsersService `:5005` + Internal Key |
| `+` | `GetByIdAsync(Guid)` | `GET api/users/{id}` |
| `+` | `GetAllAsync()` | `GET api/users` |
| `+` | `GetByUsernameAsync(string)` | Lọc list, ignore case |
| `+` | `GetNameMapAsync()` | `Id → FullName` |
| «record» | `ExternalUserDto` | Id, Username, FullName, Email? |

Lỗi HTTP được chuyển thành `null` / `[]`, không ném ra AppService.

---

### 7. DTO layer

| Class Name | Stereotype | Thuộc tính chính | Quan hệ |
|------------|------------|------------------|---------|
| `ExperienceDto` | «record» | Entity + StaffFullName, IsCurrent, DurationMonths | Output API |
| `CreateExperienceDto` | «record» | StaffId, Workplace, Position, IcuYears, dates, Description | Input create |
| `UpdateExperienceDto` | «record» | Cùng cấu trúc Create | Input update |

Tất cả primary-constructor properties là `+` public.

---

### Ma trận phụ thuộc

```text
ExperiencesController
        │
        ▼
IExperienceAppService ◁·· ExperienceAppService
                               │
               ┌───────────────┴───────────────┐
               ▼                               ▼
      IExperienceRepository             IUsersApiClient
               │                               │
               ▼                               ▼
      ExperienceRepository              UsersApiClient
               │                        → UsersService :5005
               ▼
      ExperiencesDbContext ──▶ Experience
               ▲
        DatabaseBootstrap
```

---

## Các sơ đồ phân tích (UML & User Story)

### 1. Sơ đồ Trình tự — Sequence Diagram

#### 1.1 Tạo kinh nghiệm

```mermaid
sequenceDiagram
    autonumber
    actor User as Nhân viên / Admin
    participant GW as Gateway :5000
    participant C as ExperiencesController
    participant S as ExperienceAppService
    participant U as UsersApiClient
    participant US as UsersService :5005
    participant R as ExperienceRepository
    participant DB as ExperiencesDb

    User->>GW: POST /api/experiences + JWT + DTO
    GW->>C: forward
    C->>C: CanManageStaff(dto.StaffId)?
    alt Không có quyền
        C-->>User: 403 Forbid
    else Có quyền
        C->>S: CreateAsync(dto)
        S->>U: GetByIdAsync(StaffId)
        U->>US: GET api/users/{id} + Internal Key
        US-->>U: ExternalUserDto | lỗi
        S->>S: Validate workplace/position/ICU/dates/description
        alt Validate fail
            S-->>C: error
            C-->>User: 400 Bad Request
        else Hợp lệ
            S->>R: AddAsync(new Experience)
            R->>DB: INSERT
            S->>U: GetByIdAsync (enrich FullName)
            S-->>C: ExperienceDto
            C-->>User: 201 Created
        end
    end
```

#### 1.2 Đọc danh sách phân trang

```mermaid
sequenceDiagram
    autonumber
    actor Client
    participant C as ExperiencesController
    participant S as ExperienceAppService
    participant R as ExperienceRepository
    participant U as UsersApiClient

    Client->>C: GET /paged?page&pageSize&q&staffId&currentOnly
    alt Non-Admin
        C->>C: staffId := me
    end
    C->>S: GetPagedAsync(query, staffId, currentOnly)
    S->>R: GetPagedAsync(...)
    R-->>S: items, total
    S->>U: GetNameMapAsync()
    U-->>S: Id → FullName
    S->>S: ToDto (IsCurrent + DurationMonths)
    S-->>Client: 200 PagedResultDto
```

#### 1.3 Import upsert

```mermaid
sequenceDiagram
    autonumber
    actor Admin
    participant C as ExperiencesController
    participant S as ExperienceAppService
    participant U as UsersApiClient
    participant R as ExperienceRepository

    Admin->>C: POST /import (.csv/.xlsx)
    C->>S: ImportAsync(stream, format)
    loop Mỗi dòng
        S->>S: Parse required fields + dates
        S->>U: GetByUsernameAsync(StaffUsername)
        alt User hoặc dữ liệu không hợp lệ
            S->>S: errors.Add(ImportRowError)
        else Hợp lệ
            S->>R: GetByStaffWorkplaceStartDateAsync
            alt Chưa có
                S->>S: CreateAsync
            else Đã có
                S->>S: UpdateAsync
            end
        end
    end
    S-->>Admin: ImportResult {created, updated, skipped, errors}
```

---

### 2. Sơ đồ Hoạt động — Activity Diagram

#### 2.1 Tạo / cập nhật

```mermaid
flowchart TD
    A([Create / Update]) --> B{JWT hợp lệ?}
    B -->|Không| Z0([401])
    B -->|Có| C{CanManageStaff<br/>StaffId cũ và mới?}
    C -->|Không| Z1([403])
    C -->|Có| D[ValidateAsync]
    D --> E{Staff tồn tại?<br/>Workplace 1–150?<br/>Position 1–100?<br/>ICU years ≥ 0?<br/>End ≥ Start?<br/>Description ≤ 500?}
    E -->|Fail| Z2([400])
    E -->|OK| F{Create hay Update?}
    F -->|Create| G[New Guid + CreatedAt + AddAsync]
    F -->|Update| H[Gán field + UpdateAsync]
    G --> I[MapOneAsync + StaffFullName]
    H --> I
    I --> J([201 / 200])
```

#### 2.2 Lọc kinh nghiệm hiện tại

```mermaid
flowchart TD
    A([GET list / paged]) --> B{Admin?}
    B -->|Không| C[staffId := me]
    B -->|Có| D[Giữ staffId query]
    C --> E{currentOnly == true?}
    D --> E
    E -->|Có| F[WHERE EndDate IS NULL]
    E -->|Không| G[Không lọc trạng thái]
    F --> H[Sort StartDate DESC, Workplace]
    G --> H
    H --> I[Enrich FullName + tính DurationMonths]
    I --> J([200])
```

---

### 3. Sơ đồ Trạng thái — State Machine Diagram

Không có cột status riêng. Trạng thái được suy ra từ `EndDate`.

```mermaid
stateDiagram-v2
    [*] --> Creating: CreateAsync
    Creating --> Current: EndDate = null
    Creating --> Completed: EndDate >= StartDate
    Creating --> [*]: Validate fail

    Current --> Completed: Update đặt EndDate
    Completed --> Current: Update xóa EndDate
    Current --> Current: Update workplace/position/description
    Completed --> Completed: Update khoảng ngày hợp lệ

    Current --> [*]: DeleteAsync
    Completed --> [*]: DeleteAsync

    note right of Current
      IsCurrent = true
      DurationMonths tính đến today
    end note

    note right of Completed
      IsCurrent = false
      DurationMonths tính đến EndDate
    end note
```

| Trạng thái | Điều kiện | DTO |
|------------|-----------|-----|
| **Current** | `EndDate == null` | `IsCurrent=true` |
| **Completed** | `EndDate != null && EndDate >= StartDate` | `IsCurrent=false` |
| **Deleted** | Hard delete | Không còn trong DB |

---

### 4. Sơ đồ Triển khai — Deployment Diagram

```mermaid
flowchart TB
    subgraph ClientNode["Nút Client"]
        Browser["Web / SPA / CV Profile"]
    end

    subgraph EdgeNode["Nút Edge"]
        GW["Gateway YARP :5000<br/>/api/experiences/**"]
    end

    subgraph AppNodes["Nút Application"]
        Exp["«artifact» ExperiencesService.dll<br/>Kestrel :5015"]
        Users["«artifact» UsersService.dll<br/>Kestrel :5005"]
    end

    subgraph DataNodes["Nút Data"]
        ExpDb[("SQL Server<br/>ExperiencesDb<br/>Table: Experiences")]
        UsersDb[("SQL Server<br/>UsersDb")]
    end

    Browser -->|"JWT Bearer"| GW
    GW -->|"experiences-cluster"| Exp
    Exp -->|"HTTP + InternalServiceKey"| Users
    Exp -->|"EF Core"| ExpDb
    Users --> UsersDb
```

| Node | Cổng / tài nguyên |
|------|-------------------|
| Gateway | `:5000` |
| ExperiencesService | `:5015` |
| UsersService | `:5005` |
| ExperiencesDb | SQL — bảng `Experiences` |

Không Redis hoặc RabbitMQ.

---

### 5. Sơ đồ Thành phần — Component Diagram

```mermaid
flowchart TB
    subgraph Ext["External"]
        FE[Frontend / CV]
        GW[Gateway]
        US[UsersService]
        SQL[(ExperiencesDb)]
    end

    subgraph ExperiencesService["«component» ExperiencesService"]
        API["«component» API<br/>ExperiencesController"]
        App["«component» Application<br/>ExperienceAppService"]
        Msg["«component» Messaging<br/>UsersApiClient"]
        Dal["«component» Persistence<br/>ExperienceRepository<br/>ExperiencesDbContext"]
        Dto["«component» Contracts<br/>ExperienceDtos"]
        Ent["«component» Domain<br/>Experience"]
    end

    subgraph SharedComp["«component» Shared"]
        Jwt[JWT / AppRoles / CanManageStaff]
        Common[ImportExport / Pagination / Search]
    end

    FE --> GW --> API
    API --> App
    API -.-> Jwt
    API -.-> Dto
    App --> Msg --> US
    App --> Dal --> SQL
    App -.-> Common
    App -.-> Ent
    Dal --> Ent
```

| Thành phần | Trách nhiệm |
|------------|-------------|
| **API** | HTTP, ownership, Admin-only import/export |
| **Application** | Validate, CRUD, import upsert, computed DTO |
| **Messaging** | Validate/enrich Staff từ Users |
| **Persistence** | Filter/search/sort và hard delete |
| **Domain / Contracts** | Entity và DTO |

---

### 6. Sơ đồ Đối tượng — Object Diagram

Snapshot nhân viên đang làm tại bệnh viện, chưa có ngày kết thúc.

```mermaid
classDiagram
    direction LR

    class createDto {
        <<object : CreateExperienceDto>>
        StaffId = a1...
        Workplace = "Bệnh viện A"
        Position = "Điều dưỡng ICU"
        IcuExperienceYears = 3
        StartDate = 2023-01-01
        EndDate = null
    }

    class exp1 {
        <<object : Experience>>
        Id = e7...
        StaffId = a1...
        Workplace = "Bệnh viện A"
        Position = "Điều dưỡng ICU"
        IcuExperienceYears = 3
        EndDate = null
    }

    class user1 {
        <<object : ExternalUserDto>>
        Id = a1...
        Username = "nguyenvana"
        FullName = "Nguyễn Văn A"
    }

    class dto1 {
        <<object : ExperienceDto>>
        Id = e7...
        StaffFullName = "Nguyễn Văn A"
        IsCurrent = true
        DurationMonths = số tháng đến today
    }

    createDto --> exp1 : creates
    exp1 ..> user1 : StaffId logic
    exp1 --> dto1 : maps
```

| Object | Điểm nổi bật |
|--------|---------------|
| `exp1` | `EndDate=null` nên đang làm |
| `user1` | Không lưu trong ExperiencesDb |
| `dto1` | Enrich tên và tính thời lượng động |

---

### 7. Sơ đồ Use Case — Use Case Diagram

**Hệ thống:** ExperiencesService (kinh nghiệm làm việc, currentOnly, import/export)  
**Actors chính:** Nhân viên (self), Admin.  
**Actors phụ (supporting):** UsersService.

### 7.1 Sơ đồ tổng quan

```mermaid
flowchart TB
    subgraph Actors["Actors"]
        Staff(["«actor»<br/>Nhân viên"])
        Admin(["«actor»<br/>Admin"])
        Users(["«actor»<br/>UsersService"])
    end

    subgraph System["«system» ExperiencesService"]
        UC01(["UC-01 Xem danh sách kinh nghiệm"])
        UC02(["UC-02 Xem phân trang / lọc / tìm kiếm"])
        UC03(["UC-03 Xem chi tiết theo Id"])
        UC04(["UC-04 Tạo kinh nghiệm"])
        UC05(["UC-05 Cập nhật kinh nghiệm"])
        UC06(["UC-06 Xóa kinh nghiệm"])
        UC07(["UC-07 Export CSV/XLSX"])
        UC08(["UC-08 Tải template import"])
        UC09(["UC-09 Import upsert kinh nghiệm"])
        UC10(["UC-10 Kiểm tra sức khỏe dịch vụ"])
    end

    Staff --> UC01
    Staff --> UC02
    Staff --> UC03
    Staff --> UC04
    Staff --> UC05
    Staff --> UC06

    Admin --> UC01
    Admin --> UC02
    Admin --> UC03
    Admin --> UC04
    Admin --> UC05
    Admin --> UC06
    Admin --> UC07
    Admin --> UC08
    Admin --> UC09

    UC01 -.->|«include» enrich StaffFullName| Users
    UC02 -.->|«include» enrich StaffFullName| Users
    UC03 -.->|«include» enrich StaffFullName| Users
    UC04 -.->|«include» validate StaffId| Users
    UC05 -.->|«include» validate StaffId| Users
    UC07 -.->|«include» map StaffId→Username| Users
    UC09 -.->|«include» resolve StaffUsername| Users
    UC09 -.->|«include»| UC04
    UC09 -.->|«include»| UC05
```

> Mermaid không có kiểu `usecaseDiagram` chuẩn UML; sơ đồ trên dùng flowchart với stereotype «actor» / «system» / quan hệ `include` / `extend`.

### 7.2 Sơ đồ theo gói chức năng

```mermaid
flowchart LR
    Staff(["Nhân viên"])
    Admin(["Admin"])

    subgraph SelfPkg["Gói: Self / kinh nghiệm của tôi"]
        S1([List / paged của tôi])
        S2([Chi tiết KN của tôi])
        S3([Tạo / sửa / xóa KN của tôi])
        S4([Lọc currentOnly đang làm])
    end

    subgraph AdminPkg["Gói: Quản trị"]
        A1([Xem mọi kinh nghiệm])
        A2([CRUD hộ nhân viên])
        A3([Import / Export / Template])
    end

    subgraph Computed["Gói: Computed DTO"]
        C1([IsCurrent khi EndDate null])
        C2([DurationMonths đến EndDate / today])
    end

    Staff --> SelfPkg
    Admin --> SelfPkg
    Admin --> AdminPkg
    SelfPkg --> Computed
    AdminPkg --> Computed
```

### 7.3 Actors

| Actor | Loại | Mô tả |
|-------|------|--------|
| **Nhân viên** | Primary | JWT đã login; chỉ thao tác kinh nghiệm `StaffId == sub` (`CanManageStaff`); list/paged ép `staffId=me` |
| **Admin** | Primary | Role `Admin`; xem mọi KN; CRUD hộ; import/export/template |
| **UsersService** | Supporting | Validate `StaffId`; enrich `StaffFullName`; resolve `StaffUsername` khi import; map Username khi export |
| **Gateway / Auth** *(ngầm)* | Supporting | JWT edge; tiền điều kiện mọi UC API (trừ `/health`) |

### 7.4 Danh sách Use Case

| ID | Use Case | Actor chính | Include / Extend | API |
|----|----------|-------------|------------------|-----|
| UC-01 | Xem danh sách kinh nghiệm | Nhân viên, Admin | Non-Admin ép `staffId=me`; filter `currentOnly`; enrich | `GET /api/experiences` |
| UC-02 | Xem phân trang / lọc / tìm | Nhân viên, Admin | `q` trên Workplace/Position/Description; `currentOnly` | `GET /api/experiences/paged` |
| UC-03 | Xem chi tiết theo Id | Chủ sở hữu / Admin | `CanManageStaff(StaffId)` | `GET /api/experiences/{id}` |
| UC-04 | Tạo kinh nghiệm | Nhân viên, Admin | validate Users; `CanManageStaff(StaffId)` | `POST /api/experiences` |
| UC-05 | Cập nhật kinh nghiệm | Chủ sở hữu / Admin | `CanManageStaff` StaffId cũ & mới | `PUT /api/experiences/{id}` |
| UC-06 | Xóa kinh nghiệm | Chủ sở hữu / Admin | `CanManageStaff(StaffId)` | `DELETE /api/experiences/{id}` |
| UC-07 | Export CSV/XLSX | Admin | map StaffId → Username | `GET /api/experiences/export` |
| UC-08 | Tải template import | Admin | headers `ImportHeaders` | `GET /api/experiences/import-template` |
| UC-09 | Import upsert | Admin | upsert theo `(StaffId, Workplace, StartDate)` | `POST /api/experiences/import` |
| UC-10 | Health check | Hệ thống / Ops | kiểm tra `ExperiencesDb` | `GET /health` |

### 7.5 Quan hệ Include / Extend

| Quan hệ | Từ → Đến | Ý nghĩa |
|---------|----------|---------|
| «include» | UC-01…UC-03 → Enrich DTO | StaffFullName từ Users; IsCurrent; DurationMonths |
| «include» | UC-04, UC-05 → Validate Users | StaffId phải tồn tại qua UsersApiClient |
| «include» | UC-09 → UC-04 hoặc UC-05 | Upsert theo khóa `(StaffId, Workplace, StartDate)` |
| «include» | UC-09 → Resolve StaffUsername | Users GetByUsername → StaffId |
| «include» | UC-07 → Map Username | Users GetAll → StaffId → Username |
| «extend» | UC-01 / UC-02 ← currentOnly | `currentOnly=true` → chỉ bản ghi `EndDate == null` |

### 7.6 Ràng buộc nghiệp vụ gắn Use Case

```text
«precondition» mọi UC API (trừ /health)
  └─ JWT hợp lệ HOẶC X-Internal-Service-Key (→ role Admin)

UC-01 / UC-02 Non-Admin
  └─ ép staffId = claim sub

UC-03 / UC-04 / UC-05 / UC-06 Ownership
  └─ CanManageStaff(StaffId)  (Admin hoặc self)
     UC-05: check cả StaffId cũ và mới

UC-04 / UC-05 Create-Update
  ├─ Workplace trim 1–150; Position trim 1–100
  ├─ IcuExperienceYears ≥ 0
  ├─ EndDate (nếu có) ≥ StartDate
  ├─ Description ≤ 500
  └─ StaffId hợp lệ (Users tồn tại)

DTO computed
  ├─ IsCurrent = EndDate is null
  └─ DurationMonths = tháng từ StartDate → EndDate (hoặc today); ≥ 0

Không có endpoint /expiring
  └─ khác Certificates / Contracts / Insurance

UC-07 / UC-08 / UC-09
  └─ Role Admin; import max 10 MB; .csv / .xlsx
     upsert khóa = (StaffId, Workplace, StartDate)
```

---

### 8. User Story Mapping

**Persona:** Nhân viên, Admin, Frontend CV.

```text
EPIC: Quản lý kinh nghiệm làm việc (ExperiencesService)
│
├─ ACTIVITY: Xem hồ sơ kinh nghiệm
│   ├─ US-01  Nhân viên xem danh sách kinh nghiệm của mình.
│   ├─ US-02  Xem chi tiết một kinh nghiệm.
│   ├─ US-03  Lọc các công việc đang làm (currentOnly).
│   └─ US-04  Frontend CV tải kinh nghiệm theo StaffId.
│
├─ ACTIVITY: Cập nhật hồ sơ
│   ├─ US-05  Nhân viên thêm kinh nghiệm cho chính mình.
│   ├─ US-06  Sửa kinh nghiệm, gồm kết thúc/mở lại công việc.
│   └─ US-07  Xóa kinh nghiệm của mình.
│
├─ ACTIVITY: Quản trị dữ liệu
│   ├─ US-08  Admin xem và CRUD kinh nghiệm mọi nhân viên.
│   ├─ US-09  Admin export CSV/XLSX theo bộ lọc.
│   └─ US-10  Admin import upsert theo Staff + Workplace + StartDate.
│
└─ ACTIVITY: Toàn vẹn & bảo mật
    ├─ US-11  Hệ thống kiểm tra Staff tồn tại và khoảng ngày hợp lệ.
    └─ US-12  Non-owner không xem/sửa dữ liệu người khác.
```

#### MoSCoW

| ID | Story | Priority | Endpoint / cơ chế |
|----|-------|----------|-------------------|
| US-01 | List của tôi | Must | `GET /` |
| US-02 | Chi tiết | Must | `GET /{id}` |
| US-03 | Current only | Should | `?currentOnly=true` |
| US-04 | Hiển thị CV | Must | `?staffId=` qua Gateway |
| US-05 | Create | Must | `POST /` |
| US-06 | Update | Must | `PUT /{id}` |
| US-07 | Delete | Must | `DELETE /{id}` |
| US-08 | Admin quản lý mọi staff | Must | ownership override |
| US-09 | Export | Should | `GET /export` |
| US-10 | Import upsert | Should | `POST /import` |
| US-11 | Validation | Must | AppService |
| US-12 | Ownership | Must | `CanManageStaff` |

#### Story → Component

```mermaid
flowchart LR
    subgraph Stories
        US05[US-05 Create]
        US03[US-03 Current only]
        US10[US-10 Import]
        US12[US-12 Ownership]
    end
    subgraph Components
        C[ExperiencesController]
        S[ExperienceAppService]
        R[ExperienceRepository]
        U[UsersApiClient]
    end

    US05 --> C --> S
    US05 --> U
    US05 --> R
    US03 --> S --> R
    US10 --> S
    US10 --> U
    US10 --> R
    US12 --> C
```

---

## Nguyên lý hoạt động

### 1. Khởi động service

```
EnvLoader.Load()
      │
      ├─ SQL_*, JWT_*, USERS_SERVICE_URL, INTERNAL_SERVICE_KEY
      ▼
WebApplicationBuilder
      ├─ AddControllers + JSON camelCase
      ├─ AddSharedJwtAuthentication (JWT / Internal Key)
      ├─ AddFrontendCors
      ├─ AddExperiencesDatabase → ExperiencesDbContext → ExperiencesDb
      ├─ AddHttpClient<IUsersApiClient> → UsersService :5005
      │     + InternalServiceKeyHandler
      ├─ AddScoped<IExperienceRepository, ExperienceRepository>
      └─ AddScoped<IExperienceAppService, ExperienceAppService>
      ▼
InitializeExperiencesDatabaseAsync()  → EnsureCreated (retry)
      ▼
CORS → Authentication → Authorization → Controllers
GET /health  → CanConnectAsync(ExperiencesDb)
```

Không Redis / MassTransit. Mỗi request scope DI mới cho AppService + Repository + DbContext.

### 2. Phân quyền đọc / ghi

| Hành động | Ai được | Cơ chế |
|-----------|---------|--------|
| List / paged | Đã login | Non-Admin: Controller ép `staffId = me` |
| Get by id | Chủ hoặc Admin | `User.CanManageStaff(result.StaffId)` |
| Create | Chủ hoặc Admin | `CanManageStaff(dto.StaffId)` |
| Update | Chủ hoặc Admin | `CanManageStaff` trên **StaffId cũ và mới** |
| Delete | Chủ hoặc Admin | `CanManageStaff(existing.StaffId)` |
| Export / Import / Template | Admin | `[Authorize(Roles = Admin)]` |

`CanManageStaff(staffId)` = Admin **hoặc** `GetUserId() == staffId`.

`StaffId` chỉ là Guid tham chiếu Users / UserProfiles — không FK SQL.

### 3. Mô hình dữ liệu

```
ExperiencesDb.Experiences
      ├─ Id (Guid)
      ├─ StaffId          → Users.UserId
      ├─ Workplace / Position
      ├─ IcuExperienceYears  (cột SQL: ICUExperienceYears)
      ├─ StartDate / EndDate?
      │     EndDate = null  → đang làm (IsCurrent)
      ├─ Description
      └─ CreatedAt
```

Index: `StaffId`, `StartDate`, composite `(StaffId, Workplace, StartDate)` — dùng làm khóa upsert import.

### 4. Tạo / cập nhật / xóa

```
POST /api/experiences
        │  JWT + CanManageStaff(StaffId)
        ▼
ValidateAsync
      ├─ StaffId ≠ Empty + Users.GetByIdAsync tồn tại
      ├─ Workplace trim, length 1–150
      ├─ Position trim, length 1–100
      ├─ IcuExperienceYears ≥ 0
      ├─ EndDate ≥ StartDate (nếu có)
      └─ Description ≤ 500
        ▼
new Experience { Id = NewGuid(), CreatedAt = UtcNow } → AddAsync → MapOneAsync

PUT  — Validate + ghi field; kiểm quyền StaffId cũ & mới
DELETE — hard delete
```

### 5. Đọc danh sách

```
GET /api/experiences?staffId=&currentOnly=
GET /api/experiences/paged?page=&pageSize=&q=&staffId=&currentOnly=
        │
        ├─ Non-Admin: staffId = me
        ├─ currentOnly=true → EndDate == null
        └─ q: Approximate trên Workplace, Position, Description
        ▼
MapListAsync → Users.GetNameMapAsync() gắn StaffFullName
OrderBy StartDate DESC, Workplace
```

DTO computed:

| Field | Công thức |
|-------|-----------|
| `IsCurrent` | `EndDate is null` |
| `DurationMonths` | Tháng từ StartDate → EndDate (hoặc today nếu đang làm); ≥ 0 |
| `StaffFullName` | Enrich từ Users |

### 6. Import / Export

**Headers:**  
`StaffUsername`, `Workplace`, `Position`, `IcuExperienceYears`, `StartDate`, `EndDate`, `Description`

```
Import (Admin, ≤ 10 MB)
      ├─ bắt buộc: StaffUsername, Workplace, Position, StartDate
      ├─ Users.GetByUsernameAsync → StaffId
      ├─ IcuExperienceYears mặc định 0 nếu parse fail
      ├─ khóa upsert: (StaffId, Workplace, StartDate)
      │     ├─ chưa có → CreateAsync
      │     └─ đã có  → UpdateAsync
      └─ Export: map StaffId → Username
```

Không có endpoint “expiring” (khác Certificates/Contracts).

### 7. Gọi chéo UsersService

```
ExperiencesService
      │  HttpClient + X-Internal-Service-Key
      ▼
UsersService :5005
      GET api/users/{id}     → validate StaffId
      GET api/users          → name map / export username / GetByUsername
```

Không đi Gateway. Không lưu tên NV trong ExperiencesDb.

### 8. Liên kết hồ sơ CV

```
ProfileCvView / ProfileLinkedRecords (userId đang xem)
      └─ GET /api/experiences?staffId={userId}  (qua Gateway)
            → list kinh nghiệm hiển thị trên CV
```

Không RabbitMQ sync với UserProfilesService.

### 9. Phân loại lỗi

| Trường hợp | HTTP |
|------------|------|
| Chưa login / không lấy được `me` | `401` |
| Không phải chủ / không Admin | `403 Forbid` |
| Không tìm thấy kinh nghiệm | `404` |
| Validate fail (staff không tồn tại, ngày sai…) | `400` |
| File import sai / trống | `400` |
| Health DB lỗi | `503` |

---

## Chi tiết từng file & biến / trường

### `Program.cs`
| Bước | Việc |
|------|------|
| `EnvLoader.Load()` | Đọc `.env` |
| `AddExperiencesDatabase` | `ExperiencesDb` |
| `AddHttpClient<IUsersApiClient>` | `USERS_SERVICE_URL` / `:5005` + Internal Key |
| `/health` | `{ status, service, database }` |

### `Controllers/ExperiencesController.cs`
| Action | Tham số chính | Việc |
|--------|---------------|------|
| `GetAll` | `staffId`, `currentOnly` | Non-Admin ép `staffId=me` |
| `GetPaged` | + `page`, `pageSize`, `q` | Phân trang |
| `GetById` | `id` | + `CanManageStaff` |
| `Create` | `CreateExperienceDto` | + `CanManageStaff(StaffId)` |
| `Update` | `id`, `UpdateExperienceDto` | Check StaffId cũ và mới |
| `Delete` | `id` | Hard delete |
| `Export` / `Import` / `ImportTemplate` | Admin | Tabular |

Route cố định `api/experiences` (không dùng `[controller]`).

### `Entities/Experience.cs`
| Field | Ý nghĩa |
|-------|---------|
| `Id` | Guid PK |
| `StaffId` | Guid = Users.UserId |
| `Workplace` | Nơi làm việc |
| `Position` | Chức vụ (text tự do) |
| `IcuExperienceYears` | Số năm KN ICU (≥ 0) |
| `StartDate` / `EndDate` | Thời gian; null End = đang làm |
| `Description` | Mô tả công việc |
| `CreatedAt` | UTC lúc tạo |

### `Dto/ExperienceDtos.cs`
| Record | Trường chính |
|--------|----------------|
| `ExperienceDto` | Entity + `StaffFullName`, `IsCurrent`, `DurationMonths` |
| `CreateExperienceDto` / `UpdateExperienceDto` | StaffId, Workplace, Position, IcuYears, dates, Description |

### `Data/ExperiencesDbContext.cs`
| Cấu hình | Việc |
|----------|------|
| Table `Experiences` | Index StaffId, StartDate, composite upsert |
| `IcuExperienceYears` | Column name `ICUExperienceYears` |
| Max length | Workplace 150, Position 100, Description 500 |

### `Data/DatabaseBootstrap.cs`
`ServiceDatabase.Experiences` → `ExperiencesDb`; `EnsureCreated`.

### `Repositories/ExperienceRepository.cs`
| Method | Cơ chế |
|--------|--------|
| `ApplyFilters` | `staffId`; `currentOnly` → `EndDate == null` |
| `ApplySearch` | Approximate Workplace, Position, Description |
| `GetByStaffWorkplaceStartDateAsync` | Khóa upsert import |
| `Add` / `Update` / `Delete` | EF SaveChanges |

### `Services/ExperienceAppService.cs`
| Thành viên | Việc |
|------------|------|
| `ImportHeaders` | Cột CSV/XLSX cố định |
| `ValidateAsync` | Staff + ràng buộc field |
| `Create` / `Update` / `Delete` | Persist + map |
| `ImportAsync` | Username → StaffId; upsert theo (staff, workplace, start) |
| `ToDto` | `IsCurrent`, `DurationMonths` |
| `MapListAsync` / `MapOneAsync` | Gắn `StaffFullName` |

Deps: `IExperienceRepository`, `IUsersApiClient`.

### `Messaging/UsersApiClient.cs`
| Method | Việc |
|--------|------|
| `GetByIdAsync` | `GET api/users/{id}` |
| `GetAllAsync` / `GetByUsernameAsync` | List + filter Username |
| `GetNameMapAsync` | `Id → FullName` |
| `ExternalUserDto` | Id, Username, FullName, Email? |

Lỗi HTTP → `null` / `[]` (không ném).

### `Properties/launchSettings.json`
`applicationUrl`: `http://localhost:5015`.

Chi tiết kiến trúc chung: [`../README.md`](../README.md).
