# ResearchWorksService

Công trình nghiên cứu gắn nhân sự. Port **5016** → **ResearchWorksDb**. Gateway: `/api/research-works`.

## Cấu trúc thư mục

```
ResearchWorksService/
├── ResearchWorksService.csproj
├── Program.cs
├── appsettings.json
├── README.md
├── Controllers/
│   └── ResearchWorksController.cs  ← api/research-works (+ import/export)
├── Dto/
│   └── ResearchWorkDtos.cs         ← ResearchWorkDto, Create/Update, type labels
├── Entities/
│   └── ResearchWork.cs             ← Entity + ResearchType enum
├── Data/
│   ├── ResearchWorksDbContext.cs
│   └── DatabaseBootstrap.cs        ← ResearchWorksDb, EnsureCreated
├── Repositories/
│   ├── IResearchWorkRepository.cs
│   └── ResearchWorkRepository.cs   ← filter, search, import lookup, CRUD
├── Services/
│   └── ResearchWorkAppService.cs   ← validate, CRUD, import/export, map DTO
├── Messaging/
│   └── UsersApiClient.cs           ← HTTP → UsersService :5005
└── Properties/
    └── launchSettings.json         ← Port 5016
```

## Luồng tổng

`Controller` → `ResearchWorkAppService` → `ResearchWorkRepository` → `ResearchWorksDb`  
Validate / enrich nhân sự: `UsersApiClient` → UsersService (`:5005`).

---

## Phân tích Class Diagram

Ký hiệu visibility: `+` public · `-` private · `#` protected · «interface» / «record» / «enumeration» / «static». `$` = static, `*` = extension method.

### Sơ đồ tổng quan

```mermaid
classDiagram
    direction TB

    class ResearchWorksController {
        -IResearchWorkAppService _works
        +GetAll(Guid?, byte?) IActionResult
        +GetPaged(...) ActionResult
        +Export(...) IActionResult
        +ImportTemplate(string) IActionResult
        +Import(IFormFile, string?) ActionResult
        +GetById(Guid) IActionResult
        +Create(CreateResearchWorkDto) IActionResult
        +Update(Guid, UpdateResearchWorkDto) IActionResult
        +Delete(Guid) IActionResult
        -ResolveFormat(string, string?) TabularFormat$
    }

    class IResearchWorkAppService {
        <<interface>>
        +GetAllAsync(Guid?, byte?)
        +GetPagedAsync(PagedQuery, Guid?, byte?)
        +ExportAsync(...)
        +GetImportTemplateAsync(TabularFormat)
        +ImportAsync(Stream, TabularFormat)
        +GetByIdAsync(Guid)
        +CreateAsync(CreateResearchWorkDto)
        +UpdateAsync(Guid, UpdateResearchWorkDto)
        +DeleteAsync(Guid)
    }

    class ResearchWorkAppService {
        +ImportHeaders string[]$
        -IResearchWorkRepository _works
        -IUsersApiClient _users
        -ValidateAsync(...)
        -MapListAsync(List~ResearchWork~)
        -MapOneAsync(ResearchWork)
        -ToDto(ResearchWork, string?)$
        -ParseByte(string?, byte)$
    }

    class IResearchWorkRepository {
        <<interface>>
        +GetPagedAsync(...)
        +SearchAllAsync(...)
        +GetAllAsync(Guid?, byte?)
        +GetByIdAsync(Guid)
        +GetByStaffTitleYearAsync(Guid, string, int?)
        +AddAsync(ResearchWork)
        +UpdateAsync(ResearchWork)
        +DeleteAsync(Guid)
    }

    class ResearchWorkRepository {
        -ResearchWorksDbContext _db
        -ApplyFilters(...)$
        -ApplySearch(IQueryable, string?)$
    }

    class ResearchWork {
        +Guid Id
        +Guid StaffId
        +string Title
        +ResearchType ResearchType
        +string Role
        +string Organization
        +DateOnly? PublishedDate
        +string Description
        +string? FileUrl
        +DateTime CreatedAt
    }

    class ResearchType {
        <<enumeration>>
        Paper = 1
        Project = 2
        Book = 3
        Conference = 4
        Other = 5
    }

    class ResearchWorksDbContext {
        +DbSet~ResearchWork~ ResearchWorks
        #OnModelCreating(ModelBuilder)
    }

    class DatabaseBootstrap {
        <<static>>
        +ServiceDatabase Database$
        +string DatabaseName$
        +AddResearchWorksDatabase()*
        +InitializeResearchWorksDatabaseAsync()*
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
    }

    class ExternalUserDto {
        <<record>>
        +Guid Id
        +string Username
        +string FullName
        +string? Email
    }

    class ResearchWorkDto {
        <<record>>
        +Guid Id
        +Guid StaffId
        +string? StaffFullName
        +string ResearchTypeLabel
        +DateOnly? PublishedDate
    }

    class CreateResearchWorkDto {
        <<record>>
        +Guid StaffId
        +string Title
        +byte ResearchType
    }

    class UpdateResearchWorkDto {
        <<record>>
        +Guid StaffId
        +string Title
        +byte ResearchType
    }

    class ResearchWorkLabels {
        <<static>>
        +TypeOf(ResearchType) string$
        +IsValidType(byte) bool$
    }

    ResearchWorksController --> IResearchWorkAppService : dependency
    IResearchWorkAppService <|.. ResearchWorkAppService : realization
    ResearchWorkAppService --> IResearchWorkRepository : uses
    ResearchWorkAppService --> IUsersApiClient : validates / enriches
    ResearchWorkAppService ..> ResearchWork : creates
    ResearchWorkAppService ..> ResearchWorkDto : maps
    ResearchWorkAppService ..> ResearchWorkLabels : uses
    IResearchWorkRepository <|.. ResearchWorkRepository : realization
    ResearchWorkRepository --> ResearchWorksDbContext : uses
    ResearchWorksDbContext "1" --> "*" ResearchWork : manages
    ResearchWork --> ResearchType : typed by
    DatabaseBootstrap ..> ResearchWorksDbContext : configures
    IUsersApiClient <|.. UsersApiClient : realization
    UsersApiClient ..> ExternalUserDto : deserializes
    ResearchWorksController ..> CreateResearchWorkDto : receives
    ResearchWorksController ..> ResearchWorkDto : returns
```

### Quan hệ tổng hợp

| Quan hệ | Từ → Đến | Ý nghĩa |
|---------|----------|---------|
| **Dependency** | `ResearchWorksController` → `IResearchWorkAppService` | Controller ủy thác CRUD / import-export |
| **Realization** | `ResearchWorkAppService` → `IResearchWorkAppService` | Application service |
| **Realization** | `ResearchWorkRepository` → `IResearchWorkRepository` | Persist + lookup import `(StaffId, Title, Year)` |
| **Realization** | `UsersApiClient` → `IUsersApiClient` | HTTP nội bộ tới Users |
| **Association (EF)** | `ResearchWorksDbContext` → `ResearchWork` | Một context quản lý nhiều công trình |
| **Dependency** | Entity → `ResearchType` | Enum TINYINT 1–5 |
| **Dependency** | AppService → `IUsersApiClient` | Validate `StaffId`, enrich tên, import theo username |
| **Dependency logic** | `StaffId` → Users/UserProfiles | Không có FK SQL cross-service |
| **Uses (Shared)** | Controller → `AppRoles`, `CanManageStaff` | Ownership hoặc Admin |
| **Uses (Shared)** | AppService/Repository → ImportExport, Pagination, Search | Tabular, phân trang, Approximate |
| **Generalization** | Controller → `ControllerBase`; DbContext → `DbContext` | ASP.NET Core / EF Core |

Giống Experiences/Certificates: ownership theo nhân sự; **không** Redis / RabbitMQ. Khác: có enum `ResearchType`; import upsert theo `(StaffId, Title, Year)` trong đó `Year` suy từ `PublishedDate` (không lưu field Year riêng).

---

### 1. `ResearchWorksController` — Presentation

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `ResearchWorksController` |
| **Namespace** | `ResearchWorksService.Controllers` |
| **Kế thừa / stereotype** | `ControllerBase`; `[ApiController]`, `[Route("api/research-works")]`, `[Authorize]` |

**Thuộc tính**

| Visibility | Tên | Kiểu |
|------------|-----|------|
| `-` private readonly | `_works` | `IResearchWorkAppService` |

**Phương thức**

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `+` | `GetAll(staffId?, researchType?)` | Non-Admin bị ép `staffId = me` |
| `+` | `GetPaged(...)` | Thêm `q` Approximate |
| `+` | `GetById(Guid)` | Chủ sở hữu hoặc Admin |
| `+` | `Create(CreateResearchWorkDto)` | `CanManageStaff(StaffId)` |
| `+` | `Update(Guid, UpdateResearchWorkDto)` | Kiểm StaffId cũ và mới |
| `+` | `Delete(Guid)` | Hard delete sau ownership check |
| `+` | `Export` / `ImportTemplate` / `Import` | Chỉ Admin, ≤ 10 MB |
| `-` static | `ResolveFormat(fileName, format?)` | Query format hoặc phần mở rộng |

---

### 2. `IResearchWorkAppService` / `ResearchWorkAppService` — Application

**Thuộc tính**

| Visibility | Tên | Kiểu | Vai trò |
|------------|-----|------|---------|
| `+` static readonly | `ImportHeaders` | `string[]` | 9 cột CSV/XLSX |
| `-` private readonly | `_works` | `IResearchWorkRepository` | Persistence |
| `-` private readonly | `_users` | `IUsersApiClient` | Nhân sự |

**Phương thức public**

| Visibility | Signature | Kết quả |
|------------|-----------|---------|
| `+` | `GetAllAsync` / `GetPagedAsync` / `GetByIdAsync` | Filter + map enrich |
| `+` | `CreateAsync` / `UpdateAsync` | Validate → persist → map |
| `+` | `DeleteAsync(Guid)` | Hard delete |
| `+` | `ExportAsync` / `GetImportTemplateAsync` / `ImportAsync` | Upsert theo staff/title/year |

**Phương thức private**

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `-` | `ValidateAsync(...)` | Staff tồn tại, Title 1–255, Type 1–5, độ dài field, PublishedDate ≤ today+1y |
| `-` | `MapListAsync` / `MapOneAsync` | Enrich `StaffFullName` |
| `-` static | `ToDto` / `ParseByte` | Labels + helpers |

Entity **không** có `UpdatedAt` — Update ghi đè field, giữ `CreatedAt`.

---

### 3. `ResearchWork` + `ResearchType` — Domain

**Thuộc tính `ResearchWork`**

| Visibility | Tên | Kiểu | Ghi chú |
|------------|-----|------|---------|
| `+` | `Id` | `Guid` | PK |
| `+` | `StaffId` | `Guid` | Logic → Users |
| `+` | `Title` | `string` | Required, ≤ 255 |
| `+` | `ResearchType` | `ResearchType` | byte 1–5 |
| `+` | `Role` | `string` | Vai trò, ≤ 100 |
| `+` | `Organization` | `string` | Cơ quan / tạp chí, ≤ 150 |
| `+` | `PublishedDate` | `DateOnly?` | Ngày công bố |
| `+` | `Description` | `string` | ≤ 500 |
| `+` | `FileUrl` | `string?` | ≤ 255, non-Unicode |
| `+` | `CreatedAt` | `DateTime` | UTC lúc tạo |

**Enum `ResearchType`**

| Literal | Value | Nhãn |
|---------|-------|------|
| Paper | 1 | Bài báo khoa học |
| Project | 2 | Đề tài / NCKH |
| Book | 3 | Sách / chương sách |
| Conference | 4 | Hội nghị / hội thảo |
| Other | 5 | Khác |

Entity không có method nghiệp vụ.

---

### 4. `IResearchWorkRepository` / `ResearchWorkRepository`

| Visibility | Thành viên | Cơ chế |
|------------|------------|--------|
| `-` | `_db : ResearchWorksDbContext` | EF Core |
| `+` | `GetAllAsync` / `GetPagedAsync` / `SearchAllAsync` | Filter StaffId/Type; sort PublishedDate DESC → CreatedAt DESC → Title |
| `+` | `GetByIdAsync` | Lookup PK |
| `+` | `GetByStaffTitleYearAsync` | Upsert import: Title khớp + Year null ↔ PublishedDate null, hoặc cùng năm |
| `+` | `AddAsync` / `UpdateAsync` / `DeleteAsync` | CUD |
| `-` static | `ApplyFilters` | staffId, researchType |
| `-` static | `ApplySearch` | Approximate Title, Role, Organization, Description |

Index `(StaffId, Title)` hỗ trợ lookup; **không** unique — CRUD thường vẫn cho phép trùng tiêu đề.

---

### 5. `ResearchWorksDbContext` / `DatabaseBootstrap`

| Class | Members | Quan hệ |
|-------|---------|---------|
| `ResearchWorksDbContext` | `+ ResearchWorks`; `# OnModelCreating` (index StaffId, ResearchType, PublishedDate, composite StaffId+Title) | Manages `ResearchWork` |
| `DatabaseBootstrap` «static» | `+ Database`, `+ DatabaseName`, `+ AddResearchWorksDatabase`, `+ Initialize…` | → `ResearchWorksDb` |

---

### 6. `IUsersApiClient` / `UsersApiClient` — Messaging

| Visibility | Thành viên | HTTP |
|------------|------------|------|
| `-` | `_http : HttpClient` | Base `:5005` + Internal Key |
| `+` | `GetByIdAsync(Guid)` | `GET api/users/{id}` |
| `+` | `GetAllAsync()` | `GET api/users` |
| `+` | `GetByUsernameAsync(string)` | Lọc list, ignore case |
| `+` | `GetNameMapAsync()` | `Id → FullName` |
| «record» | `ExternalUserDto` | Id, Username, FullName, Email? |

Lỗi HTTP trả `null` / `[]`.

---

### 7. DTO layer

| Class Name | Stereotype | Thuộc tính chính | Quan hệ |
|------------|------------|------------------|---------|
| `ResearchWorkDto` | «record» | Entity + StaffFullName, ResearchTypeLabel | Output |
| `CreateResearchWorkDto` / `UpdateResearchWorkDto` | «record» | StaffId, Title, Type, Role, Org, PublishedDate, Description, FileUrl | Input (full replace) |
| `ResearchWorkLabels` | «static» | — | `+ TypeOf`, `+ IsValidType` |

---

### Ma trận phụ thuộc

```text
ResearchWorksController
        │
        ▼
IResearchWorkAppService ◁·· ResearchWorkAppService
                              │
              ┌───────────────┴───────────────┐
              ▼                               ▼
     IResearchWorkRepository            IUsersApiClient
              │                               │
              ▼                               ▼
     ResearchWorkRepository             UsersApiClient
              │                        → UsersService :5005
              ▼
     ResearchWorksDbContext ──▶ ResearchWork : ResearchType
              ▲
       DatabaseBootstrap
```

---

## Các sơ đồ phân tích (UML & User Story)

### 1. Sơ đồ Trình tự — Sequence Diagram

#### 1.1 Tạo công trình nghiên cứu

```mermaid
sequenceDiagram
    autonumber
    actor User as Nhân viên / Admin
    participant GW as Gateway :5000
    participant C as ResearchWorksController
    participant S as ResearchWorkAppService
    participant U as UsersApiClient
    participant US as UsersService :5005
    participant R as ResearchWorkRepository
    participant DB as ResearchWorksDb

    User->>GW: POST /api/research-works + JWT + DTO
    GW->>C: forward
    C->>C: CanManageStaff(dto.StaffId)?
    alt Không có quyền
        C-->>User: 403 Forbid
    else Có quyền
        C->>S: CreateAsync(dto)
        S->>U: GetByIdAsync(StaffId)
        U->>US: GET api/users/{id} + Internal Key
        US-->>U: ExternalUserDto | null
        alt Validate fail
            S-->>C: error
            C-->>User: 400 Bad Request
        else Hợp lệ
            S->>R: AddAsync(ResearchWork)
            R->>DB: INSERT
            S->>U: GetByIdAsync (enrich FullName)
            S-->>C: ResearchWorkDto
            C-->>User: 201 Created
        end
    end
```

#### 1.2 Đọc danh sách (ownership)

```mermaid
sequenceDiagram
    autonumber
    actor Client
    participant C as ResearchWorksController
    participant S as ResearchWorkAppService
    participant R as ResearchWorkRepository
    participant U as UsersApiClient

    Client->>C: GET /api/research-works?staffId=&researchType=
    alt Non-Admin
        C->>C: staffId := me
    end
    C->>S: GetAllAsync(staffId, researchType)
    S->>R: GetAllAsync(filters)
    Note over R: OrderBy PublishedDate DESC, CreatedAt DESC, Title
    S->>U: GetNameMapAsync()
    S->>S: ToDto + ResearchTypeLabel
    S-->>Client: 200 List ResearchWorkDto
```

#### 1.3 Import upsert theo Staff/Title/Year

```mermaid
sequenceDiagram
    autonumber
    actor Admin
    participant C as ResearchWorksController
    participant S as ResearchWorkAppService
    participant U as UsersApiClient
    participant R as ResearchWorkRepository

    Admin->>C: POST /import (file) + JWT Admin
    C->>S: ImportAsync(stream, format)
    loop từng dòng
        S->>U: GetByUsernameAsync(StaffUsername)
        alt User không tồn tại
            S->>S: ImportRowError
        else Có user
            S->>S: Parse Year / PublishedDate<br/>(year ??= PublishedDate.Year)
            S->>R: GetByStaffTitleYearAsync(staffId, title, year)
            alt null
                S->>S: CreateAsync → created++
            else có bản ghi
                S->>S: UpdateAsync → updated++
            end
        end
    end
    S-->>Admin: 200 ImportResult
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
    D --> E{Staff tồn tại?<br/>Title 1–255?<br/>Type 1–5?<br/>Role ≤ 100?<br/>Org ≤ 150?<br/>PublishedDate ≤ today+1y?<br/>Desc ≤ 500?<br/>FileUrl ≤ 255?}
    E -->|Fail| Z2([400])
    E -->|OK| F{Create hay Update?}
    F -->|Create| G[New Guid + CreatedAt + AddAsync]
    F -->|Update| H[Gán field + UpdateAsync<br/>giữ CreatedAt]
    G --> I[MapOneAsync + TypeLabel]
    H --> I
    I --> J([201 / 200])
```

#### 2.2 Phân quyền đọc

```mermaid
flowchart TD
    A([GET list / paged]) --> B{Admin?}
    B -->|Có| C[Giữ staffId query]
    B -->|Không| D[staffId := me]
    C --> E[Filter + search + sort]
    D --> E
    E --> F[Enrich StaffFullName + TypeLabel]
    F --> G([200])
```

---

### 3. Sơ đồ Trạng thái — State Machine Diagram

`ResearchWork` không có enum Status — vòng đời dựa trên **tồn tại** và **loại / ngày công bố**.

```mermaid
stateDiagram-v2
    [*] --> DraftLike: Create (PublishedDate = null)

    DraftLike --> Published: Update gán PublishedDate
    Published --> Published: Update đổi Type / Title / Role
    Published --> DraftLike: Update xóa PublishedDate
    DraftLike --> Deleted: DeleteAsync
    Published --> Deleted: DeleteAsync
    Deleted --> [*]

    state Published {
        [*] --> Paper: ResearchType = 1
        [*] --> Project: ResearchType = 2
        [*] --> Book: ResearchType = 3
        [*] --> Conference: ResearchType = 4
        [*] --> Other: ResearchType = 5
        Paper --> Project: Update Type
        Project --> Book: Update Type
        Book --> Conference: Update Type
        Conference --> Other: Update Type
        Other --> Paper: Update Type
    }

    note right of Published
      PublishedDate không được
      vượt quá today + 1 năm.
      Year chỉ dùng khi import upsert,
      không lưu thành cột DB.
    end note
```

| Trạng thái | Ý nghĩa |
|------------|---------|
| **DraftLike** | Chưa có `PublishedDate` (chưa công bố / đang soạn) |
| **Published** | Có ngày công bố; subtype theo `ResearchType` |
| **Deleted** | Hard delete, không còn trong DB |

---

### 4. Sơ đồ Triển khai — Deployment Diagram

```mermaid
flowchart TB
    subgraph ClientNode["Nút Client"]
        Browser["Web / SPA / CV Profile"]
    end

    subgraph EdgeNode["Nút Edge"]
        GW["Gateway YARP :5000<br/>/api/research-works/**"]
    end

    subgraph AppNodes["Nút Application"]
        RW["«artifact» ResearchWorksService.dll<br/>Kestrel :5016"]
        Users["«artifact» UsersService.dll<br/>Kestrel :5005"]
    end

    subgraph DataNodes["Nút Data"]
        RWDb[("SQL Server<br/>ResearchWorksDb<br/>Table: ResearchWorks")]
        UsersDb[("SQL Server<br/>UsersDb")]
    end

    Browser -->|"JWT Bearer"| GW
    GW -->|"research-works-cluster"| RW
    RW -->|"HTTP + InternalServiceKey"| Users
    RW -->|"EF Core"| RWDb
    Users --> UsersDb
```

| Node | Cổng / tài nguyên |
|------|-------------------|
| Gateway | `:5000` |
| ResearchWorksService | `:5016` |
| UsersService | `:5005` |
| ResearchWorksDb | SQL — index StaffId, ResearchType, PublishedDate, `(StaffId, Title)` |

Không Redis, không RabbitMQ.

---

### 5. Sơ đồ Thành phần — Component Diagram

```mermaid
flowchart TB
    subgraph Ext["External"]
        FE[Frontend / CV]
        GW[Gateway]
        US[UsersService]
        SQL[(ResearchWorksDb)]
    end

    subgraph ResearchWorksService["«component» ResearchWorksService"]
        API["«component» API<br/>ResearchWorksController"]
        App["«component» Application<br/>ResearchWorkAppService"]
        Msg["«component» Messaging<br/>UsersApiClient"]
        Dal["«component» Persistence<br/>ResearchWorkRepository<br/>ResearchWorksDbContext"]
        Dto["«component» Contracts<br/>ResearchWorkDtos + Labels"]
        Ent["«component» Domain<br/>ResearchWork + ResearchType"]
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
| **Application** | Validate, CRUD, import upsert Staff/Title/Year, map labels |
| **Messaging** | Validate/enrich Staff |
| **Persistence** | Filter/search, lookup import, CUD |
| **Domain / Contracts** | Entity, enum, DTO, nhãn tiếng Việt |

---

### 6. Sơ đồ Đối tượng — Object Diagram

Bài báo khoa học đã công bố, gắn nhân viên Nguyễn Văn A.

```mermaid
classDiagram
    direction LR

    class createDto {
        <<object : CreateResearchWorkDto>>
        StaffId = a1...
        Title = "Deep Learning for OCR"
        ResearchType = 1
        Role = "First author"
        Organization = "IEEE Access"
        PublishedDate = 2025-06-15
    }

    class work1 {
        <<object : ResearchWork>>
        Id = c9...
        StaffId = a1...
        Title = "Deep Learning for OCR"
        ResearchType = Paper
        PublishedDate = 2025-06-15
        FileUrl = "https://.../ocr.pdf"
        CreatedAt = 2026-07-25T...
    }

    class user1 {
        <<object : ExternalUserDto>>
        Id = a1...
        Username = "nguyenvana"
        FullName = "Nguyễn Văn A"
    }

    class dto1 {
        <<object : ResearchWorkDto>>
        ResearchTypeLabel = "Bài báo khoa học"
        StaffFullName = "Nguyễn Văn A"
        Title = "Deep Learning for OCR"
    }

    createDto --> work1 : creates
    work1 ..> user1 : StaffId logic
    work1 --> dto1 : maps
```

| Object | Điểm nổi bật |
|--------|---------------|
| `work1` | `ResearchType = Paper`; năm 2025 dùng khi import upsert |
| `user1` | Chỉ dùng validate/enrich — không lưu tên trong ResearchWorksDb |
| `dto1` | Có `ResearchTypeLabel` tiếng Việt |

---

### 7. Sơ đồ Use Case — Use Case Diagram

**Hệ thống:** ResearchWorksService (công trình nghiên cứu gắn nhân sự)  
**Actors chính:** Nhân viên (researcher), Admin.  
**Actors phụ (supporting):** UsersService.

### 7.1 Sơ đồ tổng quan

```mermaid
flowchart TB
    subgraph Actors["Actors"]
        Staff(["«actor»<br/>Nhân viên"])
        Admin(["«actor»<br/>Admin"])
        Users(["«actor»<br/>UsersService"])
    end

    subgraph System["«system» ResearchWorksService"]
        UC01(["UC-01 Xem danh sách công trình"])
        UC02(["UC-02 Xem phân trang / lọc / tìm"])
        UC03(["UC-03 Xem chi tiết theo Id"])
        UC04(["UC-04 Tạo công trình"])
        UC05(["UC-05 Cập nhật công trình"])
        UC06(["UC-06 Xóa công trình"])
        UC07(["UC-07 Export CSV/XLSX"])
        UC08(["UC-08 Tải template import"])
        UC09(["UC-09 Import upsert công trình"])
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

    UC01 -.->|«include» Non-Admin ép staffId=me| UC01
    UC02 -.->|«include» Non-Admin ép staffId=me| UC02
    UC03 -.->|«include» CanManageStaff| UC03
    UC04 -.->|«include» validate StaffId| Users
    UC05 -.->|«include» validate StaffId| Users
    UC04 -.->|«include» ownership / CanManageStaff| UC04
    UC05 -.->|«include» ownership / CanManageStaff| UC05
    UC06 -.->|«include» ownership / CanManageStaff| UC06
    UC01 -.->|«include» enrich StaffFullName| Users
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

    subgraph SelfPkg["Gói: Hồ sơ nghiên cứu của tôi"]
        S1([List / paged của tôi])
        S2([Chi tiết công trình của tôi])
        S3([Tạo / sửa / xóa của tôi])
        S4([Lọc ResearchType])
    end

    subgraph AdminPkg["Gói: Quản trị toàn hệ thống"]
        A1([Xem mọi staffId])
        A2([CRUD thay mặt nhân viên])
        A3([Import / Export])
    end

    subgraph Rules["Gói: Ràng buộc nội dung"]
        R1([ResearchType enum])
        R2([PublishedDate ≤ now+1y])
        R3([Upsert StaffId+Title+Year])
    end

    Staff --> SelfPkg
    Admin --> SelfPkg
    Admin --> AdminPkg
    SelfPkg --> Rules
    AdminPkg --> Rules
```

### 7.3 Actors

| Actor | Loại | Mô tả |
|-------|------|--------|
| **Nhân viên** | Primary | JWT đã login; list/paged ép `staffId=me`; CRUD chỉ công trình `StaffId == sub` (`CanManageStaff`) |
| **Admin** | Primary | Role `Admin`; xem/CRUD mọi nhân viên; import/export |
| **UsersService** | Supporting | Validate / enrich nhân viên; resolve `StaffUsername` khi import |
| **Gateway / Auth** *(ngầm)* | Supporting | JWT edge; tiền điều kiện mọi UC API (trừ `/health`) |

### 7.4 Danh sách Use Case

| ID | Use Case | Actor chính | Include / Extend | API |
|----|----------|-------------|------------------|-----|
| UC-01 | Xem danh sách công trình | Nhân viên, Admin | Non-Admin ép `staffId=me`; enrich StaffFullName | `GET /api/research-works` |
| UC-02 | Xem phân trang / lọc / tìm | Nhân viên, Admin | filter `researchType`; Non-Admin `staffId=me` | `GET /api/research-works/paged` |
| UC-03 | Xem chi tiết theo Id | Chủ sở hữu / Admin | `CanManageStaff(StaffId)` | `GET /api/research-works/{id}` |
| UC-04 | Tạo công trình | Nhân viên, Admin | validate Users; Non-Admin StaffId = me | `POST /api/research-works` |
| UC-05 | Cập nhật công trình | Chủ sở hữu / Admin | ownership; validate Type / PublishedDate | `PUT /api/research-works/{id}` |
| UC-06 | Xóa công trình | Chủ sở hữu / Admin | `CanManageStaff` | `DELETE /api/research-works/{id}` |
| UC-07 | Export CSV/XLSX | Admin | theo bộ lọc hiện có | `GET /api/research-works/export` |
| UC-08 | Tải template import | Admin | headers `ImportHeaders` | `GET /api/research-works/import-template` |
| UC-09 | Import upsert | Admin | upsert `(StaffId, Title, Year)`; Year từ cột Year hoặc PublishedDate | `POST /api/research-works/import` |
| UC-10 | Health check | Hệ thống / Ops | kiểm tra `ResearchWorksDb` | `GET /health` |

### 7.5 Quan hệ Include / Extend

| Quan hệ | Từ → Đến | Ý nghĩa |
|---------|----------|---------|
| «include» | UC-01, UC-02 → Scope staff | Non-Admin bỏ qua query staffId khác → ép `me` |
| «include» | UC-03…UC-06 → CanManageStaff | Admin hoặc `StaffId == sub` |
| «include» | UC-04, UC-05 → Validate Users | `StaffId` phải tồn tại trên UsersService |
| «include» | UC-04, UC-05 → Validate nội dung | `ResearchType` enum; `PublishedDate` ≤ now+1 năm |
| «include» | UC-01…UC-03 → Enrich DTO | `StaffFullName` + `ResearchTypeLabel` |
| «include» | UC-09 → UC-04 hoặc UC-05 | Lookup `(StaffId, Title, Year)` → create hoặc update |
| «include» | UC-09 → Resolve StaffUsername | Users GetByUsername khi import |
| «extend» | UC-09 ← Year từ PublishedDate | Thiếu cột Year → lấy năm từ `PublishedDate` |

### 7.6 Ràng buộc nghiệp vụ gắn Use Case

```text
«precondition» mọi UC API (trừ /health)
  └─ JWT hợp lệ HOẶC X-Internal-Service-Key (→ role Admin)

UC-01 / UC-02 Non-Admin
  └─ ép staffId = claim sub (không xem công trình người khác)

UC-03 / UC-05 / UC-06 Ownership
  └─ CanManageStaff(StaffId)  (Admin hoặc self)

UC-04 Create
  ├─ Title bắt buộc; StaffId hợp lệ (Users)
  ├─ ResearchType ∈ { Paper, Project, Book, Conference, Other }
  ├─ PublishedDate (nếu có) ≤ UtcNow + 1 năm
  └─ Non-Admin: StaffId = me (không tạo hộ người khác)

UC-05 Update
  ├─ Partial + ownership
  └─ Đổi StaffId (nếu cho phép) → validate Users + CanManageStaff

UC-07 / UC-08 / UC-09
  └─ Role Admin; import max 10 MB; .csv / .xlsx
     Upsert key = (StaffId, Title, Year)
     Year = cột Year HOẶC năm của PublishedDate

ResearchType
  └─ Paper=0, Project=1, Book=2, Conference=3, Other=4
```

---

### 8. User Story Mapping

**Persona:** Nhân viên (nghiên cứu), Admin, Frontend CV.

```text
EPIC: Quản lý công trình nghiên cứu (ResearchWorksService)
│
├─ ACTIVITY: Xem công trình của tôi
│   ├─ US-01  Nhân viên xem danh sách công trình của mình (list/paged).
│   ├─ US-02  Xem chi tiết một công trình.
│   ├─ US-03  Lọc theo loại (Paper/Project/Book/Conference/Other).
│   └─ US-04  CV / hồ sơ hiển thị công trình theo staffId.
│
├─ ACTIVITY: Cập nhật hồ sơ nghiên cứu
│   ├─ US-05  Thêm công trình cho chính tôi.
│   ├─ US-06  Sửa thông tin / loại / ngày công bố / file.
│   └─ US-07  Xóa công trình của tôi.
│
├─ ACTIVITY: Quản trị toàn hệ thống
│   ├─ US-08  Admin xem và CRUD công trình mọi nhân viên.
│   ├─ US-09  Admin export CSV/XLSX theo bộ lọc.
│   └─ US-10  Admin import hàng loạt (upsert Staff+Title+Year).
│
└─ ACTIVITY: Toàn vẹn & bảo mật
    ├─ US-11  Staff/Type/Title/ngày công bố phải hợp lệ.
    └─ US-12  Non-owner không xem/sửa dữ liệu người khác (403).
```

#### MoSCoW

| ID | Story | Priority | Endpoint / cơ chế |
|----|-------|----------|-------------------|
| US-01 | List của tôi | Must | `GET /`, `GET /paged` |
| US-02 | Chi tiết | Must | `GET /{id}` |
| US-03 | Filter type | Should | query `researchType` |
| US-04 | CV theo staffId | Must | Gateway + `staffId` |
| US-05 | Create | Must | `POST /` |
| US-06 | Update | Must | `PUT /{id}` |
| US-07 | Delete | Must | `DELETE /{id}` |
| US-08 | Admin CRUD toàn bộ | Must | ownership override |
| US-09 | Export | Should | `GET /export` |
| US-10 | Import upsert | Should | `POST /import` |
| US-11 | Validate | Must | `ValidateAsync` |
| US-12 | Ownership | Must | `CanManageStaff` |

Chưa đáp ứng (backlog): unique constraint `(StaffId, Title, Year)`; soft delete; `UpdatedAt`; đồng bộ RabbitMQ với UserProfiles.

#### Story → Component

```mermaid
flowchart LR
    subgraph Stories
        US05[US-05 Create]
        US10[US-10 Import]
        US04[US-04 CV]
        US12[US-12 Ownership]
    end
    subgraph Components
        C[ResearchWorksController]
        S[ResearchWorkAppService]
        R[ResearchWorkRepository]
        U[UsersApiClient]
    end

    US05 --> C --> S
    US05 --> U
    US05 --> R
    US12 --> C
    US10 --> S --> U
    US10 --> R
    US04 --> C --> S --> R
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
      ├─ AddResearchWorksDatabase → ResearchWorksDbContext
      ├─ AddHttpClient<IUsersApiClient> → UsersService :5005
      │     + InternalServiceKeyHandler
      ├─ AddScoped<IResearchWorkRepository, ResearchWorkRepository>
      └─ AddScoped<IResearchWorkAppService, ResearchWorkAppService>
      ▼
InitializeResearchWorksDatabaseAsync() → EnsureCreated (retry)
      ▼
CORS → Authentication → Authorization → Controllers
GET /health → CanConnectAsync(ResearchWorksDb)
```

Không Redis, MassTransit hoặc background job. Mỗi request dùng scope mới cho AppService, Repository và DbContext.

### 2. Phân quyền theo nhân sự

| Hành động | Ai được | Cơ chế |
|-----------|---------|--------|
| List / paged | User đã đăng nhập | Non-Admin bị ép `staffId = me` |
| Get by id | Chủ sở hữu hoặc Admin | `CanManageStaff(result.StaffId)` |
| Create | Chủ sở hữu hoặc Admin | `CanManageStaff(dto.StaffId)` |
| Update | Chủ sở hữu hoặc Admin | Kiểm cả `StaffId` cũ và mới |
| Delete | Chủ sở hữu hoặc Admin | Kiểm `StaffId` hiện tại |
| Export / Import / Template | Admin | `[Authorize(Roles = Admin)]` |

`CanManageStaff(staffId)` = role Admin hoặc `GetUserId() == staffId`.

`StaffId` là tham chiếu logic tới Users/UserProfiles; không có foreign key SQL giữa hai database.

### 3. Mô hình dữ liệu và loại công trình

```
ResearchWorksDb.ResearchWorks
      ├─ Id (Guid)
      ├─ StaffId → Users.UserId
      ├─ Title
      ├─ ResearchType (byte)
      ├─ Role / Organization
      ├─ PublishedDate?
      ├─ Description / FileUrl?
      └─ CreatedAt
```

| `ResearchType` | Giá trị | Nhãn |
|----------------|---------|------|
| Paper | 1 | Bài báo khoa học |
| Project | 2 | Đề tài / NCKH |
| Book | 3 | Sách / chương sách |
| Conference | 4 | Hội nghị / hội thảo |
| Other | 5 | Khác |

### 4. Tạo / cập nhật / xóa

```
POST /api/research-works
      │  JWT + CanManageStaff(StaffId)
      ▼
ValidateAsync
      ├─ StaffId ≠ Empty và tồn tại trong UsersService
      ├─ Title trim, length 1–255
      ├─ ResearchType ∈ 1..5
      ├─ Role ≤ 100
      ├─ Organization ≤ 150
      ├─ PublishedDate không quá today + 1 năm
      ├─ Description ≤ 500
      └─ FileUrl ≤ 255
      ▼
new ResearchWork { Id = NewGuid(), CreatedAt = UtcNow }
      → AddAsync → MapOneAsync (+ StaffFullName)
```

Update validate lại toàn bộ dữ liệu và có thể đổi `StaffId`, nhưng Controller bắt buộc caller quản lý được cả chủ cũ và chủ mới. Delete là hard delete.

### 5. Đọc danh sách và tìm kiếm

```
GET /api/research-works?staffId=&researchType=
GET /api/research-works/paged?page=&pageSize=&q=&staffId=&researchType=
      │
      ├─ Non-Admin: staffId bị ghi đè = me
      ├─ filter: StaffId, ResearchType
      ├─ q: Approximate(Title, Role, Organization, Description)
      └─ sort:
            PublishedDate DESC
            → CreatedAt DESC
            → Title ASC
```

`MapListAsync` gọi UsersService một lần để tạo `StaffId → FullName`; `MapOneAsync` gọi theo ID.

### 6. Import / Export

**Headers:**

`StaffUsername`, `Title`, `Year`, `ResearchType`, `Role`, `Organization`, `PublishedDate`, `Description`, `FileUrl`

```
Import (Admin, tối đa 10 MB)
      ├─ bắt buộc: StaffUsername, Title
      ├─ StaffUsername → Users.GetByUsernameAsync → StaffId
      ├─ Year optional (int)
      ├─ PublishedDate optional; nếu có và Year trống → Year = PublishedDate.Year
      ├─ ResearchType mặc định Other=5 nếu parse byte thất bại
      ├─ lookup theo (StaffId, Title, Year)
      │     ├─ chưa có → CreateAsync
      │     └─ đã có  → UpdateAsync
      └─ trả ImportResult { created, updated, skipped, errors[] }
```

`Year` chỉ là cột hỗ trợ tìm bản ghi khi import, không được lưu thành field riêng; năm thực tế được suy ra từ `PublishedDate`.

Export ghi `Year = PublishedDate.Year`, đồng thời vẫn xuất đầy đủ `PublishedDate`.

Lưu ý: database chỉ có index `(StaffId, Title)`, không có unique constraint. API CRUD thường vẫn cho phép hai bản ghi trùng tiêu đề/năm; cơ chế upsert chỉ áp dụng trong import.

### 7. Gọi chéo UsersService

```
ResearchWorksService
      │  HttpClient + X-Internal-Service-Key
      ▼
UsersService :5005
      GET api/users/{id} → validate StaffId / map một người
      GET api/users      → name map / username import-export
```

`GetByUsernameAsync` tải toàn bộ users rồi lọc username không phân biệt hoa thường. Lỗi HTTP được chuyển thành `null` hoặc danh sách rỗng.

### 8. Liên kết hồ sơ CV

```
ProfileCvView / ProfileLinkedRecords
      └─ GET /api/research-works?staffId={userId} qua Gateway
            → hiển thị công trình nghiên cứu trong CV
```

Không có RabbitMQ đồng bộ với UserProfilesService; frontend ghép dữ liệu theo `StaffId`.

### 9. Phân loại lỗi

| Trường hợp | HTTP |
|------------|------|
| JWT thiếu / invalid, không lấy được `me` | `401` |
| Không phải chủ sở hữu / Admin | `403` |
| Không tìm thấy công trình | `404` |
| Staff/type/date/field không hợp lệ | `400` |
| File import rỗng hoặc sai định dạng | `400` |
| Health không kết nối DB | `503` |

---

## Chi tiết từng file & biến / trường

### `Program.cs`

| Thành phần | Việc |
|------------|------|
| `EnvLoader.Load()` | Đọc `.env` |
| `AddResearchWorksDatabase` | Đăng ký `ResearchWorksDb` |
| `AddHttpClient<IUsersApiClient>` | Base URL Users + Internal Key |
| Repository / AppService | Scoped DI |
| `/health` | Trạng thái service và database |

### `Controllers/ResearchWorksController.cs`

| Action | Tham số chính | Việc |
|--------|---------------|------|
| `GetAll` | `staffId`, `researchType` | Non-Admin ép self |
| `GetPaged` | `page`, `pageSize`, `q`, filters | Phân trang |
| `GetById` | `id` | Load rồi kiểm ownership |
| `Create` | `CreateResearchWorkDto` | Kiểm StaffId |
| `Update` | `id`, `UpdateResearchWorkDto` | Kiểm StaffId cũ và mới |
| `Delete` | `id` | Hard delete |
| Export / Import / Template | format, file | Admin |

Route cố định: `api/research-works`.

### `Entities/ResearchWork.cs`

| Field | Ý nghĩa |
|-------|---------|
| `Id` | Guid PK |
| `StaffId` | UserId nhân viên |
| `Title` | Tiêu đề, max 255 |
| `ResearchType` | Enum byte |
| `Role` | Vai trò, max 100 |
| `Organization` | Cơ quan / tạp chí, max 150 |
| `PublishedDate` | Ngày công bố optional |
| `Description` | Mô tả, max 500 |
| `FileUrl` | URL file optional, max 255 |
| `CreatedAt` | UTC lúc tạo |

### `Dto/ResearchWorkDtos.cs`

| Record / helper | Nội dung |
|-----------------|----------|
| `ResearchWorkDto` | Entity + `StaffFullName`, `ResearchTypeLabel` |
| `CreateResearchWorkDto` | Dữ liệu tạo |
| `UpdateResearchWorkDto` | Dữ liệu cập nhật đầy đủ |
| `ResearchWorkLabels.TypeOf` | Enum → nhãn tiếng Việt |
| `ResearchWorkLabels.IsValidType` | `Enum.IsDefined` |

### `Data/ResearchWorksDbContext.cs`

| Cấu hình | Việc |
|----------|------|
| Table `ResearchWorks` | Mapping entity |
| Index | StaffId, ResearchType, PublishedDate, `(StaffId, Title)` |
| Enum | `ResearchType` → byte |
| Max lengths | Khớp validation AppService |

### `Data/DatabaseBootstrap.cs`

`ServiceDatabase.ResearchWorks` → `ResearchWorksDb`; khởi tạo bằng `InitializeServiceDatabaseAsync`.

### `Repositories/IResearchWorkRepository.cs`

Contract cho list/paged/search, lookup `(StaffId, Title, Year)`, get by ID và CRUD.

### `Repositories/ResearchWorkRepository.cs`

| Method | Cơ chế |
|--------|--------|
| `ApplyFilters` | StaffId + ResearchType |
| `ApplySearch` | Title, Role, Organization, Description |
| `GetByStaffTitleYearAsync` | Lookup upsert import |
| `GetAll/GetPaged/SearchAll` | Sort theo ngày công bố / tạo |
| `Add/Update/Delete` | EF Core + SaveChanges |

### `Services/ResearchWorkAppService.cs`

| Thành viên | Việc |
|------------|------|
| `ImportHeaders` | 9 cột CSV/XLSX |
| `ValidateAsync` | Staff tồn tại + giới hạn field/type/date |
| `Create/Update/Delete` | Nghiệp vụ CRUD |
| `ImportAsync` | Username → StaffId; upsert theo staff/title/year |
| `ExportAsync` | Username + Year + các field |
| `MapListAsync/MapOneAsync` | Gắn tên nhân sự |
| `ToDto` | Type byte + nhãn |

### `Messaging/UsersApiClient.cs`

| Method | Việc |
|--------|------|
| `GetByIdAsync` | `GET api/users/{id}` |
| `GetAllAsync` | `GET api/users` |
| `GetByUsernameAsync` | Lọc list theo username |
| `GetNameMapAsync` | `Id → FullName` |
| `ExternalUserDto` | Id, Username, FullName, Email? |

### `Properties/launchSettings.json`

`applicationUrl`: `http://localhost:5016`.

Chi tiết kiến trúc chung: [`../README.md`](../README.md).
