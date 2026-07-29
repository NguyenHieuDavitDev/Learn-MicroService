# InsuranceService

Bảo hiểm (BHXH / BHYT / nghề nghiệp) gắn nhân sự. Port **5013** → **InsuranceDb**. Gateway: `/api/insurance-infos`.

## Cấu trúc thư mục

```
InsuranceService/
├── InsuranceService.csproj
├── Program.cs
├── appsettings.json
├── README.md
├── Controllers/
│   └── InsuranceInfosController.cs ← api/insurance-infos (+ expiring, import/export)
├── Dto/
│   └── InsuranceDtos.cs            ← InsuranceInfoDto, Create/Update, InsuranceLabels
├── Entities/
│   └── InsuranceInfo.cs            ← Entity + InsuranceType / InsuranceStatus enums
├── Data/
│   ├── InsuranceDbContext.cs
│   └── DatabaseBootstrap.cs        ← InsuranceDb, EnsureCreated
├── Repositories/
│   ├── IInsuranceRepository.cs
│   └── InsuranceRepository.cs      ← filter, search, MarkExpired, unique số BH
├── Services/
│   └── InsuranceAppService.cs      ← validate, CRUD, auto-expire, import/export
├── Messaging/
│   └── UsersApiClient.cs           ← HTTP → UsersService :5005
└── Properties/
    └── launchSettings.json         ← Port 5013
```

## Luồng tổng

`Controller` → `InsuranceAppService` → `InsuranceRepository` → `InsuranceDb`  
Validate / enrich nhân sự: `UsersApiClient` → UsersService (`:5005`).

---

## Phân tích Class Diagram

Ký hiệu visibility: `+` public · `-` private · `#` protected · «interface» / «record» / «enumeration» / «static». `$` = static, `*` = extension method.

### Sơ đồ tổng quan

```mermaid
classDiagram
    direction TB

    class InsuranceInfosController {
        -IInsuranceAppService _insurances
        +GetAll(Guid?, byte?, byte?) IActionResult
        +GetPaged(...) ActionResult
        +Export(...) IActionResult
        +ImportTemplate(string) IActionResult
        +Import(IFormFile, string?) ActionResult
        +GetExpiring(int) IActionResult
        +GetById(Guid) IActionResult
        +Create(CreateInsuranceInfoDto) IActionResult
        +Update(Guid, UpdateInsuranceInfoDto) IActionResult
        +Delete(Guid) IActionResult
        -ResolveFormat(string, string?) TabularFormat$
    }

    class IInsuranceAppService {
        <<interface>>
        +GetAllAsync(Guid?, byte?, byte?)
        +GetPagedAsync(PagedQuery, ...)
        +ExportAsync(...)
        +GetImportTemplateAsync(TabularFormat)
        +ImportAsync(Stream, TabularFormat)
        +GetExpiringAsync(int)
        +GetByIdAsync(Guid)
        +CreateAsync(CreateInsuranceInfoDto)
        +UpdateAsync(Guid, UpdateInsuranceInfoDto)
        +DeleteAsync(Guid)
    }

    class InsuranceAppService {
        +ImportHeaders string[]$
        -ExpiringSoonDays int$
        -IInsuranceRepository _insurances
        -IUsersApiClient _users
        -RefreshExpiredAsync()
        -ValidateAsync(...)
        -MapListAsync(List~InsuranceInfo~)
        -MapOneAsync(InsuranceInfo)
        -ApplyExpiry(InsuranceStatus, DateOnly?)$
        -NormalizeNumber(string?)$
        -ToDto(InsuranceInfo, string?)$
        -ParseDecimal(string?, decimal)$
        -ParseByte(string?, byte)$
    }

    class IInsuranceRepository {
        <<interface>>
        +GetPagedAsync(...)
        +SearchAllAsync(...)
        +GetAllAsync(Guid?, byte?, byte?)
        +GetExpiringAsync(int)
        +GetByIdAsync(Guid)
        +GetByNumberAsync(string)
        +NumberExistsAsync(string, Guid?)
        +AddAsync(InsuranceInfo)
        +UpdateAsync(InsuranceInfo)
        +MarkExpiredAsync(DateOnly)
        +DeleteAsync(Guid)
    }

    class InsuranceRepository {
        -InsuranceDbContext _db
        -ApplyFilters(...)$
        -ApplySearch(IQueryable, string?)$
    }

    class InsuranceInfo {
        +Guid Id
        +Guid StaffId
        +string InsuranceNumber
        +InsuranceType InsuranceType
        +string Provider
        +DateOnly StartDate
        +DateOnly? EndDate
        +decimal SalaryBase
        +InsuranceStatus Status
        +DateTime CreatedAt
        +DateTime? UpdatedAt
    }

    class InsuranceType {
        <<enumeration>>
        Bhxh = 1
        Bhyt = 2
        Occupational = 3
    }

    class InsuranceStatus {
        <<enumeration>>
        Draft = 0
        Active = 1
        Expired = 2
        Cancelled = 3
    }

    class InsuranceDbContext {
        +DbSet~InsuranceInfo~ InsuranceInfos
        #OnModelCreating(ModelBuilder)
    }

    class DatabaseBootstrap {
        <<static>>
        +ServiceDatabase Database$
        +string DatabaseName$
        +AddInsuranceDatabase()*
        +InitializeInsuranceDatabaseAsync()*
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

    class InsuranceInfoDto {
        <<record>>
        +Guid Id
        +Guid StaffId
        +string? StaffFullName
        +string InsuranceTypeLabel
        +string StatusLabel
        +int? DaysUntilEnd
        +bool IsExpiringSoon
    }

    class CreateInsuranceInfoDto {
        <<record>>
        +Guid StaffId
        +string InsuranceNumber
        +byte InsuranceType
        +byte Status
    }

    class UpdateInsuranceInfoDto {
        <<record>>
        +Guid StaffId
        +string InsuranceNumber
        +byte InsuranceType
        +byte Status
    }

    class InsuranceLabels {
        <<static>>
        +TypeOf(InsuranceType) string$
        +StatusOf(InsuranceStatus) string$
        +IsValidType(byte) bool$
        +IsValidStatus(byte) bool$
    }

    InsuranceInfosController --> IInsuranceAppService : dependency
    IInsuranceAppService <|.. InsuranceAppService : realization
    InsuranceAppService --> IInsuranceRepository : uses
    InsuranceAppService --> IUsersApiClient : validates / enriches
    InsuranceAppService ..> InsuranceInfo : creates
    InsuranceAppService ..> InsuranceInfoDto : maps
    InsuranceAppService ..> InsuranceLabels : uses
    IInsuranceRepository <|.. InsuranceRepository : realization
    InsuranceRepository --> InsuranceDbContext : uses
    InsuranceDbContext "1" --> "*" InsuranceInfo : manages
    InsuranceInfo --> InsuranceType : typed by
    InsuranceInfo --> InsuranceStatus : typed by
    DatabaseBootstrap ..> InsuranceDbContext : configures
    IUsersApiClient <|.. UsersApiClient : realization
    UsersApiClient ..> ExternalUserDto : deserializes
    InsuranceInfosController ..> CreateInsuranceInfoDto : receives
    InsuranceInfosController ..> InsuranceInfoDto : returns
```

### Quan hệ tổng hợp

| Quan hệ | Từ → Đến | Ý nghĩa |
|---------|----------|---------|
| **Dependency** | `InsuranceInfosController` → `IInsuranceAppService` | Controller ủy thác CRUD / import-export |
| **Realization** | `InsuranceAppService` → `IInsuranceAppService` | Application service |
| **Realization** | `InsuranceRepository` → `IInsuranceRepository` | Persist + `MarkExpired` |
| **Realization** | `UsersApiClient` → `IUsersApiClient` | HTTP nội bộ tới Users |
| **Association (EF)** | `InsuranceDbContext` → `InsuranceInfo` | Một context quản lý nhiều bản ghi |
| **Dependency** | Entity → `InsuranceType`, `InsuranceStatus` | Hai enum TINYINT |
| **Dependency** | AppService → `IUsersApiClient` | Validate `StaffId`, enrich tên, import theo username |
| **Dependency logic** | `StaffId` → Users/UserProfiles | Không có FK SQL cross-service |
| **Uses (Shared)** | Controller → `AppRoles`, `CanManageStaff` | Ownership hoặc Admin |
| **Uses (Shared)** | AppService/Repository → ImportExport, Pagination, Search | Tabular, phân trang, tìm kiếm |
| **Generalization** | Controller → `ControllerBase`; DbContext → `DbContext` | ASP.NET Core / EF Core |

---

### 1. `InsuranceInfosController` — Presentation

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `InsuranceInfosController` |
| **Namespace** | `InsuranceService.Controllers` |
| **Kế thừa / stereotype** | `ControllerBase`; `[ApiController]`, `[Route("api/insurance-infos")]`, `[Authorize]` |

**Thuộc tính**

| Visibility | Tên | Kiểu |
|------------|-----|------|
| `-` private readonly | `_insurances` | `IInsuranceAppService` |

**Phương thức**

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `+` | `GetAll(staffId?, insuranceType?, status?)` | Non-Admin bị ép `staffId = me` |
| `+` | `GetPaged(...)` | Thêm `q` và `expiringDays` |
| `+` | `GetExpiring(days)` | Admin xem tất cả; user lọc bản ghi của mình |
| `+` | `GetById(Guid)` | Chủ sở hữu hoặc Admin |
| `+` | `Create(CreateInsuranceInfoDto)` | Kiểm tra `CanManageStaff(StaffId)` |
| `+` | `Update(Guid, UpdateInsuranceInfoDto)` | Kiểm tra StaffId cũ và mới |
| `+` | `Delete(Guid)` | Hard delete sau ownership check |
| `+` | `Export` / `ImportTemplate` / `Import` | Chỉ Admin, giới hạn 10 MB |
| `-` static | `ResolveFormat(fileName, format?)` | Query format hoặc phần mở rộng |

---

### 2. `IInsuranceAppService` / `InsuranceAppService` — Application

**Thuộc tính**

| Visibility | Tên | Kiểu | Vai trò |
|------------|-----|------|---------|
| `+` static readonly | `ImportHeaders` | `string[]` | 8 cột CSV/XLSX |
| `-` const | `ExpiringSoonDays` | `int` | `30` |
| `-` private readonly | `_insurances` | `IInsuranceRepository` | Persistence |
| `-` private readonly | `_users` | `IUsersApiClient` | Nhân sự |

**Phương thức public**

| Visibility | Signature | Kết quả |
|------------|-----------|---------|
| `+` | `GetAllAsync` / `GetPagedAsync` / `GetExpiringAsync` / `GetByIdAsync` | Đều gọi `RefreshExpiredAsync` trước |
| `+` | `CreateAsync` / `UpdateAsync` | Validate → `ApplyExpiry` → persist → map |
| `+` | `DeleteAsync(Guid)` | Hard delete |
| `+` | `ExportAsync` / `GetImportTemplateAsync` / `ImportAsync` | Upsert theo `InsuranceNumber` |

**Phương thức private**

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `-` | `RefreshExpiredAsync()` | `MarkExpiredAsync(today)` |
| `-` | `ValidateAsync(...)` | Staff tồn tại, số BH unique, type/status hợp lệ, ngày, lương, provider |
| `-` | `MapListAsync` / `MapOneAsync` | Enrich `StaffFullName` |
| `-` static | `ApplyExpiry(status, endDate)` | Active quá hạn → Expired |
| `-` static | `NormalizeNumber` / `ToDto` / `ParseDecimal` / `ParseByte` | Helpers |

---

### 3. `InsuranceInfo` + 2 enum — Domain

**Thuộc tính `InsuranceInfo`**

| Visibility | Tên | Kiểu | Ghi chú |
|------------|-----|------|---------|
| `+` | `Id` | `Guid` | PK |
| `+` | `StaffId` | `Guid` | Logic → Users |
| `+` | `InsuranceNumber` | `string` | uppercase, ≤ 50, non-unicode |
| `+` | `InsuranceType` | `InsuranceType` | byte 1–3 |
| `+` | `Provider` | `string` | ≤ 150 |
| `+` | `StartDate` / `EndDate` | `DateOnly` / `DateOnly?` | Hiệu lực |
| `+` | `SalaryBase` | `decimal` | decimal(18,2), ≥ 0 |
| `+` | `Status` | `InsuranceStatus` | default Draft |
| `+` | `CreatedAt` / `UpdatedAt` | `DateTime` / `DateTime?` | UTC |

**Enum**

| Enum | Literal → Value | Nhãn |
|------|------------------|------|
| `InsuranceType` | Bhxh=1, Bhyt=2, Occupational=3 | BHXH / BHYT / Bảo hiểm nghề nghiệp |
| `InsuranceStatus` | Draft=0, Active=1, Expired=2, Cancelled=3 | Nháp / Đang hiệu lực / Hết hạn / Đã hủy |

Entity không có method nghiệp vụ.

---

### 4. `IInsuranceRepository` / `InsuranceRepository`

| Visibility | Thành viên | Vai trò |
|------------|------------|---------|
| `-` | `_db : InsuranceDbContext` | EF |
| `+` | `GetAllAsync` / `GetPagedAsync` / `SearchAllAsync` | Filter + search + sort |
| `+` | `GetExpiringAsync(withinDays)` | Active + EndDate trong khoảng |
| `+` | `GetByIdAsync` / `GetByNumberAsync` / `NumberExistsAsync` | Lookup và unique |
| `+` | `AddAsync` / `UpdateAsync` / `DeleteAsync` | CUD |
| `+` | `MarkExpiredAsync(today)` | Bulk Active → Expired |
| `-` static | `ApplyFilters` | staffId, type, status, expiringDays |
| `-` static | `ApplySearch` | Approximate Number + Provider |

---

### 5. `InsuranceDbContext` / `DatabaseBootstrap`

| Class | Members | Quan hệ |
|-------|---------|---------|
| `InsuranceDbContext` | `+ InsuranceInfos`; `# OnModelCreating` (index StaffId, Number, Status, EndDate, composite) | Manages `InsuranceInfo` |
| `DatabaseBootstrap` «static» | `+ Database`, `+ DatabaseName`, `+ AddInsuranceDatabase`, `+ Initialize…` | → `InsuranceDb` |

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
| `InsuranceInfoDto` | «record» | Entity + StaffFullName, TypeLabel, StatusLabel, DaysUntilEnd, IsExpiringSoon | Output |
| `CreateInsuranceInfoDto` / `UpdateInsuranceInfoDto` | «record» | StaffId, Number, Type, Provider, dates, SalaryBase, Status | Input |
| `InsuranceLabels` | «static» | — | `+ TypeOf`, `+ StatusOf`, `+ IsValidType`, `+ IsValidStatus` |

---

### Ma trận phụ thuộc

```text
InsuranceInfosController
        │
        ▼
IInsuranceAppService ◁·· InsuranceAppService
                              │
              ┌───────────────┴───────────────┐
              ▼                               ▼
     IInsuranceRepository              IUsersApiClient
              │                               │
              ▼                               ▼
     InsuranceRepository               UsersApiClient
              │                        → UsersService :5005
              ▼
     InsuranceDbContext ──▶ InsuranceInfo : InsuranceType / InsuranceStatus
              ▲
       DatabaseBootstrap
```

---

## Các sơ đồ phân tích (UML & User Story)

### 1. Sơ đồ Trình tự — Sequence Diagram

#### 1.1 Tạo bản ghi bảo hiểm

```mermaid
sequenceDiagram
    autonumber
    actor User as Nhân viên / Admin
    participant GW as Gateway :5000
    participant C as InsuranceInfosController
    participant S as InsuranceAppService
    participant U as UsersApiClient
    participant US as UsersService :5005
    participant R as InsuranceRepository
    participant DB as InsuranceDb

    User->>GW: POST /api/insurance-infos + JWT + DTO
    GW->>C: forward
    C->>C: CanManageStaff(dto.StaffId)?
    alt Không có quyền
        C-->>User: 403 Forbid
    else Có quyền
        C->>S: CreateAsync(dto)
        S->>U: GetByIdAsync(StaffId)
        U->>US: GET api/users/{id} + Internal Key
        US-->>U: ExternalUserDto | null
        S->>R: NumberExistsAsync(number)
        alt Validate fail
            S-->>C: error
            C-->>User: 400 Bad Request
        else Hợp lệ
            S->>S: ApplyExpiry(status, EndDate)
            S->>R: AddAsync(InsuranceInfo)
            R->>DB: INSERT
            S->>U: GetByIdAsync (enrich FullName)
            S-->>C: InsuranceInfoDto
            C-->>User: 201 Created
        end
    end
```

#### 1.2 Đọc danh sách kèm tự động hết hạn

```mermaid
sequenceDiagram
    autonumber
    actor Client
    participant C as InsuranceInfosController
    participant S as InsuranceAppService
    participant R as InsuranceRepository
    participant U as UsersApiClient

    Client->>C: GET /api/insurance-infos?filters
    alt Non-Admin
        C->>C: staffId := me
    end
    C->>S: GetAllAsync(staffId, type, status)
    S->>R: MarkExpiredAsync(today)
    Note over R: Active + EndDate < today → Expired
    S->>R: GetAllAsync(filters)
    S->>U: GetNameMapAsync()
    S->>S: ToDto (labels + DaysUntilEnd + IsExpiringSoon)
    S-->>Client: 200 List InsuranceInfoDto
```

#### 1.3 Cảnh báo sắp hết hạn

```mermaid
sequenceDiagram
    autonumber
    actor Client
    participant C as InsuranceInfosController
    participant S as InsuranceAppService
    participant R as InsuranceRepository

    Client->>C: GET /expiring?days=30
    C->>S: GetExpiringAsync(days)
    S->>R: MarkExpiredAsync(today)
    S->>S: Clamp days 1..365
    S->>R: GetExpiringAsync(days)
    R-->>S: Active + EndDate trong khoảng, sort EndDate
    S-->>C: List InsuranceInfoDto
    alt Admin
        C-->>Client: 200 toàn bộ
    else Non-Admin
        C->>C: Filter StaffId == me
        C-->>Client: 200 của tôi
    end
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
    D --> E{Staff tồn tại?<br/>Số BH unique uppercase?<br/>Type 1–3?<br/>Status 0–3?<br/>End ≥ Start?<br/>SalaryBase ≥ 0?<br/>Provider ≤ 150?}
    E -->|Fail| Z2([400])
    E -->|OK| F[ApplyExpiry: Active quá hạn → Expired]
    F --> G{Create hay Update?}
    G -->|Create| H[New Guid + CreatedAt + AddAsync]
    G -->|Update| I[Gán field + UpdatedAt + UpdateAsync]
    H --> J[MapOneAsync + labels]
    I --> J
    J --> K([201 / 200])
```

#### 2.2 Phân quyền đọc

```mermaid
flowchart TD
    A([GET list / paged / expiring]) --> B{Admin?}
    B -->|Có| C[Giữ staffId query]
    B -->|Không| D[staffId := me]
    C --> E[RefreshExpired + filter + search]
    D --> E
    E --> F[Enrich StaffFullName + labels]
    F --> G{Endpoint expiring và non-Admin?}
    G -->|Có| H[Filter StaffId == me lần nữa]
    G -->|Không| I([200])
    H --> I
```

---

### 3. Sơ đồ Trạng thái — State Machine Diagram (`InsuranceStatus`)

```mermaid
stateDiagram-v2
    [*] --> Draft: Create (mặc định Status=0)

    Draft --> Active: Update Status=Active
    Draft --> Cancelled: Update Status=Cancelled
    Draft --> [*]: DeleteAsync

    Active --> Expired: MarkExpiredAsync (EndDate < today)\nhoặc ApplyExpiry khi Create/Update
    Active --> Cancelled: Update Status=Cancelled
    Active --> Active: còn hạn (IsExpiringSoon nếu ≤ 30 ngày)
    Active --> [*]: DeleteAsync

    Expired --> Active: Update gia hạn EndDate ≥ today + Status=Active
    Expired --> Cancelled: Update
    Expired --> [*]: DeleteAsync

    Cancelled --> Draft: Update Status=Draft
    Cancelled --> [*]: DeleteAsync

    note right of Active
      Chỉ Active mới được tính
      IsExpiringSoon và xuất hiện
      trong endpoint /expiring
    end note
```

| Trạng thái | Điều kiện / hành vi |
|------------|---------------------|
| **Draft** | Nháp, chưa hiệu lực |
| **Active** | Đang hiệu lực; nếu `EndDate` còn ≤ 30 ngày thì `IsExpiringSoon` |
| **Expired** | Tự đánh dấu qua `MarkExpired` / `ApplyExpiry` |
| **Cancelled** | Hủy thủ công |
| **Deleted** | Hard delete, không còn trong DB |

---

### 4. Sơ đồ Triển khai — Deployment Diagram

```mermaid
flowchart TB
    subgraph ClientNode["Nút Client"]
        Browser["Web / SPA / CV Profile"]
    end

    subgraph EdgeNode["Nút Edge"]
        GW["Gateway YARP :5000<br/>/api/insurance-infos/**"]
    end

    subgraph AppNodes["Nút Application"]
        Ins["«artifact» InsuranceService.dll<br/>Kestrel :5013"]
        Users["«artifact» UsersService.dll<br/>Kestrel :5005"]
    end

    subgraph DataNodes["Nút Data"]
        InsDb[("SQL Server<br/>InsuranceDb<br/>Table: InsuranceInfos")]
        UsersDb[("SQL Server<br/>UsersDb")]
    end

    Browser -->|"JWT Bearer"| GW
    GW -->|"insurance-cluster"| Ins
    Ins -->|"HTTP + InternalServiceKey"| Users
    Ins -->|"EF Core"| InsDb
    Users --> UsersDb
```

| Node | Cổng / tài nguyên |
|------|-------------------|
| Gateway | `:5000` |
| InsuranceService | `:5013` |
| UsersService | `:5005` |
| InsuranceDb | SQL — index StaffId, Number, Status, EndDate |

Không Redis, không RabbitMQ.

---

### 5. Sơ đồ Thành phần — Component Diagram

```mermaid
flowchart TB
    subgraph Ext["External"]
        FE[Frontend / CV]
        GW[Gateway]
        US[UsersService]
        SQL[(InsuranceDb)]
    end

    subgraph InsuranceService["«component» InsuranceService"]
        API["«component» API<br/>InsuranceInfosController"]
        App["«component» Application<br/>InsuranceAppService"]
        Msg["«component» Messaging<br/>UsersApiClient"]
        Dal["«component» Persistence<br/>InsuranceRepository<br/>InsuranceDbContext"]
        Dto["«component» Contracts<br/>InsuranceDtos + Labels"]
        Ent["«component» Domain<br/>InsuranceInfo + 2 enum"]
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
| **Application** | Validate, auto-expire, CRUD, map labels |
| **Messaging** | Validate/enrich Staff |
| **Persistence** | Filter/search, unique số BH, bulk expire |
| **Domain / Contracts** | Entity, 2 enum, DTO, nhãn tiếng Việt |

---

### 6. Sơ đồ Đối tượng — Object Diagram

BHXH đang hiệu lực, còn 20 ngày hết hạn.

```mermaid
classDiagram
    direction LR

    class createDto {
        <<object : CreateInsuranceInfoDto>>
        StaffId = a1...
        InsuranceNumber = "BHXH-2024-001"
        InsuranceType = 1
        Status = 1
        EndDate = today+20d
    }

    class ins1 {
        <<object : InsuranceInfo>>
        Id = f5...
        StaffId = a1...
        InsuranceNumber = "BHXH-2024-001"
        InsuranceType = Bhxh
        Status = Active
        SalaryBase = 12000000.00
        EndDate = today+20d
    }

    class user1 {
        <<object : ExternalUserDto>>
        Id = a1...
        Username = "nguyenvana"
        FullName = "Nguyễn Văn A"
    }

    class dto1 {
        <<object : InsuranceInfoDto>>
        InsuranceTypeLabel = "BHXH"
        StatusLabel = "Đang hiệu lực"
        StaffFullName = "Nguyễn Văn A"
        DaysUntilEnd = 20
        IsExpiringSoon = true
    }

    createDto --> ins1 : creates
    ins1 ..> user1 : StaffId logic
    ins1 --> dto1 : maps
```

| Object | Điểm nổi bật |
|--------|---------------|
| `ins1` | Số BH đã uppercase; Active nên đủ điều kiện `/expiring` |
| `user1` | Chỉ dùng validate/enrich |
| `dto1` | `IsExpiringSoon=true` vì còn ≤ 30 ngày |

---

### 7. Sơ đồ Use Case — Use Case Diagram

**Hệ thống:** InsuranceService (bảo hiểm BHXH/BHYT/nghề nghiệp, hết hạn tự động)  
**Actors chính:** Nhân viên (self), Admin HR.  
**Actors phụ (supporting):** UsersService.

### 7.1 Sơ đồ tổng quan

```mermaid
flowchart TB
    subgraph Actors["Actors"]
        Staff(["«actor»<br/>Nhân viên"])
        Admin(["«actor»<br/>Admin HR"])
        Users(["«actor»<br/>UsersService"])
    end

    subgraph System["«system» InsuranceService"]
        UC01(["UC-01 Xem danh sách bảo hiểm"])
        UC02(["UC-02 Xem phân trang / lọc / tìm kiếm"])
        UC03(["UC-03 Xem bảo hiểm sắp hết hạn"])
        UC04(["UC-04 Xem chi tiết theo Id"])
        UC05(["UC-05 Tạo bảo hiểm"])
        UC06(["UC-06 Cập nhật bảo hiểm"])
        UC07(["UC-07 Xóa bảo hiểm"])
        UC08(["UC-08 Export CSV/XLSX"])
        UC09(["UC-09 Tải template import"])
        UC10(["UC-10 Import upsert bảo hiểm"])
        UC11(["UC-11 Kiểm tra sức khỏe dịch vụ"])
    end

    Staff --> UC01
    Staff --> UC02
    Staff --> UC03
    Staff --> UC04
    Staff --> UC05
    Staff --> UC06
    Staff --> UC07

    Admin --> UC01
    Admin --> UC02
    Admin --> UC03
    Admin --> UC04
    Admin --> UC05
    Admin --> UC06
    Admin --> UC07
    Admin --> UC08
    Admin --> UC09
    Admin --> UC10

    UC01 -.->|«include» RefreshExpired| UC01
    UC02 -.->|«include» RefreshExpired| UC02
    UC03 -.->|«include» RefreshExpired| UC03
    UC04 -.->|«include» RefreshExpired| UC04
    UC01 -.->|«include» enrich StaffFullName| Users
    UC02 -.->|«include» enrich StaffFullName| Users
    UC03 -.->|«include» enrich StaffFullName| Users
    UC04 -.->|«include» enrich StaffFullName| Users
    UC05 -.->|«include» validate StaffId| Users
    UC05 -.->|«include» ApplyExpiry| UC05
    UC06 -.->|«include» validate StaffId| Users
    UC06 -.->|«include» ApplyExpiry| UC06
    UC08 -.->|«include» map StaffId→Username| Users
    UC10 -.->|«include» resolve StaffUsername| Users
    UC10 -.->|«include»| UC05
    UC10 -.->|«include»| UC06
```

> Mermaid không có kiểu `usecaseDiagram` chuẩn UML; sơ đồ trên dùng flowchart với stereotype «actor» / «system» / quan hệ `include` / `extend`.

### 7.2 Sơ đồ theo gói chức năng

```mermaid
flowchart LR
    Staff(["Nhân viên"])
    Admin(["Admin HR"])

    subgraph SelfPkg["Gói: Self / BH của tôi"]
        S1([List / paged của tôi])
        S2([Chi tiết BH của tôi])
        S3([Tạo / sửa / xóa BH của tôi])
        S4([Cảnh báo sắp hết hạn])
    end

    subgraph AdminPkg["Gói: Quản trị HR"]
        A1([Xem mọi bảo hiểm])
        A2([CRUD hộ nhân viên])
        A3([Import / Export / Template])
    end

    subgraph Lifecycle["Gói: Vòng đời trạng thái"]
        L1([Draft / Active / Expired / Cancelled])
        L2([Auto Active→Expired khi quá EndDate])
    end

    Staff --> SelfPkg
    Admin --> SelfPkg
    Admin --> AdminPkg
    SelfPkg --> Lifecycle
    AdminPkg --> Lifecycle
```

### 7.3 Actors

| Actor | Loại | Mô tả |
|-------|------|--------|
| **Nhân viên** | Primary | JWT đã login; chỉ thao tác BH `StaffId == sub` (`CanManageStaff`); list/paged/expiring ép `staffId=me` |
| **Admin HR** | Primary | Role `Admin`; xem mọi BH; CRUD hộ; import/export/template |
| **UsersService** | Supporting | Validate `StaffId`; enrich `StaffFullName`; resolve `StaffUsername` khi import; map Username khi export |
| **Gateway / Auth** *(ngầm)* | Supporting | JWT edge; tiền điều kiện mọi UC API (trừ `/health`) |

### 7.4 Danh sách Use Case

| ID | Use Case | Actor chính | Include / Extend | API |
|----|----------|-------------|------------------|-----|
| UC-01 | Xem danh sách bảo hiểm | Nhân viên, Admin | Non-Admin ép `staffId=me`; include RefreshExpired + enrich | `GET /api/insurance-infos` |
| UC-02 | Xem phân trang / lọc / tìm | Nhân viên, Admin | filter type, status, expiringDays, `q`; include RefreshExpired | `GET /api/insurance-infos/paged` |
| UC-03 | Xem BH sắp hết hạn | Nhân viên, Admin | Active + EndDate trong N ngày; Non-Admin lọc `StaffId==me` | `GET /api/insurance-infos/expiring` |
| UC-04 | Xem chi tiết theo Id | Chủ sở hữu / Admin | `CanManageStaff(StaffId)`; include RefreshExpired | `GET /api/insurance-infos/{id}` |
| UC-05 | Tạo bảo hiểm | Nhân viên, Admin | validate Users; ApplyExpiry; Number unique Upper | `POST /api/insurance-infos` |
| UC-06 | Cập nhật bảo hiểm | Chủ sở hữu / Admin | `CanManageStaff` StaffId cũ & mới; include ApplyExpiry | `PUT /api/insurance-infos/{id}` |
| UC-07 | Xóa bảo hiểm | Chủ sở hữu / Admin | `CanManageStaff(StaffId)` | `DELETE /api/insurance-infos/{id}` |
| UC-08 | Export CSV/XLSX | Admin | map StaffId → Username | `GET /api/insurance-infos/export` |
| UC-09 | Tải template import | Admin | headers `ImportHeaders` | `GET /api/insurance-infos/import-template` |
| UC-10 | Import upsert | Admin | upsert theo `InsuranceNumber`; resolve StaffUsername | `POST /api/insurance-infos/import` |
| UC-11 | Health check | Hệ thống / Ops | kiểm tra `InsuranceDb` | `GET /health` |

### 7.5 Quan hệ Include / Extend

| Quan hệ | Từ → Đến | Ý nghĩa |
|---------|----------|---------|
| «include» | UC-01…UC-04 → RefreshExpired | Active + `EndDate < today` → `Expired` trước khi trả dữ liệu |
| «include» | UC-05, UC-06 → Validate Users | StaffId phải tồn tại qua UsersApiClient |
| «include» | UC-05, UC-06 → ApplyExpiry | Lưu Active nhưng đã quá EndDate → lưu luôn Expired |
| «include» | UC-01…UC-04 → Enrich DTO | StaffFullName + TypeLabel / StatusLabel / DaysUntilEnd / IsExpiringSoon |
| «include» | UC-10 → UC-05 hoặc UC-06 | Upsert theo `InsuranceNumber` uppercase |
| «include» | UC-10 → Resolve StaffUsername | Users GetByUsername → StaffId |
| «include» | UC-08 → Map Username | Users GetAll → StaffId → Username |
| «extend» | UC-02 / UC-03 ← filter expiring | Lọc BH Active có EndDate trong N ngày |

### 7.6 Ràng buộc nghiệp vụ gắn Use Case

```text
«precondition» mọi UC API (trừ /health)
  └─ JWT hợp lệ HOẶC X-Internal-Service-Key (→ role Admin)

UC-01 / UC-02 / UC-03 Non-Admin
  └─ ép staffId = claim sub

UC-04 / UC-05 / UC-06 / UC-07 Ownership
  └─ CanManageStaff(StaffId)  (Admin hoặc self)
     UC-06: check cả StaffId cũ và mới

UC-05 / UC-06 Create-Update
  ├─ InsuranceNumber trim + Upper, ≤ 50, unique
  ├─ InsuranceType ∈ 1..3 (BHXH / BHYT / Occupational)
  ├─ Status ∈ 0..3 (Draft / Active / Expired / Cancelled)
  ├─ EndDate (nếu có) ≥ StartDate; SalaryBase ≥ 0; Provider ≤ 150
  └─ StaffId hợp lệ (Users tồn tại)
     ApplyExpiry: Active + EndDate < today → lưu Expired

UC-01…UC-04 Read
  └─ RefreshExpired trước khi trả (Active quá hạn → Expired)

InsuranceStatus
  └─ Draft=0, Active=1, Expired=2, Cancelled=3

UC-08 / UC-09 / UC-10
  └─ Role Admin; import max 10 MB; .csv / .xlsx
     upsert khóa = InsuranceNumber
```

---

### 8. User Story Mapping

**Persona:** Nhân viên, Admin, Frontend CV.

```text
EPIC: Quản lý bảo hiểm nhân sự (InsuranceService)
│
├─ ACTIVITY: Xem bảo hiểm của tôi
│   ├─ US-01  Nhân viên xem danh sách BH của mình (list/paged).
│   ├─ US-02  Xem chi tiết một bản ghi BH.
│   ├─ US-03  Lọc theo loại BH và trạng thái.
│   └─ US-04  Nhận cảnh báo BH sắp hết hạn (≤ N ngày).
│
├─ ACTIVITY: Cập nhật hồ sơ bảo hiểm
│   ├─ US-05  Thêm bản ghi BH cho chính tôi.
│   ├─ US-06  Sửa thông tin BH, gia hạn hoặc hủy.
│   └─ US-07  Xóa bản ghi BH của tôi.
│
├─ ACTIVITY: Quản trị toàn hệ thống
│   ├─ US-08  Admin xem và CRUD BH mọi nhân viên.
│   ├─ US-09  Admin export CSV/XLSX theo bộ lọc.
│   ├─ US-10  Admin import hàng loạt (upsert theo số BH).
│   └─ US-11  Hệ thống tự chuyển Active → Expired khi quá EndDate.
│
└─ ACTIVITY: Toàn vẹn & bảo mật
    ├─ US-12  Số BH không trùng; Staff/Type/Status phải hợp lệ.
    └─ US-13  Non-owner không xem/sửa dữ liệu người khác (403).
```

#### MoSCoW

| ID | Story | Priority | Endpoint / cơ chế |
|----|-------|----------|-------------------|
| US-01 | List của tôi | Must | `GET /`, `GET /paged` |
| US-02 | Chi tiết | Must | `GET /{id}` |
| US-03 | Filter type/status | Should | query params |
| US-04 | Cảnh báo hết hạn | Should | `GET /expiring` |
| US-05 | Create | Must | `POST /` |
| US-06 | Update / gia hạn / hủy | Must | `PUT /{id}` |
| US-07 | Delete | Must | `DELETE /{id}` |
| US-08 | Admin CRUD toàn bộ | Must | ownership override |
| US-09 | Export | Should | `GET /export` |
| US-10 | Import upsert | Should | `POST /import` |
| US-11 | Auto expire | Must | `MarkExpired` / `ApplyExpiry` |
| US-12 | Validate | Must | AppService |
| US-13 | Ownership | Must | `CanManageStaff` |

#### Story → Component

```mermaid
flowchart LR
    subgraph Stories
        US05[US-05 Create]
        US04[US-04 Expiring]
        US10[US-10 Import]
        US11[US-11 Auto expire]
    end
    subgraph Components
        C[InsuranceInfosController]
        S[InsuranceAppService]
        R[InsuranceRepository]
        U[UsersApiClient]
    end

    US05 --> C --> S
    US05 --> U
    US05 --> R
    US04 --> C
    US04 --> S --> R
    US10 --> S
    US10 --> U
    US11 --> S --> R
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
      ├─ AddInsuranceDatabase → InsuranceDbContext → InsuranceDb
      ├─ AddHttpClient<IUsersApiClient> → UsersService :5005
      │     + InternalServiceKeyHandler
      ├─ AddScoped<IInsuranceRepository, InsuranceRepository>
      └─ AddScoped<IInsuranceAppService, InsuranceAppService>
      ▼
InitializeInsuranceDatabaseAsync()  → EnsureCreated (retry)
      ▼
CORS → Authentication → Authorization → Controllers
GET /health  → CanConnectAsync(InsuranceDb)
```

Không Redis / MassTransit. Mỗi lần đọc list/paged/expiring/get gọi `RefreshExpiredAsync` (Active quá `EndDate` → Expired).

### 2. Phân quyền đọc / ghi

| Hành động | Ai được | Cơ chế |
|-----------|---------|--------|
| List / paged | Đã login | Non-Admin: ép `staffId = me` |
| Get by id | Chủ hoặc Admin | `CanManageStaff(StaffId)` |
| Create | Chủ hoặc Admin | `CanManageStaff(dto.StaffId)` |
| Update | Chủ hoặc Admin | Check **StaffId cũ và mới** |
| Delete | Chủ hoặc Admin | `CanManageStaff(existing.StaffId)` |
| Export / Import / Template | Admin | `[Authorize(Roles = Admin)]` |
| Expiring | Đã login | Admin xem tất cả; user lọc `StaffId == me` |

`CanManageStaff(staffId)` = Admin **hoặc** `GetUserId() == staffId`.

### 3. Mô hình & enum

```
InsuranceDb.InsuranceInfos
      ├─ InsuranceNumber (unique logic, uppercase ≤ 50)
      ├─ StaffId          → Users.UserId (không FK SQL)
      ├─ InsuranceType / Status (byte)
      ├─ Provider, SalaryBase
      └─ StartDate / EndDate?
```

| `InsuranceType` | Giá trị | Nhãn |
|-----------------|---------|------|
| Bhxh | 1 | BHXH |
| Bhyt | 2 | BHYT |
| Occupational | 3 | Bảo hiểm nghề nghiệp |

| `InsuranceStatus` | Giá trị | Nhãn |
|-------------------|---------|------|
| Draft | 0 | Nháp |
| Active | 1 | Đang hiệu lực |
| Expired | 2 | Hết hạn |
| Cancelled | 3 | Đã hủy |

Tự hết hạn:

```
RefreshExpiredAsync (trước hầu hết read)
      └─ Active + EndDate < today  →  Status = Expired

Create / Update
      └─ ApplyExpiry: Active + EndDate < today → lưu luôn Expired
```

### 4. Tạo / cập nhật / xóa

```
POST /api/insurance-infos
        │  JWT + CanManageStaff(StaffId)
        ▼
ValidateAsync
      ├─ StaffId tồn tại (Users HTTP)
      ├─ InsuranceNumber trim + Upper, ≤ 50, unique
      ├─ Type ∈ 1..3, Status ∈ 0..3
      ├─ EndDate ≥ StartDate (nếu có)
      ├─ SalaryBase ≥ 0
      └─ Provider ≤ 150
        ▼
ApplyExpiry → AddAsync → MapOneAsync (+ StaffFullName, labels, DaysUntilEnd)

PUT  — UpdatedAt = UtcNow; check quyền StaffId cũ & mới
DELETE — hard delete
```

### 5. Đọc danh sách & sắp hết hạn

**Filters:** `staffId`, `insuranceType`, `status`, `expiringDays`, `q`  
**Search:** Approximate trên `InsuranceNumber`, `Provider`.

```
GET /api/insurance-infos/expiring?days=30
      ├─ days clamp 1..365
      ├─ Status = Active, EndDate ∈ [today, today+days]
      └─ Non-Admin: chỉ bản ghi của mình
```

DTO computed:

| Field | Công thức |
|-------|-----------|
| `DaysUntilEnd` | `EndDate - today` (null nếu không có EndDate) |
| `IsExpiringSoon` | Active và `DaysUntilEnd ∈ [0, 30]` |
| `InsuranceTypeLabel` / `StatusLabel` | map enum → tiếng Việt |
| `StaffFullName` | enrich Users |

### 6. Import / Export

**Headers:**  
`StaffUsername`, `InsuranceNumber`, `InsuranceType`, `Provider`, `StartDate`, `EndDate`, `SalaryBase`, `Status`

```
Import (Admin, ≤ 10 MB)
      ├─ bắt buộc: StaffUsername, InsuranceNumber, StartDate
      ├─ Users.GetByUsernameAsync → StaffId
      ├─ Type mặc định Bhxh=1; Status mặc định Draft=0
      ├─ số BH normalize Upper
      ├─ đã có số → UpdateAsync
      └─ chưa có  → CreateAsync

Export: map StaffId → Username; Type/Status → byte
```

### 7. Gọi chéo UsersService

```
InsuranceService
      │  HttpClient + X-Internal-Service-Key
      ▼
UsersService :5005
      GET api/users/{id}
      GET api/users          → name map / username / export
```

Không đi Gateway. Không lưu tên NV trong InsuranceDb.

### 8. Liên kết hồ sơ CV

```
ProfileCvView / liên kết hồ sơ (userId đang xem)
      └─ GET /api/insurance-infos?staffId={userId}
            → danh sách BH hiển thị trên CV / tab bảo hiểm
```

Không RabbitMQ sync với UserProfilesService.

### 9. Phân loại lỗi

| Trường hợp | HTTP |
|------------|------|
| Chưa login / không lấy được `me` | `401` |
| Không phải chủ / không Admin | `403 Forbid` |
| Không tìm thấy bảo hiểm | `404` |
| Validate fail (số trùng, staff/type/status sai…) | `400` |
| File import sai / trống | `400` |
| Health DB lỗi | `503` |

---

## Chi tiết từng file & biến / trường

### `Program.cs`
| Bước | Việc |
|------|------|
| `EnvLoader.Load()` | Đọc `.env` |
| `AddInsuranceDatabase` | `InsuranceDb` |
| `AddHttpClient<IUsersApiClient>` | `USERS_SERVICE_URL` / `:5005` + Internal Key |
| `/health` | `{ status, service, database }` |

### `Controllers/InsuranceInfosController.cs`
| Action | Tham số chính | Việc |
|--------|---------------|------|
| `GetAll` | `staffId`, `insuranceType`, `status` | Non-Admin ép `staffId=me` |
| `GetPaged` | + `q`, `expiringDays` | Phân trang |
| `GetExpiring` | `days=30` | Filter hạn + ownership |
| `GetById` | `id` | + `CanManageStaff` |
| `Create` | `CreateInsuranceInfoDto` | + `CanManageStaff(StaffId)` |
| `Update` | `id`, `UpdateInsuranceInfoDto` | Check StaffId cũ và mới |
| `Delete` | `id` | Hard delete |
| `Export` / `Import` / `ImportTemplate` | Admin | Tabular |

Route cố định `api/insurance-infos`.

### `Entities/InsuranceInfo.cs`
| Thành viên | Ý nghĩa |
|------------|---------|
| `InsuranceType` | Bhxh=1, Bhyt=2, Occupational=3 |
| `InsuranceStatus` | Draft=0, Active=1, Expired=2, Cancelled=3 |
| `Id` | Guid PK |
| `StaffId` | Guid = Users.UserId |
| `InsuranceNumber` | Số BH (stored uppercase) |
| `Provider` | Đơn vị bảo hiểm |
| `StartDate` / `EndDate` | Hiệu lực |
| `SalaryBase` | Lương đóng BH `decimal(18,2)` |
| `Status` | Trạng thái |
| `CreatedAt` / `UpdatedAt` | UTC |

### `Dto/InsuranceDtos.cs`
| Record / class | Trường chính |
|----------------|--------------|
| `InsuranceInfoDto` | Entity + `StaffFullName`, type/status labels, `DaysUntilEnd`, `IsExpiringSoon` |
| `CreateInsuranceInfoDto` / `UpdateInsuranceInfoDto` | StaffId, Number, Type, Provider, dates, SalaryBase, Status |
| `InsuranceLabels` | `TypeOf` / `StatusOf` / `IsValidType` / `IsValidStatus` |

### `Data/InsuranceDbContext.cs`
| Cấu hình | Việc |
|----------|------|
| Table `InsuranceInfos` | Index StaffId, Number, Status, EndDate |
| Composite index | `(StaffId, InsuranceType, InsuranceNumber)` |
| Enum | Conversion `byte` |
| `SalaryBase` | `decimal(18,2)` |

### `Data/DatabaseBootstrap.cs`
`ServiceDatabase.Insurance` → `InsuranceDb`; `EnsureCreated`.

### `Repositories/InsuranceRepository.cs`
| Method | Cơ chế |
|--------|--------|
| `ApplyFilters` | staffId, type, status, expiringDays (Active + EndDate window) |
| `ApplySearch` | Approximate Number, Provider |
| `GetByNumberAsync` / `NumberExistsAsync` | Unique số BH |
| `GetExpiringAsync` | Active sắp hết hạn, OrderBy EndDate |
| `MarkExpiredAsync` | Bulk Active → Expired khi EndDate &lt; today |
| `Add` / `Update` / `Delete` | EF SaveChanges |

### `Services/InsuranceAppService.cs`
| Thành viên | Việc |
|------------|------|
| `ImportHeaders` | Cột CSV/XLSX cố định |
| `ExpiringSoonDays = 30` | Ngưỡng `IsExpiringSoon` |
| `RefreshExpiredAsync` | Gọi trước hầu hết read |
| `ValidateAsync` | Staff + số unique + type/status + dates + salary |
| `ApplyExpiry` | Active quá hạn → Expired lúc create/update |
| `Create` / `Update` / `Delete` | Persist + map |
| `ImportAsync` | Username → StaffId; upsert theo số BH |
| `ToDto` / `MapListAsync` / `MapOneAsync` | Labels + computed flags + StaffFullName |

Deps: `IInsuranceRepository`, `IUsersApiClient`.

### `Messaging/UsersApiClient.cs`
| Method | Việc |
|--------|------|
| `GetByIdAsync` | `GET api/users/{id}` |
| `GetAllAsync` / `GetByUsernameAsync` | List + filter Username |
| `GetNameMapAsync` | `Id → FullName` |
| `ExternalUserDto` | Id, Username, FullName, Email? |

Lỗi HTTP → `null` / `[]` (không ném).

### `Properties/launchSettings.json`
`applicationUrl`: `http://localhost:5013`.

Chi tiết kiến trúc chung: [`../README.md`](../README.md).
