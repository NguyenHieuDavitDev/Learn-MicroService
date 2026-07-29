# RolesService

Vai trò hệ thống (JWT role) + gán permission catalog. Port **5006** → **RolesDb**. Gateway: `/api/roles`.

## Cấu trúc thư mục

```
RolesService/
├── RolesService.csproj
├── Program.cs
├── appsettings.json
├── README.md
├── Controllers/
│   └── RolesController.cs          ← api/roles (+ by-name, import/export)
├── Dto/
│   └── RoleDtos.cs                 ← RoleDto, Create/Update, PermissionItem
├── Entities/
│   ├── AppRole.cs                  ← Id int, Name, IsActive
│   └── RolePermission.cs           ← gán PermissionId (logic UUID)
├── Data/
│   ├── RolesDbContext.cs
│   └── DatabaseBootstrap.cs        ← RolesDb + patch RolePermissions
├── Repositories/
│   ├── IRoleRepository.cs
│   └── RoleRepository.cs           ← CRUD, SetPermissions, by-name
├── Services/
│   ├── RoleAppService.cs           ← validate quyền, import/export, built-in guard
│   └── RoleSeedService.cs          ← Admin/Teacher/Student + quyền mặc định
├── Messaging/
│   └── PermissionsApiClient.cs     ← HTTP → PermissionsService :5008
└── Properties/
    └── launchSettings.json         ← Port 5006
```

## Luồng tổng

`Controller` → `RoleAppService` → `RoleRepository` → `RolesDb`  
Validate / enrich quyền: `PermissionsApiClient` → PermissionsService (`:5008`).

---

## Phân tích Class Diagram

Ký hiệu visibility: `+` public · `-` private · `#` protected · «interface» / «record» / «static». `$` = static, `*` = extension method.

### Sơ đồ tổng quan

```mermaid
classDiagram
    direction TB

    class RolesController {
        -IRoleAppService _roles
        +GetAll() IActionResult
        +GetPaged(int, int, string?) ActionResult
        +Export(string, string?) IActionResult
        +ImportTemplate(string) IActionResult
        +Import(IFormFile, string?) ActionResult
        +GetById(int) IActionResult
        +GetByName(string) IActionResult
        +Create(CreateRoleDto) IActionResult
        +Update(int, UpdateRoleDto) IActionResult
        +Delete(int) IActionResult
        -ResolveFormat(string, string?) TabularFormat$
    }

    class IRoleAppService {
        <<interface>>
        +GetAllAsync()
        +GetPagedAsync(PagedQuery)
        +GetByIdAsync(int)
        +GetByNameAsync(string)
        +CreateAsync(CreateRoleDto)
        +UpdateAsync(int, UpdateRoleDto)
        +DeleteAsync(int)
        +ExportAsync(string?, TabularFormat)
        +GetImportTemplateAsync(TabularFormat)
        +ImportAsync(Stream, TabularFormat)
    }

    class RoleAppService {
        +ImportHeaders string[]$
        -IRoleRepository _roles
        -IPermissionsApiClient _permissions
        -ResolvePermissionIdsFromCodesAsync(...)
        -MapAsync(AppRole)
        -SafeGetCatalogAsync()
        -IsBuiltInRole(string)$
        -ToDto(...)$
        -ParseSemicolonList(string?)$
        -ParseBool(string, bool)$
    }

    class RoleSeedService {
        <<static>>
        -Defaults tuple[]$
        +SeedDefaultRolesAsync(IServiceProvider)$
        -SeedDefaultRolePermissionsAsync(IServiceProvider)$
    }

    class IRoleRepository {
        <<interface>>
        +GetPagedAsync(...)
        +SearchAllAsync(string?)
        +GetAllAsync()
        +GetByIdAsync(int)
        +GetByNameAsync(string)
        +NameExistsAsync(string, int?)
        +AddAsync(AppRole)
        +UpdateAsync(AppRole)
        +DeleteAsync(int)
        +CountAsync()
        +GetPermissionIdsAsync(int)
        +GetPermissionIdsByRoleIdsAsync(IEnumerable~int~)
        +SetPermissionsAsync(int, IReadOnlyList~Guid~)
    }

    class RoleRepository {
        -RolesDbContext _db
        -ApplySearch(IQueryable, string?)$
    }

    class AppRole {
        +int Id
        +string Name
        +string Description
        +bool IsActive
        +DateTime CreatedAt
        +ICollection~RolePermission~ Permissions
    }

    class RolePermission {
        +int RoleId
        +Guid PermissionId
        +DateTime AssignedAt
        +AppRole Role
    }

    class RolesDbContext {
        +DbSet~AppRole~ Roles
        +DbSet~RolePermission~ RolePermissions
        #OnModelCreating(ModelBuilder)
    }

    class DatabaseBootstrap {
        <<static>>
        +ServiceDatabase Database$
        +string DatabaseName$
        +AddRolesDatabase()*
        +InitializeRolesDatabaseAsync()*
        -ApplySchemaUpdatesAsync(RolesDbContext)$
    }

    class IPermissionsApiClient {
        <<interface>>
        +GetAllAsync()
        +GetByIdAsync(Guid)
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

    class RoleDto {
        <<record>>
        +int Id
        +string Name
        +bool IsActive
        +IReadOnlyList~Guid~ PermissionIds
        +IReadOnlyList~RolePermissionItemDto~ Permissions
    }

    class CreateRoleDto {
        <<record>>
        +string Name
        +string Description
        +IReadOnlyList~Guid~? PermissionIds
    }

    class UpdateRoleDto {
        <<record>>
        +string? Name
        +bool? IsActive
        +IReadOnlyList~Guid~? PermissionIds
    }

    class RolePermissionItemDto {
        <<record>>
        +Guid Id
        +string Code
        +string Description
    }

    RolesController --> IRoleAppService : dependency
    IRoleAppService <|.. RoleAppService : realization
    RoleAppService --> IRoleRepository : uses
    RoleAppService --> IPermissionsApiClient : validates / enriches
    RoleAppService ..> AppRole : creates
    RoleAppService ..> RoleDto : maps
    RoleSeedService ..> IRoleRepository : Add / SetPermissions
    RoleSeedService ..> IPermissionsApiClient : chờ catalog
    IRoleRepository <|.. RoleRepository : realization
    RoleRepository --> RolesDbContext : uses
    RolesDbContext "1" --> "*" AppRole : manages
    AppRole "1" --> "*" RolePermission : composition / cascade
    RolePermission --> AppRole : FK RoleId
    DatabaseBootstrap ..> RolesDbContext : configures + patch
    IPermissionsApiClient <|.. PermissionsApiClient : realization
    PermissionsApiClient ..> ExternalPermissionDto : deserializes
    RolesController ..> CreateRoleDto : receives
    RolesController ..> RoleDto : returns
```

### Quan hệ tổng hợp

| Quan hệ | Từ → Đến | Ý nghĩa |
|---------|----------|---------|
| **Dependency** | `RolesController` → `IRoleAppService` | Controller ủy thác CRUD / by-name / import |
| **Realization** | `RoleAppService` → `IRoleAppService` | Application service + built-in guard |
| **Realization** | `RoleRepository` → `IRoleRepository` | Persist + `SetPermissions` replace |
| **Realization** | `PermissionsApiClient` → `IPermissionsApiClient` | HTTP nội bộ tới Permissions |
| **Composition** | `AppRole` → `RolePermission` | Cascade delete; composite PK `(RoleId, PermissionId)` |
| **Association (EF)** | `RolesDbContext` → AppRole / RolePermission | Hai bảng |
| **Dependency** | AppService → `IPermissionsApiClient` | `ValidateIdsAsync`, enrich; fallback “(permission đã gỡ)” |
| **Dependency logic** | `PermissionId` → PermissionsService | Không FK SQL cross-service |
| **Dependency logic** | `AppRole.Id` / `Name` → Users `RoleId` / Auth JWT claim | Resolve by-name lúc login |
| **Uses (Shared)** | Seed / Guard → `AppRoles`, `AppPermissions` | Built-in Admin/Teacher/Student |
| **Uses (Shared)** | Controller → `AppRoles` | Admin ghi; All đọc |
| **Generalization** | Controller → `ControllerBase`; DbContext → `DbContext` | ASP.NET Core / EF Core |

Khác **Position** (PositionsService): Role = claim JWT hệ thống (`int` Id); Position = chức vụ nghiệp vụ (`Guid`). Role có **built-in guard** (không xóa / không `IsActive=false`).

---

### 1. `RolesController` — Presentation

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `RolesController` |
| **Namespace** | `RolesService.Controllers` |
| **Kế thừa / stereotype** | `ControllerBase`; `[ApiController]`, `[Route("api/[controller]")]`, `[Authorize]` |

**Thuộc tính**

| Visibility | Tên | Kiểu |
|------------|-----|------|
| `-` private readonly | `_roles` | `IRoleAppService` |

**Phương thức**

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `+` | `GetAll` / `GetPaged` | Catalog + Approximate |
| `+` | `GetById(int)` / `GetByName(string)` | Chi tiết + permissions; Auth resolve theo tên |
| `+` | `Create` / `Update` / `Delete` | Chỉ Admin |
| `+` | `Export` / `ImportTemplate` / `Import` | Admin, ≤ 10 MB |
| `-` static | `ResolveFormat(fileName, format?)` | Query format hoặc phần mở rộng |

Không có endpoint `resolve` batch theo Ids (khác Positions) — Auth/Users dùng `by-name` hoặc list.

---

### 2. `IRoleAppService` / `RoleAppService` — Application

**Thuộc tính**

| Visibility | Tên | Kiểu | Vai trò |
|------------|-----|------|---------|
| `+` static readonly | `ImportHeaders` | `string[]` | Name, Description, IsActive, PermissionCodes |
| `-` private readonly | `_roles` | `IRoleRepository` | Persistence |
| `-` private readonly | `_permissions` | `IPermissionsApiClient` | Catalog quyền |

**Phương thức public**

| Visibility | Signature | Kết quả |
|------------|-----------|---------|
| `+` | `GetAllAsync` / `GetPagedAsync` / `GetByIdAsync` / `GetByNameAsync` | Map + enrich permissions |
| `+` | `CreateAsync` | Name unique; IsActive=true; SetPermissions nếu có |
| `+` | `UpdateAsync` | **Partial**; cấm tắt built-in; `PermissionIds != null` = replace |
| `+` | `DeleteAsync` | Cấm xóa built-in; cascade RolePermissions |
| `+` | `ExportAsync` / `ImportAsync` | Upsert theo Name; PermissionCodes `;` |

**Phương thức private**

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `-` | `ResolvePermissionIdsFromCodesAsync` | Code → Guid qua catalog |
| `-` | `MapAsync` / `SafeGetCatalogAsync` | Enrich; catalog lỗi → dict rỗng |
| `-` static | `IsBuiltInRole` | Admin / Teacher / Student |
| `-` static | `ToDto` | Fallback code 8 ký tự + “(permission đã gỡ)” |
| `-` static | `ParseSemicolonList` / `ParseBool` | Helpers import |

---

### 3. `RoleSeedService` — Bootstrap

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `RoleSeedService` |
| **Stereotype** | «static» |
| **Gọi lúc** | Sau `InitializeRolesDatabaseAsync` |

| Visibility | Thành viên | Vai trò |
|------------|------------|---------|
| `-` static readonly | `Defaults` | Admin / Teacher / Student |
| `+` static | `SeedDefaultRolesAsync` | Chỉ khi `CountAsync() == 0` |
| `-` static | `SeedDefaultRolePermissionsAsync` | Retry Permissions 15×2s; chỉ gắn khi role **chưa có** permission |

| Role | Quyền mặc định |
|------|-----------------|
| Admin | **Toàn bộ** catalog |
| Teacher | Full Student/Class + VIEW Audit + VIEW/UPDATE Profile + VIEW/DELETE Session |
| Student | VIEW Student/Class/Session + VIEW/UPDATE Profile |

---

### 4. `AppRole` / `RolePermission` — Domain

**`AppRole`**

| Visibility | Tên | Kiểu | Ràng buộc / ý nghĩa |
|------------|-----|------|---------------------|
| `+` | `Id` | `int` | PK identity; Users `RoleId` tham chiếu |
| `+` | `Name` | `string` | Unique, ≤ 50; JWT role claim |
| `+` | `Description` | `string` | ≤ 200 |
| `+` | `IsActive` | `bool` | Mặc định true; built-in không được false |
| `+` | `CreatedAt` | `DateTime` | UTC |
| `+` | `Permissions` | `ICollection<RolePermission>` | Navigation composition |

**`RolePermission`**

| Visibility | Tên | Kiểu | Ý nghĩa |
|------------|-----|------|---------|
| `+` | `RoleId` | `int` | FK → AppRole (cascade) |
| `+` | `PermissionId` | `Guid` | Logic → PermissionsService |
| `+` | `AssignedAt` | `DateTime` | UTC lúc gán |
| `+` | `Role` | `AppRole` | Navigation ngược |

Composite PK `(RoleId, PermissionId)`. Entity không có method nghiệp vụ.

---

### 5. `IRoleRepository` / `RoleRepository`

| Visibility | Thành viên | Cơ chế |
|------------|------------|--------|
| `-` | `_db : RolesDbContext` | EF Core |
| `+` | `GetAll` / `GetPaged` / `SearchAll` | OrderBy Name; Approximate Name+Description |
| `+` | `GetById` / `GetByName` / `NameExists` | Lookup unique |
| `+` | `AddAsync` / `UpdateAsync` / `DeleteAsync` | CUD (cascade) |
| `+` | `CountAsync` | Seed guard |
| `+` | `GetPermissionIdsAsync` / `GetPermissionIdsByRoleIdsAsync` | Load gán quyền |
| `+` | `SetPermissionsAsync` | **Replace**: xóa hết rồi insert lại |
| `-` static | `ApplySearch` | `WhereApproximate` |

---

### 6. `RolesDbContext` / `DatabaseBootstrap`

| Class | Members | Quan hệ |
|-------|---------|---------|
| `RolesDbContext` | `+ Roles`, `+ RolePermissions`; `# OnModelCreating` (unique Name, cascade, index PermissionId) | Manages 2 entity |
| `DatabaseBootstrap` «static» | `+ Add…`, `+ Initialize…`, `- ApplySchemaUpdatesAsync` | Patch tạo `RolePermissions` nếu DB legacy thiếu |

---

### 7. `IPermissionsApiClient` / `PermissionsApiClient` — Messaging

| Visibility | Thành viên | HTTP |
|------------|------------|------|
| `-` | `_http : HttpClient` | Base `:5008` + Internal Key |
| `+` | `GetAllAsync()` | `GET api/permissions` → `[]` nếu lỗi |
| `+` | `GetByIdAsync(Guid)` | `GET api/permissions/{id}` |
| `+` | `ValidateIdsAsync(ids)` | Mọi Guid phải có trong catalog |
| «record» | `ExternalPermissionDto` | Id, Code, Description, timestamps |

---

### 8. DTO layer

| Class Name | Stereotype | Thuộc tính chính | Quan hệ |
|------------|------------|------------------|---------|
| `RoleDto` | «record» | Id, Name, Description, IsActive, CreatedAt, PermissionIds, Permissions[] | Output |
| `CreateRoleDto` | «record» | Name, Description, PermissionIds? | Input tạo |
| `UpdateRoleDto` | «record» | Tất cả optional; `PermissionIds != null` = replace | Partial update |
| `RolePermissionItemDto` | «record» | Id, Code, Description | Item enrich / fallback đã gỡ |

---

### Ma trận phụ thuộc

```text
RolesController
        │
        ▼
IRoleAppService ◁·· RoleAppService
                      │  IsBuiltInRole guard
              ┌───────┴───────────────┐
              ▼                       ▼
     IRoleRepository          IPermissionsApiClient
              │                       │
              ▼                       ▼
     RoleRepository           PermissionsApiClient
              │                → PermissionsService :5008
              ▼
     RolesDbContext
              ├── AppRole 1 ──* RolePermission
              └── Cascade OnDelete

RoleSeedService ──▶ Repository + PermissionsApiClient
Users / Auth ──HTTP──▶ GET /api/roles/by-name/{name}
```

---

## Các sơ đồ phân tích (UML & User Story)

### 1. Sơ đồ Trình tự — Sequence Diagram

#### 1.1 Tạo role kèm gán quyền

```mermaid
sequenceDiagram
    autonumber
    actor Admin
    participant GW as Gateway :5000
    participant C as RolesController
    participant S as RoleAppService
    participant P as PermissionsApiClient
    participant PS as PermissionsService :5008
    participant R as RoleRepository
    participant DB as RolesDb

    Admin->>GW: POST /api/roles + JWT Admin + DTO
    GW->>C: forward
    C->>S: CreateAsync(dto)
    S->>S: Trim Name + NameExistsAsync
    S->>P: ValidateIdsAsync(PermissionIds)
    P->>PS: GET api/permissions + Internal Key
    alt Guid thiếu / PS down
        S-->>Admin: 400
    else OK
        S->>R: AddAsync(AppRole IsActive=true)
        R->>DB: INSERT Roles
        S->>R: SetPermissionsAsync(id, ids)
        R->>DB: DELETE cũ + INSERT RolePermissions
        S->>P: GetAllAsync (enrich)
        S-->>Admin: 201 RoleDto
    end
```

#### 1.2 Auth resolve quyền theo tên role

```mermaid
sequenceDiagram
    autonumber
    participant Auth as AuthService / Users
    participant C as RolesController
    participant S as RoleAppService
    participant R as RoleRepository
    participant P as PermissionsApiClient

    Auth->>C: GET /by-name/Teacher + JWT/Internal Key
    C->>S: GetByNameAsync("Teacher")
    S->>R: GetByNameAsync
    S->>R: GetPermissionIdsAsync(roleId)
    S->>P: GetAllAsync (SafeGetCatalog)
    S->>S: ToDto — enrich hoặc fallback đã gỡ
    S-->>Auth: 200 RoleDto
    Note over Auth: Union permission role ∪ position → JWT claims
```

#### 1.3 Seed + built-in guard khi xóa

```mermaid
sequenceDiagram
    autonumber
    participant Prog as Program
    participant Seed as RoleSeedService
    participant R as RoleRepository
    participant P as PermissionsApiClient
    participant S as RoleAppService

    Prog->>Seed: SeedDefaultRolesAsync
    Seed->>R: CountAsync
    alt Count == 0
        Seed->>R: AddAsync Admin / Teacher / Student
    end
    loop attempt 1..15
        Seed->>P: GetAllAsync
        alt trống
            Seed->>Seed: Delay 2s
        else có data
            Seed->>Seed: break
        end
    end
    Seed->>R: SetPermissionsAsync (chỉ nếu chưa có quyền)

    Note over S: Runtime — Admin DELETE /api/roles/{builtInId}
    S->>S: IsBuiltInRole → 400 "Không thể xóa vai trò hệ thống"
```

---

### 2. Sơ đồ Hoạt động — Activity Diagram

#### 2.1 Create / Update / Delete (built-in)

```mermaid
flowchart TD
    A([Create / Update / Delete]) --> B{JWT + Admin?}
    B -->|Không| Z0([401 / 403])
    B -->|Có| C{Loại thao tác?}

    C -->|Create| D[Name bắt buộc + unique]
    D --> E[ValidateIdsAsync nếu có PermissionIds]
    E --> F[Add IsActive=true + SetPermissions]
    F --> G([201])

    C -->|Update| H[Partial gán field]
    H --> I{IsBuiltIn và IsActive=false?}
    I -->|Có| Z1([400 Không thể vô hiệu hóa])
    I -->|Không| J{PermissionIds != null?}
    J -->|Có| K[Validate + SetPermissions replace]
    J -->|Không| L[UpdateAsync]
    K --> L
    L --> M([200])

    C -->|Delete| N{IsBuiltInRole?}
    N -->|Có| Z2([400 Không thể xóa])
    N -->|Không| O[Hard delete + cascade]
    O --> P([204])
```

#### 2.2 Import upsert theo Name

```mermaid
flowchart TD
    A([POST /import Admin]) --> B[Đọc từng dòng]
    B --> C{Name bắt buộc?}
    C -->|Không| E[ImportRowError]
    C -->|Có| D[Parse IsActive / PermissionCodes → Guids]
    D --> F{Map OK?}
    F -->|Không| E
    F -->|Có| G{Name đã tồn tại?}
    G -->|Không| H[CreateAsync]
    H --> I{isActive=false?}
    I -->|Có| J[UpdateAsync IsActive=false<br/>fail nếu built-in]
    I -->|Không| K[created++]
    J --> K
    G -->|Có| L[UpdateAsync kèm PermissionIds]
    L --> M{OK?}
    M -->|Không VD tắt built-in| E
    M -->|Có| N[updated++]
    K --> O{Còn dòng?}
    N --> O
    E --> O
    O -->|Có| B
    O -->|Hết| P([200 ImportResult])
```

---

### 3. Sơ đồ Trạng thái — State Machine Diagram

#### 3.1 Vòng đời `AppRole`

```mermaid
stateDiagram-v2
    [*] --> Absent

    Absent --> Active: Seed (Count==0) / Admin Create / Import Create
    Active --> Inactive: Update IsActive=false\n(chỉ role custom)
    Inactive --> Active: Update IsActive=true
    Active --> Deleted: Admin DELETE (chỉ custom)
    Inactive --> Deleted: Admin DELETE (chỉ custom)
    Deleted --> [*]: Cascade RolePermissions

    state Active {
        [*] --> NoPerms
        NoPerms --> HasPerms: SetPermissions / Seed quyền
        HasPerms --> HasPerms: Replace PermissionIds
        HasPerms --> NoPerms: PermissionIds = []
    }

    note right of Active
      Built-in Admin/Teacher/Student:
      không chuyển Inactive,
      không Deleted
    end note
```

#### 3.2 Built-in vs custom

```mermaid
stateDiagram-v2
    [*] --> BuiltIn: Name ∈ {Admin, Teacher, Student}
    [*] --> Custom: Name khác

    BuiltIn --> BuiltIn: Update Name/Description/Permissions
    BuiltIn --> BuiltIn: Cố IsActive=false → reject
    BuiltIn --> BuiltIn: Cố Delete → reject

    Custom --> Custom: Update / deactivate / replace perms
    Custom --> [*]: Delete OK
```

| Trạng thái | Ý nghĩa |
|------------|---------|
| **Active / Inactive** | `IsActive`; Auth nên bỏ qua role inactive |
| **NoPerms / HasPerms** | Có hay không `RolePermissions` |
| **BuiltIn** | Ba vai trò hệ thống bất biến về delete/deactivate |
| **Deleted** | Hard delete + cascade junction |

---

### 4. Sơ đồ Triển khai — Deployment Diagram

```mermaid
flowchart TB
    subgraph ClientNode["Nút Client"]
        Browser["Web / SPA — quản trị vai trò"]
    end

    subgraph EdgeNode["Nút Edge"]
        GW["Gateway YARP :5000<br/>/api/roles/**"]
    end

    subgraph AppNodes["Nút Application"]
        Roles["«artifact» RolesService.dll<br/>Kestrel :5006"]
        Perm["«artifact» PermissionsService.dll<br/>Kestrel :5008"]
        Users["«artifact» UsersService"]
        Auth["«artifact» AuthService"]
    end

    subgraph DataNodes["Nút Data"]
        RolesDb[("SQL Server<br/>RolesDb<br/>Roles + RolePermissions")]
        PermDb[("SQL Server<br/>PermissionsDb")]
    end

    Browser -->|"JWT Bearer"| GW
    GW -->|"roles-cluster"| Roles
    Roles -->|"HTTP + Internal Key"| Perm
    Users -->|"by-name / list"| Roles
    Auth -->|"by-name lúc login"| Roles
    Roles -->|"EF Core"| RolesDb
    Perm --> PermDb
```

| Node | Cổng / tài nguyên |
|------|-------------------|
| Gateway | `:5000` |
| RolesService | `:5006` |
| PermissionsService | `:5008` |
| RolesDb | SQL — unique `Name`, cascade junction |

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
        Auth[AuthService]
        SQL[(RolesDb)]
    end

    subgraph RolesService["«component» RolesService"]
        API["«component» API<br/>RolesController"]
        App["«component» Application<br/>RoleAppService"]
        Seed["«component» Bootstrap<br/>RoleSeedService"]
        Msg["«component» Messaging<br/>PermissionsApiClient"]
        Dal["«component» Persistence<br/>RoleRepository<br/>RolesDbContext"]
        Dom["«component» Domain<br/>AppRole + RolePermission"]
        Dto["«component» Contracts<br/>RoleDtos"]
    end

    subgraph SharedComp["«component» Shared"]
        Jwt[JWT / AppRoles / AppPermissions]
        Common[ImportExport / Pagination / Search]
    end

    FE --> GW --> API
    Users --> API
    Auth --> API
    API --> App
    API -.-> Jwt
    API -.-> Dto
    Seed --> Dal
    Seed --> Msg
    App --> Msg --> PermSvc
    App --> Dal --> SQL
    App -.-> Common
    App -.-> Dom
    Dal --> Dom
```

| Thành phần | Trách nhiệm |
|------------|-------------|
| **API** | HTTP CRUD, by-name, Admin import/export |
| **Application** | Built-in guard, validate permissions, enrich / fallback đã gỡ |
| **Messaging** | Validate/enrich catalog Permissions |
| **Bootstrap** | Seed 3 role (nếu trống) + quyền mặc định (retry) |
| **Persistence** | Replace permissions, cascade delete |
| **Domain** | Composition AppRole ↔ RolePermission |

---

### 6. Sơ đồ Đối tượng — Object Diagram

Snapshot: role Teacher đã seed, Auth resolve by-name.

```mermaid
classDiagram
    direction LR

    class teacher {
        <<object : AppRole>>
        Id = 2
        Name = "Teacher"
        Description = "Giáo viên — quản lý học viên và lớp học"
        IsActive = true
    }

    class rp1 {
        <<object : RolePermission>>
        RoleId = 2
        PermissionId = p1...
        AssignedAt = ...
    }

    class rp2 {
        <<object : RolePermission>>
        RoleId = 2
        PermissionId = p2...
    }

    class ext1 {
        <<object : ExternalPermissionDto>>
        Id = p1...
        Code = "STUDENT.VIEW"
        Description = "Xem học viên"
    }

    class orphan {
        <<object : RolePermissionItemDto fallback>>
        Id = orphanGuid
        Code = "A1B2C3D4"
        Description = "(permission đã gỡ)"
    }

    class dto1 {
        <<object : RoleDto>>
        Name = "Teacher"
        IsActive = true
        PermissionIds = [p1..., p2..., ...]
        Permissions = [STUDENT.VIEW, ...]
    }

    teacher --> rp1 : composition
    teacher --> rp2 : composition
    rp1 ..> ext1 : PermissionId logic
    teacher --> dto1 : maps + enrich
    orphan ..> dto1 : nếu catalog thiếu Guid
```

| Object | Điểm nổi bật |
|--------|---------------|
| `teacher` | Built-in — không xóa / không deactivate |
| `rp1` | Chỉ lưu Guid; Code enrich lúc đọc |
| `orphan` | Catalog thiếu → fallback hiển thị “(permission đã gỡ)” |

---

### 7. Sơ đồ Use Case — Use Case Diagram

**Hệ thống:** RolesService (vai trò JWT + gán permission catalog)  
**Actors chính:** Admin IAM, Người dùng đã đăng nhập.  
**Actors phụ (supporting):** UsersService, PermissionsService.

### 7.1 Sơ đồ tổng quan

```mermaid
flowchart TB
    subgraph Actors["Actors"]
        Admin(["«actor»<br/>Admin IAM"])
        User(["«actor»<br/>Người dùng đã login"])
        Users(["«actor»<br/>UsersService"])
        Perms(["«actor»<br/>PermissionsService"])
    end

    subgraph System["«system» RolesService"]
        UC01(["UC-01 Liệt kê toàn bộ vai trò"])
        UC02(["UC-02 Liệt kê phân trang / tìm kiếm"])
        UC03(["UC-03 Xem vai trò theo Id"])
        UC04(["UC-04 Xem vai trò theo Name"])
        UC05(["UC-05 Tạo vai trò custom"])
        UC06(["UC-06 Cập nhật vai trò"])
        UC07(["UC-07 Xóa vai trò custom"])
        UC08(["UC-08 Export CSV/XLSX"])
        UC09(["UC-09 Tải template import"])
        UC10(["UC-10 Import upsert vai trò"])
        UC11(["UC-11 Kiểm tra sức khỏe dịch vụ"])
    end

    User --> UC01
    User --> UC02
    User --> UC03
    User --> UC04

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

    Users --> UC03
    Users --> UC04

    UC01 -.->|«include» enrich PermissionCodes| Perms
    UC02 -.->|«include» enrich PermissionCodes| Perms
    UC03 -.->|«include» enrich PermissionCodes| Perms
    UC04 -.->|«include» enrich PermissionCodes| Perms
    UC05 -.->|«include» validate PermissionIds| Perms
    UC06 -.->|«include» validate + replace permissions| Perms
    UC06 -.->|«extend» guard built-in| UC06
    UC07 -.->|«extend» chặn xóa built-in| UC07
    UC10 -.->|«include»| UC05
    UC10 -.->|«include»| UC06
    UC10 -.->|«include» resolve PermissionCodes| Perms
```

> Mermaid không có kiểu `usecaseDiagram` chuẩn UML; sơ đồ trên dùng flowchart với stereotype «actor» / «system» / quan hệ `include` / `extend`.

### 7.2 Sơ đồ theo gói chức năng

```mermaid
flowchart LR
    Admin(["Admin"])
    User(["User đã login"])
    Users(["UsersService"])

    subgraph Browse["Gói: Tra cứu vai trò"]
        B1([List / paged])
        B2([Xem theo Id])
        B3([Xem theo Name exact])
        B4([Tìm kiếm q])
        B5([Enrich permissions từ catalog])
    end

    subgraph Manage["Gói: Quản trị IAM"]
        M1([Tạo role custom])
        M2([Sửa Name / Description / IsActive])
        M3([Thay thế tập PermissionIds])
        M4([Xóa role custom])
        M5([Guard Admin/Teacher/Student])
    end

    subgraph DataOps["Gói: Dữ liệu"]
        D1([Export])
        D2([Import template])
        D3([Import upsert theo Name])
    end

    User --> Browse
    Admin --> Browse
    Admin --> Manage
    Admin --> DataOps
    Users --> B2
    Users --> B3
    Browse --> B5
    Manage --> M5
```

### 7.3 Actors

| Actor | Loại | Mô tả |
|-------|------|--------|
| **Admin IAM** | Primary | Role `Admin`; CRUD role custom, import/export, bật/tắt role |
| **Người dùng đã login** | Primary | `AppRoles.All`; xem list/paged/get — dùng cho UI IAM hoặc tra cứu catalog |
| **UsersService** | Supporting | Gọi `GET /by-name/{name}` và `GET /{id}` (Internal Key) khi map user → role + `PermissionIds` lúc verify/login |
| **PermissionsService** | Supporting | `ValidateIdsAsync` khi ghi; `GetAll` enrich `Permissions[]` khi đọc; import resolve `PermissionCodes` |
| **Gateway / Auth** *(ngầm)* | Supporting | JWT edge; tiền điều kiện mọi UC API (trừ `/health`) |

### 7.4 Danh sách Use Case

| ID | Use Case | Actor chính | Include / Extend | API |
|----|----------|-------------|------------------|-----|
| UC-01 | Liệt kê toàn bộ vai trò | Người dùng, Admin | include → enrich catalog Permissions | `GET /api/roles` |
| UC-02 | Liệt kê phân trang / tìm kiếm | Người dùng, Admin | query `q` trên Name/Description | `GET /api/roles/paged` |
| UC-03 | Xem vai trò theo Id | Người dùng, Admin, UsersService | include → enrich; fallback permission đã gỡ | `GET /api/roles/{id}` |
| UC-04 | Xem vai trò theo Name | Người dùng, Admin, UsersService | tra cứu exact; dùng resolve role lúc login | `GET /api/roles/by-name/{name}` |
| UC-05 | Tạo vai trò custom | Admin | include → `ValidateIdsAsync`; `IsActive=true` mặc định | `POST /api/roles` |
| UC-06 | Cập nhật vai trò | Admin | include → validate/replace permissions; extend → guard built-in | `PUT /api/roles/{id}` |
| UC-07 | Xóa vai trò custom | Admin | extend → chặn Admin/Teacher/Student; cascade `RolePermissions` | `DELETE /api/roles/{id}` |
| UC-08 | Export CSV/XLSX | Admin | map `PermissionIds` → codes `;`-separated | `GET /api/roles/export` |
| UC-09 | Tải template import | Admin | headers `ImportHeaders` | `GET /api/roles/import-template` |
| UC-10 | Import upsert | Admin | include UC-05 hoặc UC-06 theo Name; resolve PermissionCodes | `POST /api/roles/import` |
| UC-11 | Health check | Hệ thống / Ops | kiểm tra kết nối `RolesDb` | `GET /health` |

### 7.5 Quan hệ Include / Extend

| Quan hệ | Từ → Đến | Ý nghĩa |
|---------|----------|---------|
| «include» | UC-01…UC-04 → Enrich catalog | `SafeGetCatalogAsync` → `Permissions[]` + `PermissionIds` |
| «include» | UC-05, UC-06 → Validate PermissionIds | Mọi id phải tồn tại trên PermissionsService |
| «include» | UC-06 → Replace permissions | `PermissionIds != null` → xóa hết gán cũ, insert mới |
| «extend» | UC-06 ← Guard built-in | Không cho `IsActive=false` với Admin/Teacher/Student |
| «extend» | UC-07 ← Guard built-in | `IsBuiltInRole` → không xóa ba role hệ thống |
| «include» | UC-10 → UC-05 hoặc UC-06 | Upsert theo Name; row mới → Create, đã có → Update |
| «include» | UC-10 → Resolve PermissionCodes | Map code → Guid qua catalog PermissionsService |

### 7.6 Ràng buộc nghiệp vụ gắn Use Case

```text
«precondition» mọi UC API (trừ /health)
  └─ JWT hợp lệ HOẶC X-Internal-Service-Key (→ role Admin)

UC-01…UC-04 Đọc
  └─ Authorize AppRoles.All (mọi user đã login)

UC-05 Create
  ├─ Name trim, unique, không rỗng
  ├─ PermissionIds → ValidateIdsAsync (có thể rỗng)
  └─ IsActive = true mặc định

UC-06 Update
  ├─ Partial: null field = giữ nguyên
  ├─ Built-in: không IsActive = false
  └─ Đổi Name vẫn unique (kể cả built-in — chưa chặn đổi tên built-in)

UC-07 Delete
  ├─ Built-in Admin / Teacher / Student → 400
  └─ Hard delete role + cascade RolePermissions

UC-08 / UC-09 / UC-10
  └─ Role Admin; import max 10 MB; format .csv / .xlsx

UC-03 / UC-04 (UsersService)
  └─ Internal Key → Admin; trả PermissionIds cho union JWT claims

Seed (khởi động, không qua API)
  └─ 3 role built-in + gán quyền mặc định khi DB trống / role chưa có permission
```

---

### 8. User Story Mapping

**Persona:** Admin (IAM), Auth / Users (consumer), User đã login (đọc catalog).

```text
EPIC: Vai trò hệ thống + gán quyền (RolesService)
│
├─ ACTIVITY: Duyệt vai trò
│   ├─ US-01  User đã login xem danh sách / phân trang role.
│   ├─ US-02  Tra cứu theo Id hoặc theo Name exact.
│   └─ US-03  Auth/Users lấy PermissionIds của role lúc login (by-name).
│
├─ ACTIVITY: Quản trị vai trò
│   ├─ US-04  Admin tạo role custom + gán PermissionIds.
│   ├─ US-05  Admin sửa partial + thay thế tập quyền / bật tắt.
│   ├─ US-06  Admin xóa role custom (cascade RolePermissions).
│   └─ US-07  Admin import/export CSV/XLSX (PermissionCodes ;).
│
├─ ACTIVITY: Bảo vệ hệ thống
│   ├─ US-08  Không xóa Admin / Teacher / Student.
│   ├─ US-09  Không vô hiệu hóa ba role built-in.
│   └─ US-10  Seed 3 role + quyền mặc định khi DB trống / chưa gán.
│
└─ ACTIVITY: Toàn vẹn IAM
    ├─ US-11  Mọi PermissionId phải tồn tại trên PermissionsService (khi ghi).
    └─ US-12  Đọc vẫn hiện permission đã gỡ khỏi catalog (fallback).
```

#### MoSCoW

| ID | Story | Priority | Endpoint / cơ chế |
|----|-------|----------|-------------------|
| US-01 | List / paged | Must | `GET /`, `GET /paged` |
| US-02 | Get by id/name | Must | `GET /{id}`, `GET /by-name/{name}` |
| US-03 | Auth resolve | Must | by-name + PermissionIds |
| US-04 | Create | Must | `POST /` Admin |
| US-05 | Partial update + replace | Must | `PUT /{id}` |
| US-06 | Delete custom | Must | `DELETE /{id}` |
| US-07 | Import / Export | Should | `/export`, `/import` |
| US-08 | Guard xóa built-in | Must | `IsBuiltInRole` |
| US-09 | Guard deactivate built-in | Must | Update check |
| US-10 | Seed + retry Permissions | Must | `RoleSeedService` |
| US-11 | Validate PermissionIds | Must | `ValidateIdsAsync` |
| US-12 | Fallback đã gỡ | Should | `ToDto` + `SafeGetCatalogAsync` |

Chưa đáp ứng (backlog): soft delete; sync khi Permissions xóa mã; batch resolve theo Ids; chặn đổi Name built-in.

#### Story → Component

```mermaid
flowchart LR
    subgraph Stories
        US04[US-04 Create]
        US03[US-03 by-name]
        US08[US-08 Guard built-in]
        US10[US-10 Seed]
    end
    subgraph Components
        C[RolesController]
        S[RoleAppService]
        Seed[RoleSeedService]
        R[RoleRepository]
        P[PermissionsApiClient]
    end

    US04 --> C --> S
    US04 --> P
    US04 --> R
    US03 --> C --> S --> R
    US03 --> P
    US08 --> S
    US10 --> Seed --> R
    US10 --> Seed --> P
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
      ├─ AddRolesDatabase → RolesDbContext → RolesDb
      ├─ AddHttpClient<IPermissionsApiClient> → PermissionsService :5008
      │     + InternalServiceKeyHandler
      ├─ AddScoped<IRoleRepository, RoleRepository>
      └─ AddScoped<IRoleAppService, RoleAppService>
      ▼
InitializeRolesDatabaseAsync()
      ├─ EnsureCreated (retry)
      └─ SQL patch: tạo RolePermissions nếu DB cũ thiếu
RoleSeedService.SeedDefaultRolesAsync()
      ├─ Count==0 → thêm Admin, Teacher, Student
      └─ chờ Permissions catalog → gắn PermissionIds mặc định
      ▼
CORS → Authentication → Authorization → Controllers
GET /health  → CanConnectAsync(RolesDb)
```

Nên start **sau** PermissionsService để seed quyền role thành công.

### 2. Phân quyền API

| Hành động | Role |
|-----------|------|
| List / paged / get by id\|name | `AppRoles.All` (đã login) |
| Create / Update / Delete | Admin |
| Export / Import / Template | Admin |

UsersService / Auth gọi `by-name` / list với JWT hoặc Internal Key để resolve quyền lúc login.

### 3. Mô hình dữ liệu

```
RolesDb
├── Roles (AppRole)
│     ├─ Id (int identity)
│     ├─ Name unique (Admin / Teacher / Student / custom)
│     ├─ Description, IsActive
│     └─ CreatedAt
└── RolePermissions
      ├─ PK (RoleId, PermissionId)
      ├─ PermissionId → PermissionsService (không FK SQL)
      └─ Cascade delete khi xóa Role
```

Khác **Position** (PositionsService): Role = claim JWT hệ thống; Position = chức vụ nghiệp vụ. User gắn `RoleId` ở UsersService; Auth union permission từ Role ∪ Position vào JWT.

### 4. Vai trò hệ thống (built-in)

| Name | Bảo vệ |
|------|--------|
| `Admin` | Không xóa; không `IsActive = false` |
| `Teacher` | Như trên |
| `Student` | Như trên |

`IsBuiltInRole` so khớp đúng tên `AppRoles.*`. Role custom tạo sau vẫn xóa / vô hiệu hóa được.

### 5. CRUD + gán quyền

```
POST /api/roles  (Admin)
      ├─ Name trim, unique, không rỗng
      ├─ PermissionIds → PermissionsApiClient.ValidateIdsAsync
      ├─ IsActive = true (mặc định lúc Create)
      └─ SetPermissionsAsync nếu có ids

PUT /api/roles/{id}  (Admin)
      ├─ Partial: Name/Description/IsActive/PermissionIds null = giữ
      ├─ Không cho tắt IsActive trên built-in
      └─ PermissionIds != null → replace toàn bộ RolePermissions

DELETE /api/roles/{id}
      └─ Built-in → 400; ngược lại hard delete (+ cascade permissions)
```

`SetPermissionsAsync`: xóa hết gán cũ rồi insert danh sách mới.

### 6. Đọc / by-name

```
GET /api/roles
GET /api/roles/paged?q=
GET /api/roles/{id}
GET /api/roles/by-name/{name}   ← Users/Auth resolve theo tên exact
```

DTO luôn kèm:

- `PermissionIds: Guid[]`
- `Permissions: [{ id, code, description }]` enrich từ catalog  
  (permission đã xóa khỏi catalog → code rút gọn + mô tả “(permission đã gỡ)”)

### 7. Seed mặc định

Khi `CountAsync() == 0`:

| Name | Description |
|------|-------------|
| Admin | Quản trị viên — toàn quyền hệ thống |
| Teacher | Giáo viên — quản lý học viên và lớp học |
| Student | Học viên — chỉ xem dữ liệu |

Gán quyền (chỉ nếu role **chưa có** permission nào), sau khi chờ Permissions tới 15×2s:

| Role | Quyền |
|------|--------|
| Admin | **Toàn bộ** permission trong catalog |
| Teacher | Full Student/Class + VIEW Audit + VIEW/UPDATE Profile + VIEW/DELETE Session |
| Student | VIEW Student/Class/Session + VIEW/UPDATE Profile |

### 8. Import / Export

**Headers:** `Name`, `Description`, `IsActive`, `PermissionCodes`

```
Import (Admin, ≤ 10 MB)
      ├─ bắt buộc: Name
      ├─ IsActive: true/1/yes… (mặc định true nếu trống)
      ├─ PermissionCodes: STUDENT.VIEW;CLASS.CREATE;… (`;`)
      │     → map Code → Guid qua Permissions GetAll
      ├─ chưa có Name → Create (+ optionally Update IsActive=false)
      └─ đã có       → UpdateAsync (kèm PermissionIds)

Export: PermissionIds → PermissionCodes (`;`)
```

Không thể import tắt built-in (`IsActive=false` trên Admin/Teacher/Student → lỗi validate).

### 9. Gọi chéo PermissionsService

```
RolesService
      │  HttpClient + X-Internal-Service-Key
      ▼
PermissionsService :5008
      GET api/permissions
      GET api/permissions/{id}
      → ValidateIdsAsync / map Code↔Id / enrich DTO
```

Catalog lỗi / trống khi đọc list → DTO vẫn trả `PermissionIds`; item thiếu tên dùng fallback “(permission đã gỡ)”.

### 10. Chuỗi IAM liên quan

```
Permissions (catalog :5008)
      ▲ validate / enrich
Roles (RolePermissions :5006)
      ▲ by-name / list
Users (RoleId)
      ▲ login
Auth → JWT role claim + union permission (role ∪ positions)
```

### 11. Phân loại lỗi

| Trường hợp | HTTP |
|------------|------|
| Chưa login | `401` |
| Không phải Admin (ghi) | `403` |
| Không tìm thấy role | `404` |
| Name trùng / permission sai / tắt|xóa built-in / Permissions down | `400` |
| File import sai / trống | `400` |
| Health DB lỗi | `503` |

---

## Chi tiết từng file & biến / trường

### `Program.cs`
| Bước | Việc |
|------|------|
| `AddRolesDatabase` | `RolesDb` |
| `AddHttpClient<IPermissionsApiClient>` | `:5008` + Internal Key |
| Seed sau EnsureCreated | `RoleSeedService` |
| `/health` | `{ status, service, database }` |

### `Controllers/RolesController.cs`
| Action | Route | Việc |
|--------|-------|------|
| `GetAll` / `GetPaged` | `/`, `/paged` | Catalog + search |
| `GetById` | `/{id:int}` | Chi tiết + permissions |
| `GetByName` | `/by-name/{name}` | Resolve theo tên |
| `Create` / `Update` / `Delete` | Admin | CRUD |
| `Export` / `Import` / `ImportTemplate` | Admin | Tabular |

### `Entities/AppRole.cs`
| Field | Ý nghĩa |
|-------|---------|
| `Id` | int PK identity |
| `Name` | Unique, max 50 |
| `Description` | max 200 |
| `IsActive` | Bật/tắt role |
| `CreatedAt` | UTC |
| `Permissions` | Navigation `RolePermission` |

### `Entities/RolePermission.cs`
| Field | Ý nghĩa |
|-------|---------|
| `RoleId` + `PermissionId` | Composite PK |
| `AssignedAt` | UTC lúc gán |
| `PermissionId` | Guid từ PermissionsService |

### `Dto/RoleDtos.cs`
| Record | Trường chính |
|--------|----------------|
| `RoleDto` | Id, Name, Description, IsActive, CreatedAt, PermissionIds, Permissions[] |
| `CreateRoleDto` | Name, Description, PermissionIds? |
| `UpdateRoleDto` | Name?, Description?, IsActive?, PermissionIds? — null = không đổi |
| `RolePermissionItemDto` | Id, Code, Description |

### `Data/RolesDbContext.cs`
| Cấu hình | Việc |
|----------|------|
| Unique `Name` | Tránh trùng vai trò |
| Cascade | Xóa Role → xóa RolePermissions |
| Index `PermissionId` | Tra cứu ngược |

### `Data/DatabaseBootstrap.cs`
`ServiceDatabase.Roles` → `RolesDb`; patch tạo `RolePermissions` nếu EnsureCreated không thêm bảng mới trên DB đã tồn tại.

### `Repositories/RoleRepository.cs`
| Method | Cơ chế |
|--------|--------|
| List/paged/search | OrderBy Name; Approximate Name+Description |
| `GetByNameAsync` | Exact match Name |
| `NameExistsAsync` | Unique check |
| `GetPermissionIdsAsync` / `…ByRoleIdsAsync` | Load gán quyền |
| `SetPermissionsAsync` | Replace toàn bộ |
| `Delete` | Cascade EF |

### `Services/RoleAppService.cs`
| Thành viên | Việc |
|------------|------|
| `ImportHeaders` | Name, Description, IsActive, PermissionCodes |
| `IsBuiltInRole` | Admin / Teacher / Student |
| `Create` / `Update` / `Delete` | Validate + guard built-in |
| `ImportAsync` | Upsert theo Name; codes → Guids |
| `SafeGetCatalogAsync` | Catalog lỗi → dictionary rỗng |
| `ToDto` | Enrich permission / fallback đã gỡ |

Deps: `IRoleRepository`, `IPermissionsApiClient`.

### `Services/RoleSeedService.cs`
| Việc | Chi tiết |
|------|----------|
| Seed 3 role | Chỉ khi `Count == 0` |
| Seed quyền | Retry Permissions GetAll; chỉ gắn khi role chưa có PermissionIds |
| Admin | Mọi permission trong catalog |

### `Messaging/PermissionsApiClient.cs`
| Method | Việc |
|--------|------|
| `GetAllAsync` | `GET api/permissions` |
| `GetByIdAsync` | `GET api/permissions/{id}` |
| `ValidateIdsAsync` | Mọi Guid phải tồn tại |
| `ExternalPermissionDto` | Id, Code, Description, timestamps |

### `Properties/launchSettings.json`
`applicationUrl`: `http://localhost:5006`.

Chi tiết kiến trúc chung: [`../README.md`](../README.md).
