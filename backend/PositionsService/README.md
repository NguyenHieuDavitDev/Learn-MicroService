# PositionsService

Chức vụ nghiệp vụ + gán permission catalog. Port **5009** → **PositionsDb**. Gateway: `/api/positions`.

## Cấu trúc thư mục

```
PositionsService/
├── PositionsService.csproj
├── Program.cs
├── appsettings.json
├── README.md
├── Controllers/
│   └── PositionsController.cs      ← api/positions (+ resolve, by-code, import/export)
├── Dto/
│   └── PositionDtos.cs             ← PositionDto, Create/Update, Resolve
├── Entities/
│   ├── Position.cs                 ← chức vụ (+ IsManagement, DefaultRoleName)
│   └── PositionPermission.cs       ← gán PermissionId (logic UUID)
├── Data/
│   ├── PositionsDbContext.cs
│   └── DatabaseBootstrap.cs        ← PositionsDb + patch schema legacy
├── Repositories/
│   ├── IPositionRepository.cs
│   └── PositionRepository.cs       ← CRUD, resolve, SetPermissions
├── Services/
│   ├── PositionAppService.cs       ← validate quyền qua Permissions HTTP
│   └── PositionSeedService.cs      ← DIRECTOR / LECTURER / LEARNER + quyền mặc định
├── Messaging/
│   └── PermissionsApiClient.cs     ← HTTP → PermissionsService :5008
└── Properties/
    └── launchSettings.json         ← Port 5009
```

## Luồng tổng

`Controller` → `PositionAppService` → `PositionRepository` → `PositionsDb`  
Validate / enrich quyền: `PermissionsApiClient` → PermissionsService (`:5008`).

---

## Phân tích Class Diagram

Ký hiệu visibility: `+` public · `-` private · `#` protected · «interface» / «record» / «static». `$` = static, `*` = extension method.

### Sơ đồ tổng quan

```mermaid
classDiagram
    direction TB

    class PositionsController {
        -IPositionAppService _positions
        +GetAll() IActionResult
        +GetPaged(int, int, string?) ActionResult
        +Export(string, string?) IActionResult
        +ImportTemplate(string) IActionResult
        +Import(IFormFile, string?) ActionResult
        +Resolve(ResolvePositionsRequest) IActionResult
        +GetById(Guid) IActionResult
        +GetByCode(string) IActionResult
        +Create(CreatePositionDto) IActionResult
        +Update(Guid, UpdatePositionDto) IActionResult
        +Delete(Guid) IActionResult
        -ResolveFormat(string, string?) TabularFormat$
    }

    class IPositionAppService {
        <<interface>>
        +GetAllAsync()
        +GetPagedAsync(PagedQuery)
        +GetByIdAsync(Guid)
        +GetByCodeAsync(string)
        +ResolveAsync(IReadOnlyList~Guid~)
        +ResolveByCodesAsync(IReadOnlyList~string~)
        +CreateAsync(CreatePositionDto)
        +UpdateAsync(Guid, UpdatePositionDto)
        +DeleteAsync(Guid)
        +ExportAsync(string?, TabularFormat)
        +GetImportTemplateAsync(TabularFormat)
        +ImportAsync(Stream, TabularFormat)
    }

    class PositionAppService {
        +ImportHeaders string[]$
        -IPositionRepository _positions
        -IPermissionsApiClient _permissions
        -ResolvePermissionIdsFromCodesAsync(...)
        -MapListAsync(List~Position~)
        -MapOneAsync(Position)
        -ToDto(...)$
        -NormalizeCode(string?)$
        -NormalizeRole(string?)$
        -ValidateDefaultRole(string?)$
        -ParseSemicolonList(string?)$
        -ParseBool(string, bool)$
    }

    class PositionSeedService {
        <<static>>
        -Defaults tuple[]$
        +SeedDefaultPositionsAsync(IServiceProvider)$
        -SeedDefaultPositionPermissionsAsync(IServiceProvider)$
    }

    class IPositionRepository {
        <<interface>>
        +GetPagedAsync(...)
        +SearchAllAsync(string?)
        +GetAllAsync()
        +GetByIdAsync(Guid)
        +GetByCodeAsync(string)
        +GetByIdsAsync(IEnumerable~Guid~)
        +GetByCodesAsync(IEnumerable~string~)
        +CodeExistsAsync(string, Guid?)
        +AddAsync(Position)
        +UpdateAsync(Position)
        +SetPermissionsAsync(Guid, IReadOnlyList~Guid~)
        +GetPermissionIdsByPositionIdsAsync(IEnumerable~Guid~)
        +DeleteAsync(Guid)
        +CountAsync()
    }

    class PositionRepository {
        -PositionsDbContext _db
        -ApplySearch(IQueryable, string?)$
    }

    class Position {
        +Guid Id
        +string Code
        +string Name
        +string Description
        +int Level
        +bool IsManagement
        +string? DefaultRoleName
        +DateTime CreatedAt
        +DateTime? UpdatedAt
        +ICollection~PositionPermission~ Permissions
    }

    class PositionPermission {
        +Guid PositionId
        +Guid PermissionId
        +DateTime AssignedAt
        +Position? Position
    }

    class PositionsDbContext {
        +DbSet~Position~ Positions
        +DbSet~PositionPermission~ PositionPermissions
        #OnModelCreating(ModelBuilder)
    }

    class DatabaseBootstrap {
        <<static>>
        +ServiceDatabase Database$
        +string DatabaseName$
        +AddPositionsDatabase()*
        +InitializePositionsDatabaseAsync()*
        -ApplySchemaUpdatesAsync(PositionsDbContext)$
    }

    class IPermissionsApiClient {
        <<interface>>
        +GetAllAsync()
        +ValidateIdsAsync(IReadOnlyList~Guid~)
    }

    class PermissionsApiClient {
        -HttpClient _http
    }

    class ExternalPermissionDto {
        <<record>>
        +Guid Id
        +string Code
        +string Description
    }

    class PositionDto {
        <<record>>
        +Guid Id
        +string Code
        +bool IsManagement
        +IReadOnlyList~Guid~ PermissionIds
        +IReadOnlyList~PositionPermissionItemDto~ Permissions
    }

    class CreatePositionDto {
        <<record>>
        +string Code
        +string Name
        +IReadOnlyList~Guid~? PermissionIds
    }

    class UpdatePositionDto {
        <<record>>
        +string? Code
        +IReadOnlyList~Guid~? PermissionIds
    }

    class ResolvePositionsRequest {
        <<record>>
        +IReadOnlyList~Guid~ Ids
    }

    class PositionPermissionItemDto {
        <<record>>
        +Guid Id
        +string Code
        +string Description
    }

    PositionsController --> IPositionAppService : dependency
    IPositionAppService <|.. PositionAppService : realization
    PositionAppService --> IPositionRepository : uses
    PositionAppService --> IPermissionsApiClient : validates / enriches
    PositionAppService ..> Position : creates
    PositionAppService ..> PositionDto : maps
    PositionSeedService ..> IPositionAppService : Create / Update
    PositionSeedService ..> IPositionRepository : CodeExists
    PositionSeedService ..> IPermissionsApiClient : chờ catalog
    IPositionRepository <|.. PositionRepository : realization
    PositionRepository --> PositionsDbContext : uses
    PositionsDbContext "1" --> "*" Position : manages
    Position "1" --> "*" PositionPermission : composition / cascade
    PositionPermission --> Position : FK PositionId
    DatabaseBootstrap ..> PositionsDbContext : configures + patch
    IPermissionsApiClient <|.. PermissionsApiClient : realization
    PermissionsApiClient ..> ExternalPermissionDto : deserializes
    PositionsController ..> CreatePositionDto : receives
    PositionsController ..> ResolvePositionsRequest : receives
    PositionsController ..> PositionDto : returns
```

### Quan hệ tổng hợp

| Quan hệ | Từ → Đến | Ý nghĩa |
|---------|----------|---------|
| **Dependency** | `PositionsController` → `IPositionAppService` | Controller ủy thác CRUD / resolve / import |
| **Realization** | `PositionAppService` → `IPositionAppService` | Application service |
| **Realization** | `PositionRepository` → `IPositionRepository` | Persist + `SetPermissions` replace |
| **Realization** | `PermissionsApiClient` → `IPermissionsApiClient` | HTTP nội bộ tới Permissions |
| **Composition** | `Position` → `PositionPermission` | Cascade delete; composite PK `(PositionId, PermissionId)` |
| **Association (EF)** | `PositionsDbContext` → Position / PositionPermission | Hai bảng |
| **Dependency** | AppService → `IPermissionsApiClient` | `ValidateIdsAsync`, enrich Code/Description |
| **Dependency logic** | `PermissionId` → PermissionsService | Không FK SQL cross-service |
| **Dependency logic** | `Position.Id` → Users `UserPositions` | User kiêm nhiều chức vụ |
| **Uses (Shared)** | Seed → `AppPermissions` / `AppRoles` | Map quyền mặc định DIRECTOR/LECTURER/LEARNER |
| **Uses (Shared)** | Controller → `AppRoles` | Admin ghi; All đọc |
| **Generalization** | Controller → `ControllerBase`; DbContext → `DbContext` | ASP.NET Core / EF Core |

Khác **Role** (RolesService): Role = vai trò JWT hệ thống; Position = chức vụ nghiệp vụ + gán permission catalog.

---

### 1. `PositionsController` — Presentation

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `PositionsController` |
| **Namespace** | `PositionsService.Controllers` |
| **Kế thừa / stereotype** | `ControllerBase`; `[ApiController]`, `[Route("api/[controller]")]`, `[Authorize]` |

**Thuộc tính**

| Visibility | Tên | Kiểu |
|------------|-----|------|
| `-` private readonly | `_positions` | `IPositionAppService` |

**Phương thức**

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `+` | `GetAll` / `GetPaged` | Catalog + Approximate |
| `+` | `Resolve(ResolvePositionsRequest)` | Batch theo Ids (Users/Auth) |
| `+` | `GetById` / `GetByCode` | Chi tiết + permissions enrich |
| `+` | `Create` / `Update` / `Delete` | Chỉ Admin |
| `+` | `Export` / `ImportTemplate` / `Import` | Admin, ≤ 10 MB |
| `-` static | `ResolveFormat(fileName, format?)` | Query format hoặc phần mở rộng |

`ResolveByCodesAsync` có trên AppService nhưng **không** expose qua Controller.

---

### 2. `IPositionAppService` / `PositionAppService` — Application

**Thuộc tính**

| Visibility | Tên | Kiểu | Vai trò |
|------------|-----|------|---------|
| `+` static readonly | `ImportHeaders` | `string[]` | 7 cột CSV/XLSX |
| `-` private readonly | `_positions` | `IPositionRepository` | Persistence |
| `-` private readonly | `_permissions` | `IPermissionsApiClient` | Catalog quyền |

**Phương thức public**

| Visibility | Signature | Kết quả |
|------------|-----------|---------|
| `+` | `GetAllAsync` / `GetPagedAsync` / `GetByIdAsync` / `GetByCodeAsync` | Map + enrich permissions |
| `+` | `ResolveAsync` / `ResolveByCodesAsync` | Batch load cho Users/Auth |
| `+` | `CreateAsync` | Validate Code/Name/role + PermissionIds → Add + SetPermissions |
| `+` | `UpdateAsync` | **Partial**; `PermissionIds != null` = replace set |
| `+` | `DeleteAsync` | Hard delete (cascade PositionPermissions) |
| `+` | `ExportAsync` / `ImportAsync` | Upsert theo Code; PermissionCodes `;` |

**Phương thức private**

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `-` | `ResolvePermissionIdsFromCodesAsync` | Code → Guid qua catalog |
| `-` | `MapListAsync` / `MapOneAsync` | Load PermissionIds + enrich |
| `-` static | `NormalizeCode` | Trim → Upper → space→`_`; ≤ 50 |
| `-` static | `ValidateDefaultRole` | Chỉ Admin / Teacher / Student |
| `-` static | `ToDto` / `ParseSemicolonList` / `ParseBool` | Helpers |

---

### 3. `PositionSeedService` — Bootstrap

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `PositionSeedService` |
| **Stereotype** | «static» |
| **Gọi lúc** | Sau `InitializePositionsDatabaseAsync` |

| Visibility | Thành viên | Vai trò |
|------------|------------|---------|
| `-` static readonly | `Defaults` | DIRECTOR / LECTURER / LEARNER |
| `+` static | `SeedDefaultPositionsAsync` | Tạo nếu thiếu; bổ sung `DefaultRoleName` nếu trống |
| `-` static | `SeedDefaultPositionPermissionsAsync` | Retry Permissions 15×2s; chỉ gắn khi position **chưa có** permission |

| Code | Level | IsManagement | DefaultRole |
|------|-------|--------------|-------------|
| DIRECTOR | 1 | true | Admin |
| LECTURER | 5 | false | Teacher |
| LEARNER | 10 | false | Student |

---

### 4. `Position` / `PositionPermission` — Domain

**`Position`**

| Visibility | Tên | Kiểu | Ràng buộc / ý nghĩa |
|------------|-----|------|---------------------|
| `+` | `Id` | `Guid` | PK; Users `UserPositions` tham chiếu logic |
| `+` | `Code` | `string` | Unique, ≤ 50, non-Unicode |
| `+` | `Name` | `string` | Required, ≤ 150 |
| `+` | `Description` | `string` | ≤ 255 |
| `+` | `Level` | `int` | Bậc; số nhỏ = cao hơn (seed) |
| `+` | `IsManagement` | `bool` | Flag quản lý (Users/Auth/FE) |
| `+` | `DefaultRoleName` | `string?` | Gợi ý Admin/Teacher/Student |
| `+` | `CreatedAt` / `UpdatedAt` | `DateTime` / `DateTime?` | UTC |
| `+` | `Permissions` | `ICollection<PositionPermission>` | Navigation composition |

**`PositionPermission`**

| Visibility | Tên | Kiểu | Ý nghĩa |
|------------|-----|------|---------|
| `+` | `PositionId` | `Guid` | FK → Position (cascade) |
| `+` | `PermissionId` | `Guid` | Logic → PermissionsService |
| `+` | `AssignedAt` | `DateTime` | UTC lúc gán |
| `+` | `Position` | `Position?` | Navigation ngược |

Composite PK `(PositionId, PermissionId)`. Entity không có method nghiệp vụ.

---

### 5. `IPositionRepository` / `PositionRepository`

| Visibility | Thành viên | Cơ chế |
|------------|------------|--------|
| `-` | `_db : PositionsDbContext` | EF Core |
| `+` | `GetAll` / `GetPaged` / `SearchAll` | OrderBy Level, Name; Approximate Code/Name/Description/DefaultRoleName |
| `+` | `GetById` / `GetByCode` / `GetByIds` / `GetByCodes` | Lookup + batch resolve |
| `+` | `CodeExistsAsync` | Unique check |
| `+` | `AddAsync` / `UpdateAsync` / `DeleteAsync` | CUD (cascade) |
| `+` | `SetPermissionsAsync` | **Replace**: xóa hết rồi insert lại |
| `+` | `GetPermissionIdsByPositionIdsAsync` | Map position → list PermissionId |
| `+` | `CountAsync` | Đếm |
| `-` static | `ApplySearch` | `WhereApproximate` |

---

### 6. `PositionsDbContext` / `DatabaseBootstrap`

| Class | Members | Quan hệ |
|-------|---------|---------|
| `PositionsDbContext` | `+ Positions`, `+ PositionPermissions`; `# OnModelCreating` (unique Code, cascade, index PermissionId) | Manages 2 entity |
| `DatabaseBootstrap` «static» | `+ Add…`, `+ Initialize…`, `- ApplySchemaUpdatesAsync` | Patch cột `DefaultRoleName` + tạo bảng `PositionPermissions` nếu DB legacy thiếu |

---

### 7. `IPermissionsApiClient` / `PermissionsApiClient` — Messaging

| Visibility | Thành viên | HTTP |
|------------|------------|------|
| `-` | `_http : HttpClient` | Base `:5008` + Internal Key |
| `+` | `GetAllAsync()` | `GET api/permissions` → `[]` nếu lỗi |
| `+` | `ValidateIdsAsync(ids)` | Mọi Guid phải có trong catalog |
| «record» | `ExternalPermissionDto` | Id, Code, Description, timestamps |

---

### 8. DTO layer

| Class Name | Stereotype | Thuộc tính chính | Quan hệ |
|------------|------------|------------------|---------|
| `PositionDto` | «record» | Entity + PermissionIds + Permissions[] enrich | Output |
| `CreatePositionDto` | «record» | Code, Name, Level, IsManagement, DefaultRoleName?, PermissionIds? | Input tạo |
| `UpdatePositionDto` | «record» | Tất cả optional; `PermissionIds != null` = replace | Partial update |
| `ResolvePositionsRequest` | «record» | `Ids` | Batch resolve |
| `PositionPermissionItemDto` | «record» | Id, Code, Description | Item enrich từ catalog |

---

### Ma trận phụ thuộc

```text
PositionsController
        │
        ▼
IPositionAppService ◁·· PositionAppService
                              │
              ┌───────────────┴───────────────┐
              ▼                               ▼
     IPositionRepository              IPermissionsApiClient
              │                               │
              ▼                               ▼
     PositionRepository               PermissionsApiClient
              │                        → PermissionsService :5008
              ▼
     PositionsDbContext
              ├── Position 1 ──* PositionPermission
              └── Cascade OnDelete

PositionSeedService ──▶ AppService + Repository + PermissionsApiClient
UsersService / Auth ──HTTP──▶ POST /api/positions/resolve
```

---

## Các sơ đồ phân tích (UML & User Story)

### 1. Sơ đồ Trình tự — Sequence Diagram

#### 1.1 Tạo chức vụ kèm gán quyền

```mermaid
sequenceDiagram
    autonumber
    actor Admin
    participant GW as Gateway :5000
    participant C as PositionsController
    participant S as PositionAppService
    participant P as PermissionsApiClient
    participant PS as PermissionsService :5008
    participant R as PositionRepository
    participant DB as PositionsDb

    Admin->>GW: POST /api/positions + JWT Admin + DTO
    GW->>C: forward
    C->>S: CreateAsync(dto)
    S->>S: NormalizeCode + ValidateDefaultRole
    alt Có PermissionIds
        S->>P: ValidateIdsAsync(ids)
        P->>PS: GET api/permissions + Internal Key
        PS-->>P: catalog
        alt Guid thiếu / PS down
            S-->>Admin: 400
        end
    end
    S->>R: AddAsync(Position)
    R->>DB: INSERT Positions
    S->>R: SetPermissionsAsync(id, ids)
    R->>DB: DELETE cũ + INSERT PositionPermissions
    S->>P: GetAllAsync (enrich)
    S-->>Admin: 201 PositionDto
```

#### 1.2 Resolve batch (Users / Auth)

```mermaid
sequenceDiagram
    autonumber
    participant Users as UsersService / Auth
    participant C as PositionsController
    participant S as PositionAppService
    participant R as PositionRepository
    participant P as PermissionsApiClient

    Users->>C: POST /resolve { ids: [...] } + JWT/Internal Key
    C->>S: ResolveAsync(ids)
    S->>R: GetByIdsAsync(ids)
    S->>R: GetPermissionIdsByPositionIdsAsync
    S->>P: GetAllAsync()
    S->>S: ToDto (PermissionIds + Permissions enrich)
    S-->>Users: List PositionDto
    Note over Users: Auth union permission role ∪ position → JWT claims
```

#### 1.3 Seed chức vụ + quyền mặc định

```mermaid
sequenceDiagram
    autonumber
    participant Prog as Program
    participant Seed as PositionSeedService
    participant S as PositionAppService
    participant R as PositionRepository
    participant P as PermissionsApiClient

    Prog->>Seed: SeedDefaultPositionsAsync
    loop DIRECTOR / LECTURER / LEARNER
        Seed->>R: CodeExistsAsync
        alt Thiếu
            Seed->>S: CreateAsync(...)
        else Có nhưng DefaultRoleName trống
            Seed->>S: UpdateAsync(DefaultRoleName)
        end
    end
    loop attempt 1..15
        Seed->>P: GetAllAsync
        alt catalog trống
            Seed->>Seed: Delay 2s
        else có data
            Seed->>Seed: break
        end
    end
    loop mỗi chức vụ seed
        Seed->>R: GetPermissionIds...
        alt chưa có PermissionIds
            Seed->>S: UpdateAsync(PermissionIds: defaults)
        else đã có
            Seed->>Seed: skip (không ghi đè)
        end
    end
```

---

### 2. Sơ đồ Hoạt động — Activity Diagram

#### 2.1 Create / Update / gán quyền

```mermaid
flowchart TD
    A([Create / Update]) --> B{JWT + Admin?}
    B -->|Không| Z0([401 / 403])
    B -->|Có| C[NormalizeCode / Validate Name / DefaultRole]
    C --> D{Có PermissionIds?}
    D -->|Có| E[ValidateIdsAsync qua Permissions]
    E --> F{OK?}
    F -->|Không| Z1([400])
    F -->|Có| G{Create hay Update?}
    D -->|Không / null Update| G
    G -->|Create| H[Add Position]
    H --> I{PermissionIds.Count > 0?}
    I -->|Có| J[SetPermissionsAsync replace]
    I -->|Không| K[MapOneAsync enrich]
    J --> K
    G -->|Update| L[Partial gán field]
    L --> M{PermissionIds != null?}
    M -->|Có| J
    M -->|Không| N[UpdateAsync + UpdatedAt]
    N --> K
    K --> O([201 / 200])
```

#### 2.2 Import upsert

```mermaid
flowchart TD
    A([POST /import Admin]) --> B[Đọc từng dòng Tabular]
    B --> C{Code + Name + Level hợp lệ?}
    C -->|Không| E[ImportRowError]
    C -->|Có| D[Parse IsManagement / DefaultRole / PermissionCodes]
    D --> F[PermissionCodes → Guids qua catalog]
    F --> G{Map OK?}
    G -->|Không| E
    G -->|Có| H{Code đã tồn tại?}
    H -->|Không| I[CreateAsync → created++]
    H -->|Có| J[UpdateAsync kèm PermissionIds → updated++]
    I --> K{Còn dòng?}
    J --> K
    E --> K
    K -->|Có| B
    K -->|Hết| L([200 ImportResult])
```

---

### 3. Sơ đồ Trạng thái — State Machine Diagram

#### 3.1 Vòng đời `Position`

```mermaid
stateDiagram-v2
    [*] --> Absent

    Absent --> Present: Seed Create / Admin POST / Import Create
    Present --> Present: Partial Update\nImport Update cùng Code
    Present --> Deleted: Admin DELETE
    Deleted --> [*]: Cascade xóa PositionPermissions

    state Present {
        [*] --> NoPerms: vừa tạo chưa gán quyền
        NoPerms --> HasPerms: SetPermissionsAsync / Seed quyền
        HasPerms --> HasPerms: Replace set PermissionIds
        HasPerms --> NoPerms: Update PermissionIds = []
    }

    note right of Present
      IsManagement + DefaultRoleName
      ảnh hưởng Users/Auth khi resolve,
      không đổi state máy bên trong service
    end note
```

#### 3.2 Vòng đời gán quyền trên chức vụ

```mermaid
stateDiagram-v2
    [*] --> Unassigned: Position mới / PermissionIds rỗng

    Unassigned --> Assigned: SetPermissionsAsync(ids ≠ ∅)\nSeed chỉ khi chưa có quyền
    Assigned --> Assigned: Replace toàn bộ set
    Assigned --> Unassigned: SetPermissionsAsync([])
    Assigned --> [*]: Xóa Position (cascade)
    Unassigned --> [*]: Xóa Position

    note right of Assigned
      PermissionId chỉ lưu Guid —
      Code/Description enrich lúc đọc
      từ PermissionsService
    end note
```

| Trạng thái | Ý nghĩa |
|------------|---------|
| **Absent / Present** | Tồn tại trong `Positions` |
| **NoPerms / HasPerms** | Có hay không có dòng `PositionPermissions` |
| **Assigned** | Đã gán ≥ 1 PermissionId; Auth có thể union vào JWT |
| **Deleted** | Hard delete + cascade junction |

---

### 4. Sơ đồ Triển khai — Deployment Diagram

```mermaid
flowchart TB
    subgraph ClientNode["Nút Client"]
        Browser["Web / SPA — quản trị chức vụ"]
    end

    subgraph EdgeNode["Nút Edge"]
        GW["Gateway YARP :5000<br/>/api/positions/**"]
    end

    subgraph AppNodes["Nút Application"]
        Pos["«artifact» PositionsService.dll<br/>Kestrel :5009"]
        Perm["«artifact» PermissionsService.dll<br/>Kestrel :5008"]
        Users["«artifact» UsersService"]
        Auth["«artifact» AuthService"]
    end

    subgraph DataNodes["Nút Data"]
        PosDb[("SQL Server<br/>PositionsDb<br/>Positions + PositionPermissions")]
        PermDb[("SQL Server<br/>PermissionsDb")]
    end

    Browser -->|"JWT Bearer"| GW
    GW -->|"positions-cluster"| Pos
    Pos -->|"HTTP + Internal Key"| Perm
    Users -->|"POST /resolve"| Pos
    Auth -.->|"qua Users / resolve"| Pos
    Pos -->|"EF Core"| PosDb
    Perm --> PermDb
```

| Node | Cổng / tài nguyên |
|------|-------------------|
| Gateway | `:5000` |
| PositionsService | `:5009` |
| PermissionsService | `:5008` |
| PositionsDb | SQL — unique `Code`, cascade junction |

Không Redis, không RabbitMQ.

---

### 5. Sơ đồ Thành phần — Component Diagram

```mermaid
flowchart TB
    subgraph Ext["External"]
        FE[Frontend]
        GW[Gateway]
        PermSvc[PermissionsService]
        Users[UsersService]
        SQL[(PositionsDb)]
    end

    subgraph PositionsService["«component» PositionsService"]
        API["«component» API<br/>PositionsController"]
        App["«component» Application<br/>PositionAppService"]
        Seed["«component» Bootstrap<br/>PositionSeedService"]
        Msg["«component» Messaging<br/>PermissionsApiClient"]
        Dal["«component» Persistence<br/>PositionRepository<br/>PositionsDbContext"]
        Dom["«component» Domain<br/>Position + PositionPermission"]
        Dto["«component» Contracts<br/>PositionDtos"]
    end

    subgraph SharedComp["«component» Shared"]
        Jwt[JWT / AppRoles / AppPermissions]
        Common[ImportExport / Pagination / Search]
    end

    FE --> GW --> API
    Users --> API
    API --> App
    API -.-> Jwt
    API -.-> Dto
    Seed --> App
    Seed --> Msg
    App --> Msg --> PermSvc
    App --> Dal --> SQL
    App -.-> Common
    App -.-> Dom
    Dal --> Dom
```

| Thành phần | Trách nhiệm |
|------------|-------------|
| **API** | HTTP CRUD, resolve batch, Admin import/export |
| **Application** | Normalize Code, validate role/permissions, map enrich |
| **Messaging** | Validate/enrich catalog Permissions |
| **Bootstrap** | Seed 3 chức vụ + quyền mặc định (retry) |
| **Persistence** | Replace permissions, batch GetByIds, cascade delete |
| **Domain** | Composition Position ↔ PositionPermission |

---

### 6. Sơ đồ Đối tượng — Object Diagram

Snapshot: chức vụ LECTURER đã seed, đang được Users resolve.

```mermaid
classDiagram
    direction LR

    class lect {
        <<object : Position>>
        Id = b7...
        Code = "LECTURER"
        Name = "Giảng viên"
        Level = 5
        IsManagement = false
        DefaultRoleName = "Teacher"
    }

    class pp1 {
        <<object : PositionPermission>>
        PositionId = b7...
        PermissionId = p1...
        AssignedAt = ...
    }

    class pp2 {
        <<object : PositionPermission>>
        PositionId = b7...
        PermissionId = p2...
    }

    class ext1 {
        <<object : ExternalPermissionDto>>
        Id = p1...
        Code = "STUDENT.VIEW"
        Description = "Xem học viên"
    }

    class dto1 {
        <<object : PositionDto>>
        Code = "LECTURER"
        PermissionIds = [p1..., p2..., ...]
        Permissions = [STUDENT.VIEW, CLASS.VIEW, ...]
    }

    class resolveReq {
        <<object : ResolvePositionsRequest>>
        Ids = [b7...]
    }

    lect --> pp1 : composition
    lect --> pp2 : composition
    pp1 ..> ext1 : PermissionId logic
    resolveReq --> dto1 : ResolveAsync
    lect --> dto1 : maps + enrich
```

| Object | Điểm nổi bật |
|--------|---------------|
| `lect` | `IsManagement=false`, gợi ý role Teacher |
| `pp1`/`pp2` | Chỉ lưu Guid; không lưu Code trong PositionsDb |
| `dto1` | Enrich Code/Description từ Permissions lúc đọc |

---

### 7. Sơ đồ Use Case — Use Case Diagram

**Hệ thống:** PositionsService (chức vụ nghiệp vụ + gán permission catalog)  
**Actors chính:** Admin IAM, Người dùng đã login.  
**Actors phụ (supporting):** UsersService / Auth (resolve), PermissionsService.

### 7.1 Sơ đồ tổng quan

```mermaid
flowchart TB
    subgraph Actors["Actors"]
        Admin(["«actor»<br/>Admin IAM"])
        User(["«actor»<br/>Người dùng đã login"])
        UsersAuth(["«actor»<br/>UsersService / Auth"])
        Perms(["«actor»<br/>PermissionsService"])
    end

    subgraph System["«system» PositionsService"]
        UC01(["UC-01 Xem danh sách chức vụ"])
        UC02(["UC-02 Xem phân trang / lọc / tìm"])
        UC03(["UC-03 Xem chức vụ theo Id"])
        UC04(["UC-04 Xem chức vụ theo Code"])
        UC05(["UC-05 Resolve batch Ids"])
        UC06(["UC-06 Tạo chức vụ"])
        UC07(["UC-07 Cập nhật chức vụ"])
        UC08(["UC-08 Xóa chức vụ"])
        UC09(["UC-09 Export CSV/XLSX"])
        UC10(["UC-10 Tải template import"])
        UC11(["UC-11 Import upsert chức vụ"])
        UC12(["UC-12 Kiểm tra sức khỏe dịch vụ"])
    end

    User --> UC01
    User --> UC02
    User --> UC03
    User --> UC04
    User --> UC05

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

    UsersAuth --> UC05
    UsersAuth --> UC03
    UsersAuth --> UC04

    UC01 -.->|«include» enrich PermissionCodes| Perms
    UC02 -.->|«include» enrich PermissionCodes| Perms
    UC03 -.->|«include» enrich PermissionCodes| Perms
    UC04 -.->|«include» enrich PermissionCodes| Perms
    UC05 -.->|«include» enrich PermissionCodes| Perms
    UC06 -.->|«include» validate PermissionIds| Perms
    UC07 -.->|«include» validate PermissionIds| Perms
    UC11 -.->|«include» resolve PermissionCodes| Perms
    UC11 -.->|«include»| UC06
    UC11 -.->|«include»| UC07
```

> Mermaid không có kiểu `usecaseDiagram` chuẩn UML; sơ đồ trên dùng flowchart với stereotype «actor» / «system» / quan hệ `include` / `extend`.

### 7.2 Sơ đồ theo gói chức năng

```mermaid
flowchart LR
    Admin(["Admin IAM"])
    User(["User đã login"])
    UsersAuth(["Users / Auth"])

    subgraph Catalog["Gói: Catalog chức vụ"]
        C1([List / paged])
        C2([By Id / By Code])
        C3([Resolve batch])
    end

    subgraph Manage["Gói: Quản trị chức vụ"]
        M1([Tạo Code + Level + Role])
        M2([Sửa partial + replace perms])
        M3([Xóa hard + cascade junction])
        M4([Unique Code UPPER])
    end

    subgraph DataOps["Gói: Dữ liệu"]
        D1([Export])
        D2([Import template])
        D3([Import upsert theo Code])
    end

    User --> Catalog
    Admin --> Catalog
    Admin --> Manage
    Admin --> DataOps
    UsersAuth --> C2
    UsersAuth --> C3
    Manage --> M4
```

### 7.3 Actors

| Actor | Loại | Mô tả |
|-------|------|--------|
| **Admin IAM** | Primary | Role `Admin`; CRUD chức vụ, gán `PermissionIds`, import/export |
| **Người dùng đã login** | Primary | `AppRoles.All`; đọc catalog list/paged/by-id/by-code; gọi resolve |
| **UsersService / Auth** | Supporting | Consumer nội bộ: `POST /resolve` / đọc by-id/code để lấy permission gắn chức vụ khi gán role |
| **PermissionsService** | Supporting | Validate `PermissionIds`; enrich Code/Description; resolve PermissionCodes khi import |
| **Gateway / Auth** *(ngầm)* | Supporting | JWT edge; tiền điều kiện mọi UC API (trừ `/health`) |

### 7.4 Danh sách Use Case

| ID | Use Case | Actor chính | Include / Extend | API |
|----|----------|-------------|------------------|-----|
| UC-01 | Xem danh sách chức vụ | Người dùng, Admin | enrich PermissionCodes từ Permissions | `GET /api/positions` |
| UC-02 | Xem phân trang / lọc / tìm | Người dùng, Admin | search Code/Name; enrich perms | `GET /api/positions/paged` |
| UC-03 | Xem chức vụ theo Id | Người dùng, Admin, Users/Auth | enrich PermissionCodes | `GET /api/positions/{id}` |
| UC-04 | Xem chức vụ theo Code | Người dùng, Admin, Users/Auth | Code uppercase lookup | `GET /api/positions/by-code/{code}` |
| UC-05 | Resolve batch Ids | Người dùng, Admin, Users/Auth | trả map Id → Position + perms | `POST /api/positions/resolve` |
| UC-06 | Tạo chức vụ | Admin | Code unique UPPER; validate PermissionIds; DefaultRoleName | `POST /api/positions` |
| UC-07 | Cập nhật chức vụ | Admin | partial; replace tập PermissionIds; unique Code | `PUT /api/positions/{id}` |
| UC-08 | Xóa chức vụ | Admin | hard delete; cascade `PositionPermissions` | `DELETE /api/positions/{id}` |
| UC-09 | Export CSV/XLSX | Admin | PermissionCodes ngăn `;` | `GET /api/positions/export` |
| UC-10 | Tải template import | Admin | headers `ImportHeaders` | `GET /api/positions/import-template` |
| UC-11 | Import upsert | Admin | upsert theo Code; resolve PermissionCodes | `POST /api/positions/import` |
| UC-12 | Health check | Hệ thống / Ops | kiểm tra `PositionsDb` | `GET /health` |

### 7.5 Quan hệ Include / Extend

| Quan hệ | Từ → Đến | Ý nghĩa |
|---------|----------|---------|
| «include» | UC-01…UC-05 → Enrich perms | `PermissionsApiClient` map Guid → Code/Description |
| «include» | UC-06, UC-07 → Validate PermissionIds | Mọi Id phải tồn tại trên PermissionsService |
| «include» | UC-06, UC-07 → Validate Code / Role | Code trim+Upper unique; `DefaultRoleName` ∈ Admin\|Teacher\|Student |
| «include» | UC-11 → UC-06 hoặc UC-07 | Upsert theo `Code` uppercase |
| «include» | UC-11 → Resolve PermissionCodes | Codes `;` → Guid qua Permissions |
| «extend» | UC-07 ← replace permissions | Body có `PermissionIds` → thay toàn bộ junction |
| «extend» | Seed (startup) | DIRECTOR / LECTURER / LEARNER + quyền mặc định nếu thiếu |

### 7.6 Ràng buộc nghiệp vụ gắn Use Case

```text
«precondition» mọi UC API (trừ /health)
  └─ JWT hợp lệ HOẶC X-Internal-Service-Key (→ role Admin)

UC-01…UC-05 Đọc / Resolve
  └─ Authorize AppRoles.All (catalog mở cho mọi user đã login)

UC-06 Create
  ├─ Code trim + Upper, unique, không rỗng
  ├─ DefaultRoleName ∈ { Admin, Teacher, Student }
  ├─ Level (int); IsManagement (bool)
  ├─ PermissionIds (nếu có) phải tồn tại trên PermissionsService
  └─ Id = NewGuid(); cascade ghi PositionPermissions

UC-07 Update
  ├─ Partial: null field = giữ nguyên
  ├─ Đổi Code → unique exclude chính nó (UPPER)
  └─ Có PermissionIds → replace toàn bộ junction

UC-08 Delete
  └─ Hard delete Position + cascade PositionPermissions

UC-09 / UC-10 / UC-11
  └─ Role Admin; import max 10 MB; .csv / .xlsx
     Upsert key = Code (UPPER); PermissionCodes ngăn cách ;

Seed (khởi động, không qua API)
  └─ DIRECTOR / LECTURER / LEARNER; gắn quyền mặc định nếu chưa có
     (không ghi đè PermissionIds đã cấu hình tay)
```

---

### 8. User Story Mapping

**Persona:** Admin (IAM), UsersService / Auth (consumer), User đã login (đọc catalog).

```text
EPIC: Chức vụ nghiệp vụ + gán quyền (PositionsService)
│
├─ ACTIVITY: Duyệt chức vụ
│   ├─ US-01  User đã login xem danh sách / phân trang chức vụ.
│   ├─ US-02  Tra cứu theo Id hoặc Code.
│   └─ US-03  Users/Auth resolve batch Ids để lấy permission gắn chức vụ.
│
├─ ACTIVITY: Quản trị chức vụ
│   ├─ US-04  Admin tạo chức vụ (Code unique, Level, IsManagement, DefaultRole).
│   ├─ US-05  Admin sửa partial + thay thế tập quyền.
│   ├─ US-06  Admin xóa chức vụ (cascade PositionPermissions).
│   └─ US-07  Admin import/export CSV/XLSX (PermissionCodes ;).
│
├─ ACTIVITY: Khởi tạo hệ thống
│   ├─ US-08  Seed DIRECTOR / LECTURER / LEARNER nếu thiếu.
│   ├─ US-09  Chờ Permissions catalog rồi gắn quyền mặc định (không ghi đè nếu đã có).
│   └─ US-10  Patch schema legacy (DefaultRoleName, bảng junction).
│
└─ ACTIVITY: Toàn vẹn IAM
    ├─ US-11  Mọi PermissionId phải tồn tại trên PermissionsService.
    └─ US-12  DefaultRoleName chỉ Admin / Teacher / Student.
```

#### MoSCoW

| ID | Story | Priority | Endpoint / cơ chế |
|----|-------|----------|-------------------|
| US-01 | List / paged | Must | `GET /`, `GET /paged` |
| US-02 | Get by id/code | Must | `GET /{id}`, `GET /by-code/{code}` |
| US-03 | Resolve batch | Must | `POST /resolve` |
| US-04 | Create | Must | `POST /` Admin |
| US-05 | Partial update + replace perms | Must | `PUT /{id}` |
| US-06 | Delete cascade | Must | `DELETE /{id}` |
| US-07 | Import / Export | Should | `/export`, `/import` |
| US-08 | Seed 3 chức vụ | Must | `PositionSeedService` |
| US-09 | Seed quyền + retry | Must | chờ Permissions 15×2s |
| US-10 | Schema patch | Should | `ApplySchemaUpdatesAsync` |
| US-11 | Validate PermissionIds | Must | `ValidateIdsAsync` |
| US-12 | Validate DefaultRole | Must | `ValidateDefaultRole` |

Chưa đáp ứng (backlog): API resolve theo codes; soft delete; sync khi Permissions xóa mã; versioning tập quyền chức vụ.

#### Story → Component

```mermaid
flowchart LR
    subgraph Stories
        US04[US-04 Create]
        US03[US-03 Resolve]
        US09[US-09 Seed quyền]
        US07[US-07 Import]
    end
    subgraph Components
        C[PositionsController]
        S[PositionAppService]
        Seed[PositionSeedService]
        R[PositionRepository]
        P[PermissionsApiClient]
    end

    US04 --> C --> S
    US04 --> P
    US04 --> R
    US03 --> C --> S --> R
    US03 --> P
    US09 --> Seed --> S
    US09 --> Seed --> P
    US07 --> C --> S --> P
```

---

## Nguyên lý hoạt động

### 1. Khởi động service

```
EnvLoader.Load()
      │
      ├─ SQL_*, JWT_*, PERMISSIONS_SERVICE_URL, INTERNAL_SERVICE_KEY
      ▼
WebApplicationBuilder
      ├─ AddControllers + JSON camelCase
      ├─ AddSharedJwtAuthentication (JWT / Internal Key)
      ├─ AddFrontendCors
      ├─ AddPositionsDatabase → PositionsDbContext → PositionsDb
      ├─ AddHttpClient<IPermissionsApiClient> → PermissionsService :5008
      │     + InternalServiceKeyHandler
      ├─ AddScoped<IPositionRepository, PositionRepository>
      └─ AddScoped<IPositionAppService, PositionAppService>
      ▼
InitializePositionsDatabaseAsync()
      ├─ EnsureCreated (retry)
      └─ SQL patch: cột DefaultRoleName + bảng PositionPermissions (DB cũ)
PositionSeedService.SeedDefaultPositionsAsync()
      ├─ tạo DIRECTOR / LECTURER / LEARNER nếu thiếu
      └─ chờ Permissions catalog → gắn PermissionIds mặc định
      ▼
CORS → Authentication → Authorization → Controllers
GET /health  → CanConnectAsync(PositionsDb)
```

Nên start **sau** PermissionsService để seed quyền chức vụ thành công.

### 2. Phân quyền API

| Hành động | Role |
|-----------|------|
| List / paged / get / by-code / resolve | `AppRoles.All` (đã login) |
| Create / Update / Delete | Admin |
| Export / Import / Template | Admin |

UsersService / Auth gọi `resolve` (hoặc list) với JWT hoặc Internal Key.

### 3. Mô hình dữ liệu

```
PositionsDb
├── Positions
│     ├─ Code unique (Upper, space → _)
│     ├─ Name, Description, Level
│     ├─ IsManagement          ← flag quản lý (đưa vào login DTO / Users)
│     └─ DefaultRoleName?      ← Admin | Teacher | Student (gợi ý role)
└── PositionPermissions
      ├─ PK (PositionId, PermissionId)
      ├─ PermissionId → PermissionsService (không FK SQL)
      └─ Cascade delete khi xóa Position
```

Khác **Role** (RolesService): Role = vai trò hệ thống JWT; Position = chức vụ nghiệp vụ. User có thể kiêm nhiều chức vụ (`UserPositions` ở UsersService).

### 4. CRUD + gán quyền

```
POST /api/positions  (Admin)
      ├─ Code unique, Name bắt buộc
      ├─ DefaultRoleName ∈ {Admin, Teacher, Student} hoặc null
      ├─ PermissionIds (nếu có) → PermissionsApiClient.ValidateIdsAsync
      ├─ Add Position
      └─ SetPermissionsAsync (replace toàn bộ)

PUT /api/positions/{id}  (Admin)
      ├─ Partial update (null = giữ nguyên)
      └─ PermissionIds != null → replace set quyền

DELETE → cascade PositionPermissions
```

`SetPermissionsAsync`: xóa hết `PositionPermissions` của position rồi insert lại danh sách mới.

### 5. Resolve (batch cho Users / Auth)

```
POST /api/positions/resolve
Body: { ids: Guid[] }
      └─ GetByIdsAsync → MapListAsync
            ├─ PermissionIds từ PositionPermissions
            └─ enrich Code/Description từ Permissions catalog
```

`ResolveByCodesAsync` có trên AppService (seed / nội bộ); Controller chỉ expose resolve theo Ids.

Dùng khi UsersService load user kèm chức vụ → Auth nhúng `position` / permission claims vào JWT lúc login.

### 6. Seed mặc định

| Code | Name | Level | IsManagement | DefaultRole |
|------|------|-------|--------------|-------------|
| DIRECTOR | Giám đốc | 1 | true | Admin |
| LECTURER | Giảng viên | 5 | false | Teacher |
| LEARNER | Học viên | 10 | false | Student |

Quyền mặc định (chỉ gắn nếu position **chưa có** permission nào):

| Chức vụ | Quyền (rút gọn) |
|---------|-----------------|
| DIRECTOR | Full CRUD nhiều resource HR/đào tạo + VIEW Audit/Session |
| LECTURER | Full Student/Class + VIEW/UPDATE Profile + VIEW Certificate/Experience/Research/Audit |
| LEARNER | VIEW Student/Class/Session + VIEW/UPDATE Profile |

Chờ PermissionsService tới 15 lần × 2s nếu catalog trống.

### 7. Import / Export

**Headers:**  
`Code`, `Name`, `Description`, `Level`, `IsManagement`, `DefaultRoleName`, `PermissionCodes`

```
Import (Admin, ≤ 10 MB)
      ├─ bắt buộc: Code, Name, Level (int)
      ├─ IsManagement: true/1/yes … (mặc định false)
      ├─ PermissionCodes: STUDENT.VIEW;CLASS.CREATE;… (`;`)
      │     → map Code → Guid qua Permissions GetAll
      ├─ đã có Code → UpdateAsync (kèm PermissionIds)
      └─ chưa có    → CreateAsync

Export: PermissionIds → PermissionCodes (`;`)
```

### 8. Gọi chéo PermissionsService

```
PositionsService
      │  HttpClient + X-Internal-Service-Key
      ▼
PermissionsService :5008
      GET api/permissions
      → GetAllAsync / ValidateIdsAsync / map Code↔Id
```

Không đi Gateway. Không lưu tên permission trong PositionsDb.

### 9. Chuỗi IAM liên quan

```
Permissions (catalog)
      ▲ validate / enrich
Positions (chức vụ + PositionPermissions)
      ▲ resolve by ids
Users (UserPositions)
      ▲ login
Auth → JWT claims: position codes + permission codes (union role ∪ position)
```

### 10. Phân loại lỗi

| Trường hợp | HTTP |
|------------|------|
| Chưa login | `401` |
| Không phải Admin (ghi) | `403` |
| Không tìm thấy chức vụ | `404` |
| Code trùng / role sai / permission không tồn tại / Permissions down | `400` |
| File import sai / trống | `400` |
| Health DB lỗi | `503` |

---

## Chi tiết từng file & biến / trường

### `Program.cs`
| Bước | Việc |
|------|------|
| `AddPositionsDatabase` | `PositionsDb` |
| `AddHttpClient<IPermissionsApiClient>` | `:5008` + Internal Key |
| Seed sau EnsureCreated | `PositionSeedService` |
| `/health` | `{ status, service, database }` |

### `Controllers/PositionsController.cs`
| Action | Route | Việc |
|--------|-------|------|
| `GetAll` / `GetPaged` | `/`, `/paged` | Catalog + search |
| `Resolve` | `POST /resolve` | Batch theo Ids |
| `GetById` / `GetByCode` | `/{id}`, `/by-code/{code}` | Chi tiết + permissions |
| `Create` / `Update` / `Delete` | Admin | CRUD |
| `Export` / `Import` / `ImportTemplate` | Admin | Tabular |

### `Entities/Position.cs`
| Field | Ý nghĩa |
|-------|---------|
| `Id` | Guid PK |
| `Code` | Mã unique |
| `Name` / `Description` | Hiển thị |
| `Level` | Bậc (sắp xếp; số nhỏ = cao hơn trong seed) |
| `IsManagement` | Flag quản lý (Users/Auth/Frontend) |
| `DefaultRoleName` | Gợi ý role hệ thống |
| `Permissions` | Navigation `PositionPermission` |

### `Entities/PositionPermission.cs`
| Field | Ý nghĩa |
|-------|---------|
| `PositionId` + `PermissionId` | Composite PK |
| `AssignedAt` | UTC lúc gán |
| `PermissionId` | Guid từ PermissionsService |

### `Dto/PositionDtos.cs`
| Record | Trường chính |
|--------|----------------|
| `PositionDto` | Entity + `PermissionIds` + `Permissions[]` (Id/Code/Description) |
| `CreatePositionDto` | Code, Name, Description?, Level, IsManagement, DefaultRoleName?, PermissionIds? |
| `UpdatePositionDto` | Tất cả optional; `PermissionIds != null` = replace |
| `ResolvePositionsRequest` | `Ids` |
| `PositionPermissionItemDto` | Id, Code, Description |

### `Data/PositionsDbContext.cs`
| Cấu hình | Việc |
|----------|------|
| Unique `Code` | Tránh trùng |
| Cascade | Xóa Position → xóa PositionPermissions |
| Max length | Code 50, Name 150, Description 255, DefaultRoleName 50 |

### `Data/DatabaseBootstrap.cs`
`ServiceDatabase.Positions` → `PositionsDb`; patch thêm `DefaultRoleName` và tạo `PositionPermissions` nếu DB legacy thiếu.

### `Repositories/PositionRepository.cs`
| Method | Cơ chế |
|--------|--------|
| List/paged/search | OrderBy Level, Name; Approximate Code/Name/Description/DefaultRoleName |
| `GetByIds` / `GetByCodes` | Batch resolve |
| `SetPermissionsAsync` | Replace toàn bộ gán quyền |
| `GetPermissionIdsByPositionIdsAsync` | Map position → list PermissionId |
| `Delete` | Cascade EF |

### `Services/PositionAppService.cs`
| Thành viên | Việc |
|------------|------|
| `ImportHeaders` | 7 cột cố định |
| `NormalizeCode` | Upper + space→`_` + max 50 |
| `ValidateDefaultRole` | Chỉ Admin/Teacher/Student |
| `Create` / `Update` | Validate Permissions + SetPermissions |
| `ResolveAsync` | Batch map DTO đầy đủ quyền |
| `ImportAsync` | Upsert theo Code; PermissionCodes → Guids |
| `MapListAsync` / `MapOneAsync` | Enrich permission từ catalog |

Deps: `IPositionRepository`, `IPermissionsApiClient`.

### `Services/PositionSeedService.cs`
| Việc | Chi tiết |
|------|----------|
| Seed 3 chức vụ | Skip nếu Code đã có; bổ sung DefaultRoleName nếu trống |
| Seed quyền | Retry Permissions GetAll; chỉ gắn khi chưa có PermissionIds |

### `Messaging/PermissionsApiClient.cs`
| Method | Việc |
|--------|------|
| `GetAllAsync` | `GET api/permissions` |
| `ValidateIdsAsync` | Mọi Guid phải tồn tại trong catalog |
| `ExternalPermissionDto` | Id, Code, Description, timestamps |

### `Properties/launchSettings.json`
`applicationUrl`: `http://localhost:5009`.

Chi tiết kiến trúc chung: [`../README.md`](../README.md).
