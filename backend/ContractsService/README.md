# ContractsService

Hợp đồng lao động gắn nhân sự (có pool chưa gán). Port **5012** → **ContractsDb**. Gateway: `/api/contracts`.

## Cấu trúc thư mục

```
ContractsService/
├── ContractsService.csproj
├── Program.cs
├── appsettings.json
├── README.md
├── Controllers/
│   └── ContractsController.cs      ← api/contracts (+ assign, expiring, import/export)
├── Dto/
│   └── ContractDtos.cs             ← ContractDto, Create/Update, Assign, StatusLabels
├── Entities/
│   └── Contract.cs                 ← Contract + ContractStatus enum
├── Data/
│   ├── ContractsDbContext.cs
│   └── DatabaseBootstrap.cs        ← ContractsDb + patch cột UserId
├── Repositories/
│   ├── IContractRepository.cs
│   └── ContractRepository.cs       ← filter, search, MarkExpired, CRUD
├── Services/
│   └── ContractAppService.cs       ← validate, CRUD, assign, import/export, map
├── Messaging/
│   ├── TypesApiClient.cs           ← HTTP → TypesService :5011
│   └── UsersApiClient.cs           ← HTTP → UsersService :5005
└── Properties/
    └── launchSettings.json         ← Port 5012
```

## Luồng tổng

`Controller` → `ContractAppService` → `ContractRepository` → `ContractsDb`  
Enrich / validate: `TypesApiClient` + `UsersApiClient`.

---

## Phân tích Class Diagram

Ký hiệu visibility: `+` public · `-` private · `#` protected · `~` internal · «interface» / «record» / «enumeration» / «static». `$` = static, `*` = extension method.

### Sơ đồ tổng quan (Mermaid)

```mermaid
classDiagram
    direction TB

    class ContractsController {
        -IContractAppService _contracts
        +GetAll(byte?, Guid?, Guid?, bool?) IActionResult
        +GetPaged(...) ActionResult
        +Export(...) IActionResult
        +ImportTemplate(string) IActionResult
        +Import(IFormFile, string?) ActionResult
        +GetExpiring(int) IActionResult
        +GetById(Guid) IActionResult
        +Create(CreateContractDto) IActionResult
        +Update(Guid, UpdateContractDto) IActionResult
        +Assign(Guid, AssignContractDto) IActionResult
        +Delete(Guid) IActionResult
        -ResolveFormat(string, string?) TabularFormat$
    }

    class IContractAppService {
        <<interface>>
        +GetAllAsync(byte?, Guid?, Guid?, bool?)
        +GetPagedAsync(PagedQuery, ...)
        +ExportAsync(...)
        +GetImportTemplateAsync(TabularFormat)
        +ImportAsync(Stream, TabularFormat)
        +GetExpiringAsync(int)
        +GetByIdAsync(Guid)
        +CreateAsync(CreateContractDto)
        +UpdateAsync(Guid, UpdateContractDto)
        +AssignAsync(Guid, AssignContractDto)
        +DeleteAsync(Guid)
    }

    class ContractAppService {
        +ImportHeaders string[]$
        -ExpiringSoonDays int$
        -IContractRepository _contracts
        -ITypesApiClient _types
        -IUsersApiClient _users
        -RefreshExpiredAsync()
        -ValidateAsync(...)
        -MapListAsync(List~Contract~)
        -MapOneAsync(Contract)
        -ApplyExpiry(ContractStatus, DateOnly?)$
        -NormalizeCode(string?)$
        -ToDto(Contract, string?, string?)$
    }

    class IContractRepository {
        <<interface>>
        +GetPagedAsync(...)
        +SearchAllAsync(...)
        +GetAllAsync(...)
        +GetExpiringAsync(int)
        +GetByIdAsync(Guid)
        +GetByCodeAsync(string)
        +CodeExistsAsync(string, Guid?)
        +AddAsync(Contract)
        +UpdateAsync(Contract)
        +UpdateRangeAsync(IEnumerable)
        +MarkExpiredAsync(DateOnly)
        +DeleteAsync(Guid)
    }

    class ContractRepository {
        -ContractsDbContext _db
        -ApplyFilters(...)$
        -ApplySearch(IQueryable, string?)$
    }

    class Contract {
        +Guid Id
        +string ContractCode
        +Guid? UserId
        +Guid TypeItemId
        +DateOnly StartDate
        +DateOnly? EndDate
        +decimal Salary
        +decimal Allowance
        +int WorkingHours
        +ContractStatus Status
        +DateOnly? SignedDate
        +string Notes
        +DateTime CreatedAt
        +DateTime? UpdatedAt
    }

    class ContractStatus {
        <<enumeration>>
        Draft = 0
        Active = 1
        Expired = 2
        Terminated = 3
    }

    class ContractsDbContext {
        +DbSet~Contract~ Contracts
        #OnModelCreating(ModelBuilder)
    }

    class DatabaseBootstrap {
        <<static>>
        +ServiceDatabase Database$
        +AddContractsDatabase()*
        +InitializeContractsDatabaseAsync()*
    }

    class ITypesApiClient {
        <<interface>>
        +GetByIdAsync(Guid)
        +GetByNameAsync(string)
        +GetAllAsync()
        +GetNameMapAsync()
    }
    class TypesApiClient {
        -HttpClient _http
    }
    class TypeItemDto {
        <<record>>
        +Guid Id
        +string Name
        +string Description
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

    class ContractDto {
        <<record>>
        +Guid Id
        +string ContractCode
        +Guid? UserId
        +int? DaysUntilEnd
        +bool IsExpiringSoon
    }
    class CreateContractDto {
        <<record>>
        +string ContractCode
        +Guid? UserId
        +Guid TypeItemId
        +byte Status
    }
    class UpdateContractDto {
        <<record>>
        +string ContractCode
        +Guid? UserId
        +Guid TypeItemId
    }
    class AssignContractDto {
        <<record>>
        +Guid? UserId
    }
    class ContractStatusLabels {
        <<static>>
        +Of(ContractStatus) string$
        +IsValid(byte) bool$
    }

    ContractsController --> IContractAppService : dependency
    IContractAppService <|.. ContractAppService : realization
    ContractAppService --> IContractRepository : uses
    ContractAppService --> ITypesApiClient : uses
    ContractAppService --> IUsersApiClient : uses
    ContractAppService ..> Contract : creates
    ContractAppService ..> ContractDto : maps
    ContractAppService ..> ContractStatusLabels : uses
    IContractRepository <|.. ContractRepository : realization
    ContractRepository --> ContractsDbContext : uses
    ContractsDbContext "1" --> "*" Contract : manages
    Contract --> ContractStatus : typed by
    DatabaseBootstrap ..> ContractsDbContext : configures
    ITypesApiClient <|.. TypesApiClient : realization
    TypesApiClient ..> TypeItemDto : deserializes
    IUsersApiClient <|.. UsersApiClient : realization
    UsersApiClient ..> ExternalUserDto : deserializes
    ContractsController ..> CreateContractDto : receives
    ContractsController ..> AssignContractDto : receives
    ContractsController ..> ContractDto : returns
```

### Quan hệ tổng hợp

| Quan hệ (UML) | Từ → Đến | Ý nghĩa |
|---------------|----------|---------|
| **Dependency** | `ContractsController` → `IContractAppService` | Ủy thác CRUD / assign / import-export |
| **Realization** | `ContractAppService` → `IContractAppService` | Application service |
| **Realization** | `ContractRepository` → `IContractRepository` | Persist + `MarkExpired` |
| **Realization** | `TypesApiClient` / `UsersApiClient` → interfaces | HTTP sang Types / Users |
| **Association (EF)** | `ContractsDbContext` → `Contract` | 1 context – N bản ghi |
| **Dependency** | Entity → `ContractStatus` | Enum TINYINT 0–3 |
| **Dependency** | AppService → Types + Users clients | Validate `TypeItemId` / `UserId`, enrich tên |
| **Dependency (DTO)** | Controller/Service ↔ DTO | Request/Response + `AssignContractDto` |
| **Uses (Shared)** | Controller → `CanManageStaff` / `AppRoles` | Ownership + pool chỉ Admin |
| **Uses (Shared)** | AppService → `TabularIO` / `PagedQuery` | Import-export & phân trang |
| **Generalization** | Controller → `ControllerBase`; DbContext → `DbContext` | ASP.NET / EF |

---

### 1. `ContractsController` — Presentation

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `ContractsController` |
| **Namespace** | `ContractsService.Controllers` |
| **Kế thừa / Stereotype** | `ControllerBase`; `[ApiController]`, `[Route("api/[controller]")]`, `[Authorize]` |

**Thuộc tính**

| Visibility | Tên | Kiểu | Ghi chú |
|------------|-----|------|---------|
| `-` private readonly | `_contracts` | `IContractAppService` | DI |

**Phương thức**

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `+` | `GetAll(status?, typeItemId?, userId?, unassignedOnly?)` | Non-Admin ép `userId=me`, bỏ pool |
| `+` | `GetPaged(...)` | + `q`, `expiringDays` |
| `+` | `GetExpiring(days)` | Admin all; user filter `UserId==me` |
| `+` | `GetById(Guid)` | Pool chỉ Admin; có UserId → `CanManageStaff` |
| `+` | `Create(CreateContractDto)` | Không gửi UserId + non-Admin → gán `me` |
| `+` | `Update(Guid, UpdateContractDto)` | Non-Admin không đổi `UserId` |
| `+` | `Assign(Guid, AssignContractDto)` | Admin gắn/gỡ hồ sơ |
| `+` | `Delete(Guid)` | Hard delete + ownership |
| `+` | `Export` / `ImportTemplate` / `Import` | Admin only |
| `-` static | `ResolveFormat(fileName, format?)` | Query hoặc đuôi `.csv`/`.xlsx` |

**Mối quan hệ**: Dependency → `IContractAppService` + DTO + Shared (`AppRoles`, `CanManageStaff`). Không gọi Repository trực tiếp.

---

### 2. `IContractAppService` / `ContractAppService` — Application

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `IContractAppService` («interface»), `ContractAppService` |
| **Namespace** | `ContractsService.Services` |

**Thuộc tính**

| Visibility | Tên | Kiểu | Ghi chú |
|------------|-----|------|---------|
| `+` static readonly | `ImportHeaders` | `string[]` | Cột CSV/XLSX cố định |
| `-` const | `ExpiringSoonDays` | `int` | `30` |
| `-` private readonly | `_contracts` | `IContractRepository` | Persist |
| `-` private readonly | `_types` | `ITypesApiClient` | Loại HĐ |
| `-` private readonly | `_users` | `IUsersApiClient` | Nhân sự |

**Phương thức public**

| Visibility | Signature | Kết quả |
|------------|-----------|---------|
| `+` | `GetAllAsync` / `GetPagedAsync` / `GetExpiringAsync` / `GetByIdAsync` | Trước hết `RefreshExpiredAsync` |
| `+` | `CreateAsync` / `UpdateAsync` | Validate → `ApplyExpiry` → persist → map |
| `+` | `AssignAsync(id, AssignContractDto)` | Chỉ đổi `UserId` (+ validate user nếu gắn) |
| `+` | `DeleteAsync(Guid)` | Hard delete |
| `+` | `ExportAsync` / `GetImportTemplateAsync` / `ImportAsync` | Tabular; upsert theo `ContractCode` |

**Phương thức private**

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `-` | `RefreshExpiredAsync()` | `MarkExpiredAsync(today)` |
| `-` | `ValidateAsync(...)` | Code unique Upper, Type/User tồn tại, dates, money, hours, notes |
| `-` | `MapListAsync` / `MapOneAsync` | Enrich TypeName + UserFullName |
| `-` static | `ApplyExpiry(status, endDate)` | Active + EndDate &lt; today → Expired |
| `-` static | `NormalizeCode` / `ToDto` / `ParseDecimal` / `ParseInt` / `ParseByte` | Helpers |

**Mối quan hệ**: Realization interface; Uses Repository + Types + Users; Creates `Contract`; Maps `ContractDto`.

---

### 3. `Contract` / `ContractStatus` — Entity & Enum

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `Contract`, `ContractStatus` |
| **Namespace** | `ContractsService.Entities` |

**Thuộc tính `Contract`**

| Visibility | Tên | Kiểu | Ghi chú |
|------------|-----|------|---------|
| `+` | `Id` | `Guid` | PK |
| `+` | `ContractCode` | `string` | unique, uppercase, max 50 |
| `+` | `UserId` | `Guid?` | null = pool chưa gán |
| `+` | `TypeItemId` | `Guid` | Logic → TypesService |
| `+` | `StartDate` / `EndDate` / `SignedDate` | `DateOnly` / `DateOnly?` | |
| `+` | `Salary` / `Allowance` | `decimal` | decimal(18,2) |
| `+` | `WorkingHours` | `int` | 0–168 |
| `+` | `Status` | `ContractStatus` | default Draft |
| `+` | `Notes` | `string` | max 255 |
| `+` | `CreatedAt` / `UpdatedAt` | `DateTime` / `DateTime?` | UTC |

**Enum `ContractStatus`**

| Literal | Value | Nhãn |
|---------|-------|------|
| `Draft` | 0 | Nháp |
| `Active` | 1 | Đang hiệu lực |
| `Expired` | 2 | Hết hạn |
| `Terminated` | 3 | Chấm dứt |

Không method nghiệp vụ trên entity.

---

### 4. `IContractRepository` / `ContractRepository` — Persistence

| Visibility | Thành viên | Vai trò |
|------------|------------|---------|
| `-` | `_db : ContractsDbContext` | EF |
| `+` | `GetAll` / `GetPaged` / `SearchAll` | Filter + search |
| `+` | `GetExpiringAsync(withinDays)` | Active + EndDate window |
| `+` | `GetByIdAsync` / `GetByCodeAsync` / `CodeExistsAsync` | Lookup / unique |
| `+` | `AddAsync` / `UpdateAsync` / `UpdateRangeAsync` / `DeleteAsync` | CUD |
| `+` | `MarkExpiredAsync(today)` | Bulk Active → Expired khi EndDate &lt; today |
| `-` static | `ApplyFilters` | status, typeItemId, userId, unassignedOnly, expiringDays |
| `-` static | `ApplySearch` | Approximate Code + Notes |

---

### 5. `ContractsDbContext` / `DatabaseBootstrap`

| Class | Members | Quan hệ |
|-------|---------|---------|
| `ContractsDbContext` | `+ Contracts`; `# OnModelCreating` (unique Code; index Type/User/Status/EndDate) | Manages `Contract` |
| `DatabaseBootstrap` «static» | `+ Database`; `+ AddContractsDatabase`; `+ Initialize…` (+ SQL patch cột `UserId` legacy) | → `ContractsDb` |

---

### 6. Messaging — Types + Users

| Class | Visibility members | HTTP |
|-------|--------------------|------|
| `TypesApiClient` | `- _http`; `+ GetById/Name/All/NameMap` | TypesService `:5011` |
| `TypeItemDto` «record» | Id, Name, Description | Mirror loại HĐ |
| `UsersApiClient` | `- _http`; `+ GetById/Username/All/NameMap` | UsersService `:5005` |
| `ExternalUserDto` «record» | Id, Username, FullName, Email? | Mirror user |

Lỗi HTTP → `null` / `[]`.

---

### 7. DTO layer (`ContractDtos.cs`)

| Class Name | Stereotype | Attributes chính | Quan hệ |
|------------|------------|------------------|---------|
| `ContractDto` | «record» | Entity fields + UserFullName, TypeItemName, StatusLabel, DaysUntilEnd, IsExpiringSoon | Output |
| `CreateContractDto` / `UpdateContractDto` | «record» | Code, UserId?, TypeItemId, dates, money, Status, Notes | Input |
| `AssignContractDto` | «record» | `UserId?` (null = gỡ về pool) | Input Assign |
| `ContractStatusLabels` | «static» | — | `+ Of`, `+ IsValid` |

Toàn bộ `+` public.

---

### Ma trận phụ thuộc (tóm tắt)

```
┌─────────────────────┐
│ ContractsController │
└──────────┬──────────┘
           │ «dependency»
           ▼
┌─────────────────────┐
│ IContractAppService │◁···· ContractAppService
└─────────────────────┘              │
              ┌──────────────────────┼──────────────────────┐
              ▼                      ▼                      ▼
     IContractRepository      ITypesApiClient        IUsersApiClient
              │                      │                      │
              ▼                      ▼                      ▼
     ContractRepository       TypesApiClient          UsersApiClient
              │               → Types :5011           → Users :5005
              ▼
     ContractsDbContext ──▶ Contract : ContractStatus
              ▲
      DatabaseBootstrap (+ patch UserId)
```

---

## Các sơ đồ phân tích (UML & User Story)

### 1. Sơ đồ Trình tự — Sequence Diagram

#### 1.1 Tạo hợp đồng (`POST /api/contracts`)

```mermaid
sequenceDiagram
    autonumber
    actor User as Nhân viên / Admin
    participant GW as Gateway :5000
    participant C as ContractsController
    participant S as ContractAppService
    participant T as TypesApiClient
    participant U as UsersApiClient
    participant R as ContractRepository
    participant DB as ContractsDb

    User->>GW: POST /api/contracts + JWT + CreateContractDto
    GW->>C: forward
    alt Non-Admin + UserId null
        C->>C: dto = dto with { UserId = me }
    else UserId có giá trị
        C->>C: CanManageStaff(UserId)?
    end
    alt Forbid
        C-->>User: 403
    else OK
        C->>S: CreateAsync(dto)
        S->>T: GetByIdAsync(TypeItemId)
        T-->>S: TypeItemDto | null
        opt UserId có
            S->>U: GetByIdAsync(UserId)
        end
        S->>R: CodeExistsAsync(code)
        alt Validate fail
            S-->>C: (null, error) → 400
        else OK
            S->>S: ApplyExpiry(status, EndDate)
            S->>R: AddAsync(Contract)
            R->>DB: INSERT
            S-->>C: ContractDto (enrich tên)
            C-->>User: 201 Created
        end
    end
```

#### 1.2 Gán / gỡ hồ sơ — Admin (`PUT /api/contracts/{id}/assign`)

```mermaid
sequenceDiagram
    autonumber
    actor Admin
    participant C as ContractsController
    participant S as ContractAppService
    participant U as UsersApiClient
    participant R as ContractRepository

    Admin->>C: PUT assign { userId: Guid? }
    Note over C: [Authorize Roles=Admin]
    C->>S: AssignAsync(id, dto)
    S->>R: GetByIdAsync(id)
    alt Không tìm thấy
        S-->>Admin: 400 / không tìm thấy
    else Gắn userId
        S->>U: GetByIdAsync(userId)
        alt User không tồn tại
            S-->>Admin: 400
        else OK
            S->>R: UpdateAsync (UserId = uid)
            S-->>Admin: 200 ContractDto
        end
    else userId null
        S->>R: UpdateAsync (UserId = null → pool)
        S-->>Admin: 200 ContractDto
    end
```

#### 1.3 Đọc list + tự hết hạn

```mermaid
sequenceDiagram
    autonumber
    actor Client
    participant C as ContractsController
    participant S as ContractAppService
    participant R as ContractRepository
    participant T as TypesApiClient
    participant U as UsersApiClient

    Client->>C: GET /api/contracts?filters
    alt Non-Admin
        C->>C: userId := me; unassignedOnly := null
    end
    C->>S: GetAllAsync(...)
    S->>R: MarkExpiredAsync(today)
    Note over R: Active + EndDate < today → Expired
    S->>R: GetAllAsync(filters)
    S->>T: GetNameMapAsync()
    S->>U: GetNameMapAsync()
    S->>S: ToDto (+ DaysUntilEnd, IsExpiringSoon)
    S-->>Client: 200 List ContractDto
```

---

### 2. Sơ đồ Hoạt động — Activity Diagram

#### 2.1 Tạo / cập nhật hợp đồng

```mermaid
flowchart TD
    A([Create/Update]) --> B{JWT hợp lệ?}
    B -->|Không| Z0([401])
    B -->|Có| C{Phân quyền UserId / pool?}
    C -->|Fail| Z1([403])
    C -->|OK| D[ValidateAsync]
    D --> E{Code unique Upper<br/>Type tồn tại<br/>User tồn tại nếu có<br/>End≥Start<br/>Status 0–3<br/>Salary/Allowance≥0<br/>Hours 0–168<br/>Notes≤255?}
    E -->|Fail| Z2([400])
    E -->|OK| F[ApplyExpiry: Active quá hạn → Expired]
    F --> G{Create hay Update?}
    G -->|Create| H[AddAsync]
    G -->|Update| I[Gán field + UpdatedAt]
    H --> J[MapOneAsync]
    I --> J
    J --> K([201 / 200])
```

#### 2.2 Phân quyền đọc / pool

```mermaid
flowchart TD
    A([GET list / paged / by id]) --> B{Is Admin?}
    B -->|Có| C[Giữ filter userId / unassignedOnly]
    B -->|Không| D[userId := me<br/>bỏ unassignedOnly]
    C --> E{GetById + UserId null?}
    D --> F[Chỉ HĐ của mình]
    E -->|Pool| G{Caller Admin?}
    G -->|Không| Z([403])
    G -->|Có| H([200])
    E -->|Có UserId| I{CanManageStaff?}
    I -->|Không| Z
    I -->|Có| H
    F --> H
```

---

### 3. Sơ đồ Trạng thái — State Machine Diagram (`ContractStatus`)

```mermaid
stateDiagram-v2
    [*] --> Draft: Create (mặc định / Status=0)

    Draft --> Active: Update Status=Active\n(hoặc import)
    Draft --> Terminated: Update Status=Terminated
    Draft --> [*]: DeleteAsync

    Active --> Expired: MarkExpiredAsync\n(EndDate < today)\nhoặc ApplyExpiry lúc Create/Update
    Active --> Terminated: Update Status=Terminated
    Active --> Active: vẫn trong hạn\n(IsExpiringSoon nếu ≤30 ngày)
    Active --> [*]: DeleteAsync

    Expired --> Active: Update gia hạn +\nStatus=Active (EndDate ≥ today)
    Expired --> Terminated: Update
    Expired --> [*]: DeleteAsync

    Terminated --> [*]: DeleteAsync
    Terminated --> Draft: Update (nếu cho phép nghiệp vụ)\nqua UpdateAsync Status

    note right of Active
      UserId null = pool
      UserId set = đã gán NV
      Assign chỉ đổi UserId
    end note
```

| Trạng thái | Điều kiện / hành vi |
|------------|---------------------|
| **Draft** | Nháp, chưa hiệu lực |
| **Active** | Đang hiệu lực; có thể `IsExpiringSoon` |
| **Expired** | Tự đánh dấu khi `EndDate < today` hoặc ApplyExpiry |
| **Terminated** | Chấm dứt thủ công |
| **Pool** | Không phải status — `UserId == null` (orthogonal với Status) |

---

### 4. Sơ đồ Triển khai — Deployment Diagram

```mermaid
flowchart TB
    subgraph ClientNode["Nút Client"]
        Browser["Web / SPA / CV Profile"]
    end

    subgraph EdgeNode["Nút Edge"]
        GW["Gateway YARP :5000<br/>/api/contracts/**"]
    end

    subgraph AppNodes["Nút Application"]
        Cont["«artifact» ContractsService.dll<br/>Kestrel :5012"]
        Types["«artifact» TypesService.dll<br/>:5011"]
        Users["«artifact» UsersService.dll<br/>:5005"]
    end

    subgraph DataNodes["Nút Data"]
        ContDb[("SQL Server<br/>ContractsDb<br/>Table: Contracts")]
        TypesDb[("TypesDb")]
        UsersDb[("UsersDb")]
    end

    Browser -->|"JWT Bearer"| GW
    GW -->|"contracts-cluster"| Cont
    Cont -->|"HTTP + Internal Key"| Types
    Cont -->|"HTTP + Internal Key"| Users
    Cont -->|"EF Core"| ContDb
    Types --> TypesDb
    Users --> UsersDb
```

| Node | Cổng / tài nguyên |
|------|-------------------|
| Gateway | `:5000` |
| ContractsService | `:5012` |
| TypesService | `:5011` (`TYPES_SERVICE_URL`) |
| UsersService | `:5005` |
| ContractsDb | SQL — unique `ContractCode`, index UserId/Status/EndDate |

**Không** Redis / MassTransit.

---

### 5. Sơ đồ Thành phần — Component Diagram

```mermaid
flowchart TB
    subgraph Ext["External"]
        FE[Frontend]
        GW[Gateway]
        TS[TypesService]
        US[UsersService]
        SQL[(ContractsDb)]
    end

    subgraph ContractsService["«component» ContractsService"]
        API["«component» API<br/>ContractsController"]
        App["«component» Application<br/>ContractAppService"]
        Msg["«component» Messaging<br/>TypesApiClient<br/>UsersApiClient"]
        Dal["«component» Persistence<br/>ContractRepository<br/>ContractsDbContext"]
        Dto["«component» Contracts<br/>ContractDtos + StatusLabels"]
        Ent["«component» Domain<br/>Contract + ContractStatus"]
    end

    subgraph SharedComp["«component» Shared"]
        Jwt[JWT / AppRoles / CanManageStaff]
        Tab[TabularIO / Pagination / Search]
    end

    FE --> GW --> API
    API --> App
    API -.-> Jwt
    API -.-> Dto
    App --> Dal
    App --> Msg
    App -.-> Tab
    App -.-> Ent
    Dal --> Ent
    Dal --> SQL
    Msg --> TS
    Msg --> US
```

| Thành phần | Trách nhiệm |
|------------|-------------|
| **API** | HTTP, ownership, pool, Assign Admin |
| **Application** | Validate, ApplyExpiry, RefreshExpired, import/export, map |
| **Messaging** | Resolve TypeItem + User |
| **Persistence** | Filter/search, unique code, MarkExpired, CUD |
| **Domain / Contracts** | Entity, enum, DTO |

---

### 6. Sơ đồ Đối tượng — Object Diagram (snapshot)

Hợp đồng `HD-2024-001` Active, gắn NV `nguyenvana`, còn 20 ngày hết hạn; một HĐ khác trong pool.

```mermaid
classDiagram
    direction LR

    class c1 {
        <<object : Contract>>
        Id = a1...
        ContractCode = "HD-2024-001"
        UserId = b2...
        TypeItemId = t3...
        Status = Active
        EndDate = today+20d
    }
    class c2 {
        <<object : Contract>>
        ContractCode = "HD-POOL-009"
        UserId = null
        Status = Draft
    }
    class type1 {
        <<object : TypeItemDto>>
        Id = t3...
        Name = "HĐ xác định thời hạn"
    }
    class user1 {
        <<object : ExternalUserDto>>
        Id = b2...
        Username = "nguyenvana"
        FullName = "Nguyễn Văn A"
    }
    class dto1 {
        <<object : ContractDto>>
        ContractCode = "HD-2024-001"
        UserFullName = "Nguyễn Văn A"
        TypeItemName = "HĐ xác định thời hạn"
        DaysUntilEnd = 20
        IsExpiringSoon = true
        StatusLabel = "Đang hiệu lực"
    }
    class assignDto {
        <<object : AssignContractDto>>
        UserId = b2...
    }

    assignDto ..> c1 : đã gắn trước đó
    c1 ..> type1 : TypeItemId
    c1 ..> user1 : UserId
    c1 ..> dto1 : maps
    c2 ..> type1 : TypeItemId (pool)
```

| Object | Điểm nổi bật |
|--------|----------------|
| `c1` | Assigned + Active + sắp hết hạn |
| `c2` | Pool (`UserId=null`) — chỉ Admin list/xem |
| `dto1` | Enrich tên; `IsExpiringSoon=true` (≤30 ngày) |

---

### 7. Sơ đồ Use Case — Use Case Diagram

**Hệ thống:** ContractsService (hợp đồng lao động, pool chưa gán, hết hạn tự động)  
**Actors chính:** Nhân viên (self / chủ HĐ), Admin HR.  
**Actors phụ (supporting):** TypesService, UsersService.

### 7.1 Sơ đồ tổng quan

```mermaid
flowchart TB
    subgraph Actors["Actors"]
        Staff(["«actor»<br/>Nhân viên"])
        Admin(["«actor»<br/>Admin HR"])
        Types(["«actor»<br/>TypesService"])
        Users(["«actor»<br/>UsersService"])
    end

    subgraph System["«system» ContractsService"]
        UC01(["UC-01 Xem danh sách hợp đồng"])
        UC02(["UC-02 Xem phân trang / lọc / tìm kiếm"])
        UC03(["UC-03 Xem hợp đồng sắp hết hạn"])
        UC04(["UC-04 Xem chi tiết theo Id"])
        UC05(["UC-05 Tạo hợp đồng"])
        UC06(["UC-06 Cập nhật hợp đồng"])
        UC07(["UC-07 Gán / gỡ hợp đồng khỏi nhân sự"])
        UC08(["UC-08 Xóa hợp đồng"])
        UC09(["UC-09 Export CSV/XLSX"])
        UC10(["UC-10 Tải template import"])
        UC11(["UC-11 Import upsert hợp đồng"])
        UC12(["UC-12 Kiểm tra sức khỏe dịch vụ"])
    end

    Staff --> UC01
    Staff --> UC02
    Staff --> UC03
    Staff --> UC04
    Staff --> UC05
    Staff --> UC06
    Staff --> UC08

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
    Admin --> UC11

    UC01 -.->|«include» RefreshExpired| UC01
    UC02 -.->|«include» RefreshExpired| UC02
    UC03 -.->|«include» RefreshExpired| UC03
    UC04 -.->|«include» RefreshExpired| UC04
    UC05 -.->|«include» validate TypeItemId| Types
    UC05 -.->|«include» validate UserId| Users
    UC06 -.->|«include» validate TypeItemId| Types
    UC06 -.->|«include» validate UserId| Users
    UC07 -.->|«include» validate UserId khi gán| Users
    UC01 -.->|«include» enrich TypeName / UserFullName| Types
    UC01 -.->|«include» enrich| Users
    UC11 -.->|«include» resolve TypeName| Types
    UC11 -.->|«include» resolve StaffUsername| Users
    UC11 -.->|«include»| UC05
    UC11 -.->|«include»| UC06
```

> Mermaid không có kiểu `usecaseDiagram` chuẩn UML; sơ đồ trên dùng flowchart với stereotype «actor» / «system» / quan hệ `include` / `extend`.

### 7.2 Sơ đồ theo gói chức năng

```mermaid
flowchart LR
    Staff(["Nhân viên"])
    Admin(["Admin"])

    subgraph SelfPkg["Gói: Self / chủ HĐ"]
        S1([List / paged của tôi])
        S2([Chi tiết HĐ của tôi])
        S3([Tạo HĐ gắn me])
        S4([Sửa / xóa HĐ của tôi])
        S5([Cảnh báo sắp hết hạn])
    end

    subgraph AdminPkg["Gói: Quản trị & pool"]
        A1([Xem mọi HĐ + pool unassigned])
        A2([Tạo HĐ pool UserId null])
        A3([Assign / unassign CV])
        A4([Import / Export])
        A5([Đổi UserId / gỡ HĐ])
    end

    subgraph Lifecycle["Gói: Vòng đời trạng thái"]
        L1([Draft / Active / Expired / Terminated])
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
| **Nhân viên** | Primary | JWT đã login; chỉ thao tác HĐ `UserId == sub` (`CanManageStaff`); không xem pool chưa gán |
| **Admin HR** | Primary | Role `Admin`; xem mọi HĐ + pool; assign; import/export; tạo HĐ chưa gán |
| **TypesService** | Supporting | Validate `TypeItemId`; enrich `TypeName`; resolve TypeName khi import |
| **UsersService** | Supporting | Validate / enrich nhân viên; resolve `StaffUsername` khi import |
| **Gateway / Auth** *(ngầm)* | Supporting | JWT edge; tiền điều kiện mọi UC API (trừ `/health`) |

### 7.4 Danh sách Use Case

| ID | Use Case | Actor chính | Include / Extend | API |
|----|----------|-------------|------------------|-----|
| UC-01 | Xem danh sách hợp đồng | Nhân viên, Admin | Non-Admin ép `userId=me`; include RefreshExpired + enrich | `GET /api/contracts` |
| UC-02 | Xem phân trang / lọc / tìm | Nhân viên, Admin | filter status, typeItemId, expiringDays; Non-Admin bỏ `unassignedOnly` | `GET /api/contracts/paged` |
| UC-03 | Xem HĐ sắp hết hạn | Nhân viên, Admin | Active + EndDate trong N ngày; Non-Admin lọc `UserId==me` | `GET /api/contracts/expiring` |
| UC-04 | Xem chi tiết theo Id | Chủ HĐ / Admin | Pool (`UserId=null`) chỉ Admin; `CanManageStaff` | `GET /api/contracts/{id}` |
| UC-05 | Tạo hợp đồng | Nhân viên, Admin | validate Types/Users; Non-Admin không gửi UserId → auto `me`; Admin có thể pool | `POST /api/contracts` |
| UC-06 | Cập nhật hợp đồng | Chủ HĐ / Admin | Non-Admin không đổi UserId; include ApplyExpiry | `PUT /api/contracts/{id}` |
| UC-07 | Gán / gỡ khỏi nhân sự | Admin | `userId` null → pool; có giá trị → Users tồn tại | `PUT /api/contracts/{id}/assign` |
| UC-08 | Xóa hợp đồng | Chủ HĐ / Admin | Pool chỉ Admin | `DELETE /api/contracts/{id}` |
| UC-09 | Export CSV/XLSX | Admin | enrich username + TypeName | `GET /api/contracts/export` |
| UC-10 | Tải template import | Admin | headers `ImportHeaders` | `GET /api/contracts/import-template` |
| UC-11 | Import upsert | Admin | upsert theo ContractCode; resolve TypeName / StaffUsername | `POST /api/contracts/import` |
| UC-12 | Health check | Hệ thống / Ops | kiểm tra `ContractsDb` | `GET /health` |

### 7.5 Quan hệ Include / Extend

| Quan hệ | Từ → Đến | Ý nghĩa |
|---------|----------|---------|
| «include» | UC-01…UC-04 → RefreshExpired | Active + `EndDate < today` → `Expired` trước khi trả dữ liệu |
| «include» | UC-05, UC-06 → Validate Types/Users | TypeItemId / UserId (nếu có) phải tồn tại |
| «include» | UC-05, UC-06 → ApplyExpiry | Lưu Active nhưng đã quá EndDate → lưu luôn Expired |
| «include» | UC-01…UC-04 → Enrich DTO | TypeName + UserFullName từ Types/Users |
| «include» | UC-11 → UC-05 hoặc UC-06 | Upsert theo `ContractCode` uppercase |
| «include» | UC-11 → Resolve TypeName / Username | Types GetByName; Users GetByUsername |
| «extend» | UC-05 ← tạo pool | Admin + `UserId=null` → HĐ chưa gán |
| «extend» | UC-07 ← unassign | `AssignContractDto.UserId=null` trả HĐ về pool |

### 7.6 Ràng buộc nghiệp vụ gắn Use Case

```text
«precondition» mọi UC API (trừ /health)
  └─ JWT hợp lệ HOẶC X-Internal-Service-Key (→ role Admin)

UC-01 / UC-02 Non-Admin
  ├─ ép userId = claim sub
  └─ unassignedOnly = null (không xem pool)

UC-04 / UC-06 / UC-08 Ownership
  ├─ UserId có giá trị → CanManageStaff(UserId)  (Admin hoặc self)
  └─ UserId null (pool) → chỉ Admin

UC-05 Create
  ├─ ContractCode trim + Upper, ≤ 50, unique
  ├─ TypeItemId hợp lệ; UserId (nếu có) hợp lệ
  ├─ EndDate ≥ StartDate; Status ∈ 0..3
  ├─ Salary / Allowance ≥ 0; WorkingHours ∈ [0, 168]
  └─ Notes ≤ 255

UC-06 Update Non-Admin
  └─ Không được đổi UserId (gỡ / chuyển người) → 403

UC-07 Assign
  └─ Chỉ Admin; validate Users khi gán

UC-09 / UC-10 / UC-11
  └─ Role Admin; import max 10 MB; .csv / .xlsx

ContractStatus
  └─ Draft=0, Active=1, Expired=2, Terminated=3
```

---

### 8. User Story Mapping

**Persona:** Nhân viên, Admin, Frontend CV.

```
EPIC: Quản lý hợp đồng lao động (ContractsService)
│
├─ ACTIVITY: Xem hợp đồng của tôi
│   ├─ US-01  Xem list/paged HĐ gắn UserId = tôi.
│   ├─ US-02  Xem chi tiết HĐ của tôi.
│   └─ US-03  Nhận cảnh báo HĐ Active sắp hết hạn (≤ N ngày).
│
├─ ACTIVITY: Tự phục vụ hồ sơ
│   ├─ US-04  Tạo HĐ gắn vào chính tôi (không gửi UserId → auto me).
│   ├─ US-05  Sửa / xóa HĐ của tôi (không đổi UserId sang người khác).
│   └─ US-06  Không được xem / sửa pool HĐ chưa gán.
│
├─ ACTIVITY: Quản trị & pool (Admin)
│   ├─ US-07  Xem mọi HĐ + filter unassignedOnly / status / type.
│   ├─ US-08  Tạo HĐ pool hoặc gán sẵn UserId.
│   ├─ US-09  Assign / unassign kéo-thả trên CV.
│   ├─ US-10  Export / Import (TypeName + optional StaffUsername).
│   └─ US-11  Hệ thống tự Active→Expired khi quá EndDate.
│
└─ ACTIVITY: Toàn vẹn dữ liệu
    ├─ US-12  Mã HĐ unique; TypeItem/User phải tồn tại.
    └─ US-13  Non-owner / non-Admin bị 403.
```

#### MoSCoW

| ID | Story | Priority | Endpoint / cơ chế |
|----|-------|----------|-------------------|
| US-01 | List của tôi | Must | `GET /`, `GET /paged` |
| US-02 | Chi tiết | Must | `GET /{id}` |
| US-03 | Expiring | Should | `GET /expiring` |
| US-04 | Tạo gắn me | Must | `POST /` |
| US-05 | Sửa/xóa của tôi | Must | `PUT/DELETE /{id}` |
| US-06 | Chặn pool non-Admin | Must | Controller |
| US-07 | Admin filter + pool | Must | query `unassignedOnly` |
| US-08 | Tạo pool | Must | `POST` UserId null |
| US-09 | Assign | Must | `PUT /{id}/assign` |
| US-10 | Import/Export | Should | Admin tabular |
| US-11 | Auto Expired | Must | `MarkExpired` / `ApplyExpiry` |
| US-12 | Validate | Must | AppService |
| US-13 | Ownership 403 | Must | `CanManageStaff` |

#### Story → Component

```mermaid
flowchart LR
    subgraph Stories
        US04[US-04 Create]
        US09[US-09 Assign]
        US11[US-11 Auto expire]
        US06[US-06 Pool ACL]
    end
    subgraph Components
        C[ContractsController]
        S[ContractAppService]
        R[ContractRepository]
        T[TypesApiClient]
        U[UsersApiClient]
    end
    US04 --> C --> S
    US04 --> T
    US04 --> U
    US04 --> R
    US09 --> C --> S --> U
    US09 --> R
    US11 --> S --> R
    US06 --> C
```

---

## Nguyên lý hoạt động

### 1. Khởi động service

```
EnvLoader.Load()
      │
      ├─ SQL_*, JWT_*, TYPES_SERVICE_URL, USERS_SERVICE_URL,
      │  INTERNAL_SERVICE_KEY
      ▼
WebApplicationBuilder
      ├─ AddControllers + JSON camelCase
      ├─ AddSharedJwtAuthentication (JWT / Internal Key)
      ├─ AddFrontendCors
      ├─ AddContractsDatabase → ContractsDbContext → ContractsDb
      ├─ AddHttpClient<ITypesApiClient> → TypesService :5011
      │     + InternalServiceKeyHandler
      ├─ AddHttpClient<IUsersApiClient> → UsersService :5005
      │     + InternalServiceKeyHandler
      ├─ AddScoped<IContractRepository, ContractRepository>
      └─ AddScoped<IContractAppService, ContractAppService>
      ▼
InitializeContractsDatabaseAsync()
      ├─ EnsureCreated (retry)
      └─ SQL patch: thêm cột UserId + index nếu DB cũ thiếu
      ▼
CORS → Authentication → Authorization → Controllers
GET /health  → CanConnectAsync(ContractsDb)
```

Không Redis / MassTransit — mỗi lần đọc list/paged/expiring gọi `RefreshExpiredAsync` (đánh dấu HĐ Active quá `EndDate` → Expired).

### 2. Phân quyền

| Hành động | Ai được | Cơ chế |
|-----------|---------|--------|
| List / paged | Đã login | Non-Admin: ép `userId = me`, bỏ `unassignedOnly` (không xem pool) |
| Get by id | Chủ HĐ hoặc Admin | `UserId` có giá trị → `CanManageStaff`; `UserId = null` → chỉ Admin |
| Create | Đã login | Gán `UserId` → `CanManageStaff`; không gửi `UserId` → Admin tạo pool, user thường tự gán `me` |
| Update | Chủ / Admin | Không cho non-Admin đổi `UserId` (gỡ / chuyển người) |
| Assign | Admin | `PUT …/assign` gắn / gỡ hồ sơ (kéo-thả CV) |
| Delete | Chủ / Admin | Pool chỉ Admin xóa |
| Export / Import / Template | Admin | `[Authorize(Roles = Admin)]` |
| Expiring | Đã login | Admin xem tất cả; user lọc `UserId == me` |

`CanManageStaff(userId)` = Admin **hoặc** `GetUserId() == userId`.

### 3. Mô hình & trạng thái

```
ContractsDb.Contracts
      ├─ ContractCode (unique, uppercase)
      ├─ UserId?          → Users / UserProfiles (null = pool chưa gán)
      ├─ TypeItemId       → TypesService (loại HĐ)
      ├─ StartDate / EndDate? / SignedDate?
      ├─ Salary / Allowance / WorkingHours
      └─ Status (byte)
```

| `ContractStatus` | Giá trị | Nhãn |
|------------------|---------|------|
| Draft | 0 | Nháp |
| Active | 1 | Đang hiệu lực |
| Expired | 2 | Hết hạn |
| Terminated | 3 | Chấm dứt |

Tự hết hạn:

```
RefreshExpiredAsync (mỗi GetAll / Paged / Expiring / GetById)
      └─ Active + EndDate < today  →  Status = Expired

Create / Update
      └─ ApplyExpiry: nếu Status=Active và EndDate < today → lưu luôn Expired
```

### 4. Tạo / cập nhật hợp đồng

```
POST /api/contracts
        │  phân quyền UserId (xem mục 2)
        ▼
ValidateAsync
      ├─ ContractCode trim + Upper, ≤ 50, unique
      ├─ TypesApiClient.GetByIdAsync(TypeItemId)
      ├─ UsersApiClient.GetByIdAsync(UserId) nếu có
      ├─ EndDate ≥ StartDate (nếu có)
      ├─ Status ∈ 0..3
      ├─ Salary / Allowance ≥ 0
      ├─ WorkingHours ∈ [0, 168]
      └─ Notes ≤ 255
        ▼
ApplyExpiry → AddAsync → MapOneAsync (TypeName + UserFullName)
```

Update tương tự; set `UpdatedAt = UtcNow`.

### 5. Gán / gỡ (Assign)

```
PUT /api/contracts/{id}/assign   (Admin)
Body: { userId: Guid? }
      ├─ userId có giá trị → Users phải tồn tại → gắn
      └─ userId null        → UserId = null (trả về pool)
```

Dùng cho UI CV kéo-thả hợp đồng vào / ra hồ sơ nhân sự — không đổi các field khác.

### 6. Đọc danh sách & sắp hết hạn

**Filters (Admin):** `status`, `typeItemId`, `userId`, `unassignedOnly`, `expiringDays`, `q`  
**Search:** `WhereApproximate` trên `ContractCode`, `Notes`.

```
GET /api/contracts/expiring?days=30
      ├─ days clamp 1..365
      ├─ Status = Active, EndDate ∈ [today, today+days]
      └─ Non-Admin: chỉ HĐ của mình
```

DTO computed:

| Field | Công thức |
|-------|-----------|
| `DaysUntilEnd` | `EndDate - today` (null nếu không có EndDate) |
| `IsExpiringSoon` | Active và `DaysUntilEnd ∈ [0, 30]` |
| `StatusLabel` | map enum → tiếng Việt |
| `TypeItemName` / `UserFullName` | enrich HTTP |

### 7. Import / Export

**Headers:**  
`ContractCode`, `StaffUsername`, `TypeName`, `StartDate`, `EndDate`, `Salary`, `Allowance`, `WorkingHours`, `Status`, `SignedDate`, `Notes`

```
Import (Admin, ≤ 10 MB)
      ├─ bắt buộc: ContractCode, TypeName, StartDate
      ├─ TypesApiClient.GetByNameAsync(TypeName) → TypeItemId
      ├─ StaffUsername (optional) → Users.GetByUsernameAsync → UserId
      │     (trống = HĐ pool)
      ├─ ContractCode normalize Upper
      ├─ đã có mã → UpdateAsync
      └─ chưa có  → CreateAsync

Export: map UserId→Username, TypeItemId→TypeName
```

### 8. Gọi chéo Types + Users

```
ContractsService
      ├─ TypesService :5011
      │     GET api/types/{id}
      │     GET api/types          → name map / GetByName
      └─ UsersService :5005
            GET api/users/{id}
            GET api/users          → name map / GetByUsername / export
```

Không đi Gateway. Không lưu tên loại / tên NV trong ContractsDb.

### 9. Liên kết hồ sơ CV

```
Admin kéo-thả HĐ trên ProfileCvView
      │
      ├─ pool: GET /api/contracts?unassignedOnly=true
      └─ gán / gỡ: PUT /api/contracts/{id}/assign { userId }
```

Không có RabbitMQ sync với UserProfilesService.

### 10. Phân loại lỗi

| Trường hợp | HTTP |
|------------|------|
| Chưa login / JWT invalid / không lấy được `me` | `401` |
| Không đủ quyền (pool / đổi UserId / CanManageStaff) | `403 Forbid` |
| Không tìm thấy hợp đồng | `404` |
| Validate fail (mã trùng, type/user sai, ngày…) | `400` |
| File import sai / trống | `400` |
| Health không kết nối DB | `503` |

---

## Chi tiết từng file & biến / trường

### `Program.cs`
| Bước | Việc |
|------|------|
| `EnvLoader.Load()` | Đọc `.env` |
| `AddContractsDatabase` | `ContractsDb` |
| `AddHttpClient<ITypesApiClient>` | `TYPES_SERVICE_URL` / `:5011` + Internal Key |
| `AddHttpClient<IUsersApiClient>` | `USERS_SERVICE_URL` / `:5005` + Internal Key |
| `/health` | `{ status, service, database }` |

### `Controllers/ContractsController.cs`
| Action | Tham số chính | Việc |
|--------|---------------|------|
| `GetAll` | `status`, `typeItemId`, `userId`, `unassignedOnly` | Non-Admin ép ownership |
| `GetPaged` | + `q`, `expiringDays` | Phân trang |
| `GetExpiring` | `days=30` | Filter hạn + ownership |
| `GetById` | `id` | Pool chỉ Admin; có UserId → CanManageStaff |
| `Create` | `CreateContractDto` | User thường không gửi UserId → gán `me` |
| `Update` | `id`, `UpdateContractDto` | Non-Admin không đổi UserId |
| `Assign` | `AssignContractDto.UserId` | Admin gắn/gỡ |
| `Delete` | `id` | Hard delete |
| `Export` / `Import` / `ImportTemplate` | Admin | Tabular |

### `Entities/Contract.cs`
| Thành viên | Ý nghĩa |
|------------|---------|
| `ContractStatus` | Draft=0, Active=1, Expired=2, Terminated=3 |
| `Id` | Guid PK |
| `ContractCode` | Mã HĐ (unique, stored uppercase) |
| `UserId` | Guid? — null = pool |
| `TypeItemId` | Guid loại HĐ (Types) |
| `StartDate` / `EndDate` / `SignedDate` | DateOnly |
| `Salary` / `Allowance` | decimal(18,2) |
| `WorkingHours` | int (giờ/tuần thường) |
| `Status` | enum byte |
| `Notes` | max 255 |
| `CreatedAt` / `UpdatedAt` | UTC |

### `Dto/ContractDtos.cs`
| Record / class | Trường chính |
|----------------|--------------|
| `ContractDto` | Entity + `UserFullName`, `TypeItemName`, `StatusLabel`, `DaysUntilEnd`, `IsExpiringSoon` |
| `CreateContractDto` / `UpdateContractDto` | Code, UserId?, TypeItemId, dates, lương, Status, Notes |
| `AssignContractDto` | `UserId?` (null = gỡ) |
| `ContractStatusLabels` | `Of` / `IsValid` |

### `Data/ContractsDbContext.cs`
| Cấu hình | Việc |
|----------|------|
| Table `Contracts` | Unique `ContractCode` |
| Index | `TypeItemId`, `UserId`, `Status`, `EndDate` |
| `Status` | Conversion `byte` |
| Money | `decimal(18,2)` |

### `Data/DatabaseBootstrap.cs`
`ServiceDatabase.Contracts` → `ContractsDb`; sau EnsureCreated chạy SQL thêm `UserId` + `IX_Contracts_UserId` nếu thiếu (DB legacy).

### `Repositories/ContractRepository.cs`
| Method | Cơ chế |
|--------|--------|
| `ApplyFilters` | status, typeItemId, userId, unassignedOnly (`UserId==null`), expiringDays (Active + EndDate window) |
| `ApplySearch` | Approximate trên Code, Notes |
| `GetByCodeAsync` / `CodeExistsAsync` | Unique mã |
| `GetExpiringAsync` | Active sắp hết hạn, OrderBy EndDate |
| `MarkExpiredAsync` | Bulk Active → Expired khi EndDate &lt; today |
| `Add` / `Update` / `Delete` | EF SaveChanges |

### `Services/ContractAppService.cs`
| Thành viên | Việc |
|------------|------|
| `ImportHeaders` | Cột CSV/XLSX cố định |
| `ExpiringSoonDays = 30` | Ngưỡng `IsExpiringSoon` |
| `RefreshExpiredAsync` | Gọi trước hầu hết read |
| `ValidateAsync` | Code, Type, User, dates, money, hours, notes |
| `ApplyExpiry` | Active quá hạn → Expired lúc create/update |
| `Create` / `Update` / `Assign` / `Delete` | Persist + map |
| `ImportAsync` | TypeName + optional StaffUsername; upsert theo mã |
| `MapListAsync` / `MapOneAsync` / `ToDto` | Enrich tên + computed flags |

Deps: `IContractRepository`, `ITypesApiClient`, `IUsersApiClient`.

### `Messaging/TypesApiClient.cs`
| Method | Việc |
|--------|------|
| `GetByIdAsync` | `GET api/types/{id}` |
| `GetAllAsync` / `GetByNameAsync` | List + filter Name ignore-case |
| `GetNameMapAsync` | `Id → Name` |
| `TypeItemDto` | Id, Name, Description |

### `Messaging/UsersApiClient.cs`
| Method | Việc |
|--------|------|
| `GetByIdAsync` | `GET api/users/{id}` |
| `GetAllAsync` / `GetByUsernameAsync` | List + filter Username |
| `GetNameMapAsync` | `Id → FullName` |
| `ExternalUserDto` | Id, Username, FullName, Email? |

Lỗi HTTP → `null` / `[]` (không ném).

### `Properties/launchSettings.json`
`applicationUrl`: `http://localhost:5012`.

Chi tiết kiến trúc chung: [`../README.md`](../README.md).
