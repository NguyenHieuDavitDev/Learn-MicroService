# PermissionsService

Catalog quyền hệ thống (master data IAM). Port **5008** → **PermissionsDb**. Gateway: `/api/permissions`.

## Cấu trúc thư mục

```
PermissionsService/
├── PermissionsService.csproj
├── Program.cs
├── appsettings.json
├── README.md
├── Controllers/
│   └── PermissionsController.cs    ← api/permissions (+ by-code, import/export)
├── Dto/
│   └── PermissionDtos.cs           ← PermissionDto, Create/Update
├── Entities/
│   └── Permission.cs
├── Data/
│   ├── PermissionsDbContext.cs
│   └── DatabaseBootstrap.cs        ← PermissionsDb, EnsureCreated
├── Repositories/
│   ├── IPermissionRepository.cs
│   └── PermissionRepository.cs     ← CRUD, by-code, search
├── Services/
│   ├── PermissionAppService.cs     ← validate Code unique, import/export
│   └── PermissionSeedService.cs    ← seed từ Shared.Auth.AppPermissions
└── Properties/
    └── launchSettings.json         ← Port 5008
```

## Luồng tổng

`Controller` → `PermissionAppService` → `PermissionRepository` → `PermissionsDb`  
Không Messaging / Redis / RabbitMQ — **lá** của chuỗi IAM (Roles / Positions chỉ đọc catalog này).

---

## Phân tích Class Diagram

Ký hiệu visibility: `+` public · `-` private · `#` protected · «interface» / «record» / «static». `$` = static, `*` = extension method.

### Sơ đồ tổng quan

```mermaid
classDiagram
    direction TB

    class PermissionsController {
        -IPermissionAppService _permissions
        +GetAll() IActionResult
        +GetPaged(int, int, string?) ActionResult
        +Export(string, string?) IActionResult
        +ImportTemplate(string) IActionResult
        +Import(IFormFile, string?) ActionResult
        +GetById(Guid) IActionResult
        +GetByCode(string) IActionResult
        +Create(CreatePermissionDto) IActionResult
        +Update(Guid, UpdatePermissionDto) IActionResult
        +Delete(Guid) IActionResult
        -ResolveFormat(string, string?) TabularFormat$
    }

    class IPermissionAppService {
        <<interface>>
        +GetAllAsync()
        +GetPagedAsync(PagedQuery)
        +GetByIdAsync(Guid)
        +GetByCodeAsync(string)
        +CreateAsync(CreatePermissionDto)
        +UpdateAsync(Guid, UpdatePermissionDto)
        +DeleteAsync(Guid)
        +ExportAsync(string?, TabularFormat)
        +GetImportTemplateAsync(TabularFormat)
        +ImportAsync(Stream, TabularFormat)
    }

    class PermissionAppService {
        +ImportHeaders string[]$
        -IPermissionRepository _permissions
        -NormalizeCode(string?) string?$
        -ToDto(Permission) PermissionDto$
    }

    class PermissionSeedService {
        <<static>>
        +SeedDefaultPermissionsAsync(IServiceProvider)$
    }

    class IPermissionRepository {
        <<interface>>
        +GetAllAsync()
        +GetPagedAsync(int, int, string?)
        +SearchAllAsync(string?)
        +GetByIdAsync(Guid)
        +GetByCodeAsync(string)
        +CodeExistsAsync(string, Guid?)
        +AddAsync(Permission)
        +UpdateAsync(Permission)
        +DeleteAsync(Guid)
        +CountAsync()
    }

    class PermissionRepository {
        -PermissionsDbContext _db
        -ApplySearch(IQueryable, string?)$
    }

    class Permission {
        +Guid Id
        +string Code
        +string Description
        +DateTime CreatedAt
        +DateTime? UpdatedAt
    }

    class PermissionsDbContext {
        +DbSet~Permission~ Permissions
        #OnModelCreating(ModelBuilder)
    }

    class DatabaseBootstrap {
        <<static>>
        +ServiceDatabase Database$
        +string DatabaseName$
        +AddPermissionsDatabase()*
        +InitializePermissionsDatabaseAsync()*
    }

    class PermissionDto {
        <<record>>
        +Guid Id
        +string Code
        +string Description
        +DateTime CreatedAt
        +DateTime? UpdatedAt
    }

    class CreatePermissionDto {
        <<record>>
        +string Code
        +string Description
    }

    class UpdatePermissionDto {
        <<record>>
        +string? Code
        +string? Description
    }

    PermissionsController --> IPermissionAppService : dependency
    IPermissionAppService <|.. PermissionAppService : realization
    PermissionAppService --> IPermissionRepository : uses
    PermissionAppService ..> Permission : creates
    PermissionAppService ..> PermissionDto : maps
    PermissionSeedService ..> IPermissionAppService : CreateAsync
    PermissionSeedService ..> IPermissionRepository : CodeExistsAsync
    PermissionSeedService ..> CreatePermissionDto : uses
    IPermissionRepository <|.. PermissionRepository : realization
    PermissionRepository --> PermissionsDbContext : uses
    PermissionsDbContext "1" --> "*" Permission : manages
    DatabaseBootstrap ..> PermissionsDbContext : configures
    PermissionsController ..> CreatePermissionDto : receives
    PermissionsController ..> UpdatePermissionDto : receives
    PermissionsController ..> PermissionDto : returns
```

### Quan hệ tổng hợp

| Quan hệ | Từ → Đến | Ý nghĩa |
|---------|----------|---------|
| **Dependency** | `PermissionsController` → `IPermissionAppService` | Controller ủy thác CRUD / import-export |
| **Realization** | `PermissionAppService` → `IPermissionAppService` | Application service |
| **Realization** | `PermissionRepository` → `IPermissionRepository` | Persist + unique `Code` |
| **Association (EF)** | `PermissionsDbContext` → `Permission` | Một context quản lý catalog |
| **Dependency** | `PermissionSeedService` → AppService + Repository | Seed idempotent từ `AppPermissions.DefaultCatalog()` |
| **Dependency logic** | `Permission.Id` → Roles/Positions | Guid logic (không FK SQL cross-service) |
| **Uses (Shared)** | Controller → `AppRoles` | Admin ghi; All đọc |
| **Uses (Shared)** | Seed → `AppPermissions` | 16 resource × 4 action = 64 mã mặc định |
| **Uses (Shared)** | AppService/Repository → ImportExport, Pagination, Search | Tabular, phân trang, Approximate |
| **Generalization** | Controller → `ControllerBase`; DbContext → `DbContext` | ASP.NET Core / EF Core |

Điểm kiến trúc: **lá IAM** — không gọi HTTP ra ngoài, không Redis/RabbitMQ; RolesService / PositionsService gọi **vào** service này bằng Internal Service Key.

---

### 1. `PermissionsController` — Presentation

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `PermissionsController` |
| **Namespace** | `PermissionsService.Controllers` |
| **Kế thừa / stereotype** | `ControllerBase`; `[ApiController]`, `[Route("api/[controller]")]`, `[Authorize]` |

**Thuộc tính**

| Visibility | Tên | Kiểu |
|------------|-----|------|
| `-` private readonly | `_permissions` | `IPermissionAppService` |

**Phương thức**

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `+` | `GetAll()` | List toàn catalog, `OrderBy Code` |
| `+` | `GetPaged(page, pageSize, q?)` | Phân trang + Approximate |
| `+` | `GetById(Guid)` / `GetByCode(string)` | Tra cứu theo Id hoặc mã chuẩn hóa |
| `+` | `Create` / `Update` / `Delete` | Chỉ Admin |
| `+` | `Export` / `ImportTemplate` / `Import` | Admin, file ≤ 10 MB |
| `-` static | `ResolveFormat(fileName, format?)` | Query format hoặc phần mở rộng |

---

### 2. `IPermissionAppService` / `PermissionAppService` — Application

**Thuộc tính**

| Visibility | Tên | Kiểu | Vai trò |
|------------|-----|------|---------|
| `+` static readonly | `ImportHeaders` | `string[]` | `Code`, `Description` |
| `-` private readonly | `_permissions` | `IPermissionRepository` | Persistence |

**Phương thức public**

| Visibility | Signature | Kết quả |
|------------|-----------|---------|
| `+` | `GetAllAsync` / `GetPagedAsync` | Map `ToDto` |
| `+` | `GetByIdAsync` / `GetByCodeAsync` | `GetByCode` gọi `NormalizeCode` trước |
| `+` | `CreateAsync` | Code unique + Description bắt buộc |
| `+` | `UpdateAsync` | **Partial**: `null` = giữ nguyên field |
| `+` | `DeleteAsync` | Hard delete |
| `+` | `ExportAsync` / `GetImportTemplateAsync` / `ImportAsync` | Upsert theo Code |

**Phương thức private**

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `-` static | `NormalizeCode(string?)` | Trim → Upper; null nếu rỗng hoặc > 100 |
| `-` static | `ToDto(Permission)` | Entity → `PermissionDto` |

---

### 3. `PermissionSeedService` — Bootstrap

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `PermissionSeedService` |
| **Stereotype** | «static» |
| **Gọi lúc** | Sau `InitializePermissionsDatabaseAsync` trong `Program.cs` |

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `+` static | `SeedDefaultPermissionsAsync(IServiceProvider)` | Duyệt `AppPermissions.DefaultCatalog()`; skip nếu `CodeExists`; `CreateAsync` nếu thiếu |

Idempotent: không ghi đè Description đã sửa tay; không xóa mã thừa.

---

### 4. `Permission` — Domain

| Visibility | Tên | Kiểu | Ràng buộc / ý nghĩa |
|------------|-----|------|---------------------|
| `+` | `Id` | `Guid` | PK; được Roles/Positions tham chiếu logic |
| `+` | `Code` | `string` | Unique, non-Unicode, ≤ 100; dạng `RESOURCE.ACTION` |
| `+` | `Description` | `string` | Required, ≤ 255 |
| `+` | `CreatedAt` | `DateTime` | UTC lúc tạo |
| `+` | `UpdatedAt` | `DateTime?` | UTC lúc sửa |

Entity không có method nghiệp vụ, không enum, không navigation.

---

### 5. `IPermissionRepository` / `PermissionRepository`

| Visibility | Thành viên | Cơ chế |
|------------|------------|--------|
| `-` | `_db : PermissionsDbContext` | EF Core |
| `+` | `GetAllAsync` | `OrderBy Code` |
| `+` | `GetPagedAsync` / `SearchAllAsync` | Approximate Code + Description |
| `+` | `GetByIdAsync` / `GetByCodeAsync` / `CodeExistsAsync` | Lookup unique |
| `+` | `AddAsync` / `UpdateAsync` / `DeleteAsync` | CUD |
| `+` | `CountAsync` | Đếm catalog (seed hiện dùng `CodeExists` từng mã) |
| `-` static | `ApplySearch` | `WhereApproximate` |

---

### 6. `PermissionsDbContext` / `DatabaseBootstrap`

| Class | Members | Quan hệ |
|-------|---------|---------|
| `PermissionsDbContext` | `+ Permissions`; `# OnModelCreating` (unique index `Code`, max 100/255) | Manages `Permission` |
| `DatabaseBootstrap` «static» | `+ Database`, `+ DatabaseName`, `+ AddPermissionsDatabase`, `+ Initialize…` | → `PermissionsDb` |

---

### 7. DTO layer

| Class Name | Stereotype | Thuộc tính | Quan hệ |
|------------|------------|-----------|---------|
| `PermissionDto` | «record» | Id, Code, Description, CreatedAt, UpdatedAt | Output |
| `CreatePermissionDto` | «record» | Code, Description (bắt buộc) | Input tạo / seed / import |
| `UpdatePermissionDto` | «record» | Code?, Description? — `null` = không đổi | Input partial update |

---

### Ma trận phụ thuộc

```text
PermissionsController
        │
        ▼
IPermissionAppService ◁·· PermissionAppService
                              │
                              ▼
                     IPermissionRepository
                              │
                              ▼
                     PermissionRepository
                              │
                              ▼
                     PermissionsDbContext ──▶ Permission
                              ▲
                       DatabaseBootstrap

PermissionSeedService ──▶ IPermissionAppService.CreateAsync
                      ──▶ IPermissionRepository.CodeExistsAsync
                      ──▶ Shared.Auth.AppPermissions.DefaultCatalog()

RolesService / PositionsService ──HTTP+Internal Key──▶ GET /api/permissions*
```

---

## Các sơ đồ phân tích (UML & User Story)

### 1. Sơ đồ Trình tự — Sequence Diagram

#### 1.1 Tạo permission (Admin)

```mermaid
sequenceDiagram
    autonumber
    actor Admin
    participant GW as Gateway :5000
    participant C as PermissionsController
    participant S as PermissionAppService
    participant R as PermissionRepository
    participant DB as PermissionsDb

    Admin->>GW: POST /api/permissions + JWT Admin + DTO
    GW->>C: forward
    C->>S: CreateAsync(dto)
    S->>S: NormalizeCode (Trim + Upper, ≤ 100)
    alt Code/Description không hợp lệ
        S-->>C: error
        C-->>Admin: 400 Bad Request
    else Hợp lệ
        S->>R: CodeExistsAsync(code)
        alt Đã tồn tại
            S-->>C: "Mã permission đã tồn tại"
            C-->>Admin: 400
        else Chưa có
            S->>R: AddAsync(Permission)
            R->>DB: INSERT
            S-->>C: PermissionDto
            C-->>Admin: 201 Created
        end
    end
```

#### 1.2 Seed catalog khi khởi động

```mermaid
sequenceDiagram
    autonumber
    participant P as Program
    participant Seed as PermissionSeedService
    participant R as PermissionRepository
    participant S as PermissionAppService
    participant DB as PermissionsDb

    P->>P: InitializePermissionsDatabaseAsync
    P->>Seed: SeedDefaultPermissionsAsync(services)
    loop mỗi (code, description) trong DefaultCatalog() — 64 mã
        Seed->>R: CodeExistsAsync(code)
        alt Đã có
            Seed->>Seed: skip (giữ Description cũ)
        else Thiếu
            Seed->>S: CreateAsync(CreatePermissionDto)
            S->>R: AddAsync
            R->>DB: INSERT
            Seed->>Seed: created++
        end
    end
    Seed-->>P: log số permission seed mới
```

#### 1.3 RolesService validate PermissionId

```mermaid
sequenceDiagram
    autonumber
    participant Roles as RolesService
    participant Perm as PermissionsService :5008
    participant C as PermissionsController
    participant S as PermissionAppService
    participant DB as PermissionsDb

    Roles->>Perm: GET /api/permissions/{id}<br/>+ X-Internal-Service-Key
    Perm->>C: GetById
    C->>S: GetByIdAsync(id)
    S->>DB: SELECT
    alt Tìm thấy
        S-->>Roles: 200 PermissionDto
        Note over Roles: Gán RolePermission.PermissionId
    else Không có
        S-->>Roles: 404
        Note over Roles: Từ chối gán quyền mồ côi
    end
```

---

### 2. Sơ đồ Hoạt động — Activity Diagram

#### 2.1 Tạo / cập nhật / xóa

```mermaid
flowchart TD
    A([Create / Update / Delete]) --> B{JWT + Role Admin?}
    B -->|Không| Z0([401 / 403])
    B -->|Có| C{Loại thao tác?}

    C -->|Create| D[NormalizeCode + Description bắt buộc]
    D --> E{Code unique?}
    E -->|Không| Z1([400])
    E -->|Có| F[New Guid + CreatedAt + AddAsync]
    F --> G([201])

    C -->|Update| H[Load by Id]
    H --> I{Tồn tại?}
    I -->|Không| Z2([400])
    I -->|Có| J{Code / Description null?}
    J -->|null| K[Giữ nguyên field]
    J -->|có giá trị| L[Validate + gán]
    K --> M[UpdatedAt = UtcNow + UpdateAsync]
    L --> M
    M --> N([200])

    C -->|Delete| O[Hard delete trong PermissionsDb]
    O --> P{Xóa được?}
    P -->|Không| Z3([400])
    P -->|Có| Q([204])
    Note1[Không cascade Roles/Positions<br/>có thể còn Guid mồ côi]
    O -.-> Note1
```

#### 2.2 Import upsert theo Code

```mermaid
flowchart TD
    A([POST /import Admin]) --> B{File hợp lệ ≤ 10 MB?}
    B -->|Không| Z0([400])
    B -->|Có| C[TabularIO.Read từng dòng]
    C --> D{Code + Description bắt buộc?}
    D -->|Thiếu| E[Ghi ImportRowError]
    D -->|Đủ| F[NormalizeCode]
    F --> G{normalized hợp lệ?}
    G -->|Không| E
    G -->|Có| H{GetByCode?}
    H -->|null| I[CreateAsync → created++]
    H -->|có| J[UpdateAsync → updated++]
    I --> K{Còn dòng?}
    J --> K
    E --> K
    K -->|Có| C
    K -->|Hết| L([200 ImportResult])
```

---

### 3. Sơ đồ Trạng thái — State Machine Diagram

`Permission` không có enum Status — vòng đời dựa trên **tồn tại trong catalog** và **cách tham chiếu bởi IAM**.

```mermaid
stateDiagram-v2
    [*] --> Absent: Catalog trống / mã chưa seed

    Absent --> Present: Seed CreateAsync\nhoặc Admin POST / Create\nhoặc Import Create
    Present --> Present: Update (đổi Code / Description)\nImport Update cùng Code
    Present --> Deleted: Admin DELETE hard delete
    Deleted --> [*]

    state Present {
        [*] --> Fresh: vừa tạo, UpdatedAt = null
        Fresh --> Modified: Update / Import ghi đè Description
        Modified --> Modified: sửa tiếp
    }

    note right of Present
      Id Guid được Roles / Positions
      tham chiếu logic (không FK SQL).
      Xóa catalog không cascade —
      bên kia có thể giữ Guid mồ côi.
    end note
```

Vòng đời **mã chuẩn** trong hệ thống IAM:

```mermaid
stateDiagram-v2
    [*] --> InSharedCatalog: AppPermissions.DefaultCatalog
    InSharedCatalog --> InPermissionsDb: Seed / Import / Create
    InPermissionsDb --> AssignedToRole: RolesService gán RolePermission
    InPermissionsDb --> AssignedToPosition: PositionsService gán PositionPermission
    AssignedToRole --> InJwtClaim: AuthService nhúng claim permission lúc login
    AssignedToPosition --> InJwtClaim
    InJwtClaim --> [*]
```

| Trạng thái | Ý nghĩa |
|------------|---------|
| **Absent** | Chưa có trong `PermissionsDb` |
| **Present / Fresh** | Có trong catalog, chưa sửa sau tạo |
| **Present / Modified** | Đã `Update` / import ghi đè |
| **Deleted** | Hard delete — Roles/Positions không tự xóa tham chiếu |
| **InJwtClaim** | Quyền thực sự có hiệu lực khi user login (ngoài service này) |

---

### 4. Sơ đồ Triển khai — Deployment Diagram

```mermaid
flowchart TB
    subgraph ClientNode["Nút Client"]
        Browser["Web / SPA — quản trị quyền"]
    end

    subgraph EdgeNode["Nút Edge"]
        GW["Gateway YARP :5000<br/>/api/permissions/**"]
    end

    subgraph AppNodes["Nút Application"]
        Perm["«artifact» PermissionsService.dll<br/>Kestrel :5008"]
        Roles["«artifact» RolesService"]
        Pos["«artifact» PositionsService"]
        Auth["«artifact» AuthService"]
    end

    subgraph DataNodes["Nút Data"]
        PDb[("SQL Server<br/>PermissionsDb<br/>Table: Permissions<br/>UNIQUE Code")]
    end

    Browser -->|"JWT Bearer"| GW
    GW -->|"permissions-cluster"| Perm
    Roles -->|"HTTP + Internal Key"| Perm
    Pos -->|"HTTP + Internal Key"| Perm
    Perm -->|"EF Core"| PDb
    Auth -.->|"đọc claim qua Roles/Positions<br/>không gọi trực tiếp Permissions"| Roles
```

| Node | Cổng / tài nguyên |
|------|-------------------|
| Gateway | `:5000` |
| PermissionsService | `:5008` |
| PermissionsDb | SQL — unique index `Code` |

Không Redis, không RabbitMQ, không HTTP outbound từ PermissionsService.

---

### 5. Sơ đồ Thành phần — Component Diagram

```mermaid
flowchart TB
    subgraph Ext["External"]
        FE[Frontend]
        GW[Gateway]
        Roles[RolesService]
        Pos[PositionsService]
        SQL[(PermissionsDb)]
        SharedAuth["Shared.Auth<br/>AppPermissions / AppRoles"]
    end

    subgraph PermissionsService["«component» PermissionsService"]
        API["«component» API<br/>PermissionsController"]
        App["«component» Application<br/>PermissionAppService"]
        Seed["«component» Bootstrap<br/>PermissionSeedService"]
        Dal["«component» Persistence<br/>PermissionRepository<br/>PermissionsDbContext"]
        Dom["«component» Domain / Contracts<br/>Permission + DTOs"]
    end

    subgraph SharedComp["«component» Shared"]
        Jwt[JWT / Internal Key]
        Common[ImportExport / Pagination / Search]
    end

    FE --> GW --> API
    Roles -->|"Internal Key"| API
    Pos -->|"Internal Key"| API
    API --> App
    API -.-> Jwt
    Seed --> App
    Seed --> Dal
    Seed -.-> SharedAuth
    App --> Dal --> SQL
    App -.-> Common
    App -.-> Dom
    Dal --> Dom
```

| Thành phần | Trách nhiệm |
|------------|-------------|
| **API** | HTTP catalog; Admin ghi; All / Internal Key đọc |
| **Application** | Normalize Code, unique, partial update, import upsert |
| **Bootstrap** | Seed 64 permission mặc định idempotent |
| **Persistence** | Unique Code, OrderBy Code, Approximate search |
| **Domain / Contracts** | Entity phẳng + 3 DTO record |

---

### 6. Sơ đồ Đối tượng — Object Diagram

Snapshot sau seed: mã `STUDENT.VIEW` vừa được tạo và RolesService chuẩn bị gán.

```mermaid
classDiagram
    direction LR

    class catalogEntry {
        <<object : tuple from DefaultCatalog>>
        code = "STUDENT.VIEW"
        description = "Xem học viên"
    }

    class perm1 {
        <<object : Permission>>
        Id = 3f2a...
        Code = "STUDENT.VIEW"
        Description = "Xem học viên"
        CreatedAt = 2026-07-25T13:00:00Z
        UpdatedAt = null
    }

    class dto1 {
        <<object : PermissionDto>>
        Id = 3f2a...
        Code = "STUDENT.VIEW"
        Description = "Xem học viên"
    }

    class rolePerm {
        <<object : RolePermission logic — RolesService>>
        RoleId = ...
        PermissionId = 3f2a...
    }

    catalogEntry --> perm1 : Seed CreateAsync
    perm1 --> dto1 : ToDto
    dto1 ..> rolePerm : Id tham chiếu logic
```

| Object | Điểm nổi bật |
|--------|---------------|
| `perm1` | Code đã Upper; `UpdatedAt = null` (Fresh) |
| `dto1` | Ánh xạ 1-1, không enrich thêm |
| `rolePerm` | Nằm ở RolesService — PermissionsService không biết quan hệ này |

---

### 7. Sơ đồ Use Case — Use Case Diagram

**Hệ thống:** PermissionsService (catalog mã quyền `RESOURCE.ACTION`)  
**Actors chính:** Admin IAM, Người dùng đã đăng nhập.  
**Actors phụ (supporting):** RolesService, PositionsService.

### 7.1 Sơ đồ tổng quan

```mermaid
flowchart TB
    subgraph Actors["Actors"]
        Admin(["«actor»<br/>Admin IAM"])
        User(["«actor»<br/>Người dùng đã login"])
        Roles(["«actor»<br/>RolesService"])
        Positions(["«actor»<br/>PositionsService"])
    end

    subgraph System["«system» PermissionsService"]
        UC01(["UC-01 Liệt kê toàn bộ catalog"])
        UC02(["UC-02 Liệt kê phân trang / tìm kiếm"])
        UC03(["UC-03 Xem permission theo Id"])
        UC04(["UC-04 Xem permission theo Code"])
        UC05(["UC-05 Tạo permission"])
        UC06(["UC-06 Cập nhật permission"])
        UC07(["UC-07 Xóa permission"])
        UC08(["UC-08 Export CSV/XLSX"])
        UC09(["UC-09 Tải template import"])
        UC10(["UC-10 Import upsert permission"])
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

    Roles --> UC01
    Roles --> UC03
    Positions --> UC01
    Positions --> UC03

    UC05 -.->|«include» NormalizeCode| UC05
    UC06 -.->|«include» NormalizeCode + unique| UC06
    UC04 -.->|«include» NormalizeCode| UC04
    UC10 -.->|«include»| UC05
    UC10 -.->|«include»| UC06
```

> Mermaid không có kiểu `usecaseDiagram` chuẩn UML; sơ đồ trên dùng flowchart với stereotype «actor» / «system» / quan hệ `include` / `extend`.

### 7.2 Sơ đồ theo gói chức năng

```mermaid
flowchart LR
    Admin(["Admin"])
    User(["User đã login"])
    Roles(["RolesService"])
    Positions(["PositionsService"])

    subgraph Browse["Gói: Tra cứu catalog"]
        B1([List toàn bộ])
        B2([Paged / tìm q])
        B3([Xem theo Id])
        B4([Xem theo Code])
    end

    subgraph Manage["Gói: Quản trị mã quyền"]
        M1([Tạo Code + Description])
        M2([Sửa Code / Description])
        M3([Xóa khỏi catalog])
        M4([Chuẩn hóa uppercase ≤ 100])
    end

    subgraph DataOps["Gói: Dữ liệu"]
        D1([Export])
        D2([Import template])
        D3([Import upsert theo Code])
    end

    User --> Browse
    Admin --> Browse
    Admin --> Manage
    Admin --> DataOps
    Roles --> B1
    Roles --> B3
    Positions --> B1
    Positions --> B3
    Manage --> M4
```

### 7.3 Actors

| Actor | Loại | Mô tả |
|-------|------|--------|
| **Admin IAM** | Primary | Role `Admin`; CRUD catalog, import/export |
| **Người dùng đã login** | Primary | `AppRoles.All`; xem list/paged/get — UI IAM chọn quyền khi gán Role/Position |
| **RolesService** | Supporting | Đọc catalog (`GET /`, `GET /{id}`) qua Internal Key để `ValidateIdsAsync` / enrich khi gán `RolePermissions` |
| **PositionsService** | Supporting | Tương tự Roles — validate/enrich `PositionPermissions` |
| **Gateway / Auth** *(ngầm)* | Supporting | JWT edge; tiền điều kiện mọi UC API (trừ `/health`) |

### 7.4 Danh sách Use Case

| ID | Use Case | Actor chính | Include / Extend | API |
|----|----------|-------------|------------------|-----|
| UC-01 | Liệt kê toàn bộ catalog | Người dùng, Admin, Roles, Positions | — | `GET /api/permissions` |
| UC-02 | Liệt kê phân trang / tìm kiếm | Người dùng, Admin | query `q` trên Code/Description | `GET /api/permissions/paged` |
| UC-03 | Xem theo Id | Người dùng, Admin, Roles, Positions | dùng validate từng Guid | `GET /api/permissions/{id}` |
| UC-04 | Xem theo Code | Người dùng, Admin | include → `NormalizeCode` | `GET /api/permissions/by-code/{code}` |
| UC-05 | Tạo permission | Admin | include → normalize + unique + Description bắt buộc | `POST /api/permissions` |
| UC-06 | Cập nhật permission | Admin | partial; include → unique Code khi đổi | `PUT /api/permissions/{id}` |
| UC-07 | Xóa permission | Admin | hard delete; **không** cascade Roles/Positions | `DELETE /api/permissions/{id}` |
| UC-08 | Export CSV/XLSX | Admin | headers `Code`, `Description` | `GET /api/permissions/export` |
| UC-09 | Tải template import | Admin | — | `GET /api/permissions/import-template` |
| UC-10 | Import upsert | Admin | include UC-05 hoặc UC-06 theo Code | `POST /api/permissions/import` |
| UC-11 | Health check | Hệ thống / Ops | kiểm tra kết nối `PermissionsDb` | `GET /health` |

### 7.5 Quan hệ Include / Extend

| Quan hệ | Từ → Đến | Ý nghĩa |
|---------|----------|---------|
| «include» | UC-04, UC-05, UC-06, UC-10 → NormalizeCode | `Trim` → `ToUpperInvariant`; độ dài ≤ 100 |
| «include» | UC-05 → Validate Description | Không rỗng; Code unique |
| «include» | UC-06 → Unique Code | Đổi Code → `CodeExistsAsync` exclude chính nó |
| «include» | UC-10 → UC-05 hoặc UC-06 | Upsert theo Code đã normalize |
| «extend» | *(không có built-in guard)* | Mọi mã trong catalog đều xóa được — khác Roles built-in |

### 7.6 Ràng buộc nghiệp vụ gắn Use Case

```text
«precondition» mọi UC API (trừ /health)
  └─ JWT hợp lệ HOẶC X-Internal-Service-Key (→ role Admin)

UC-01…UC-04 Đọc
  └─ Authorize AppRoles.All (mọi user đã login + consumer Internal Key)

UC-05 Create
  ├─ Code hợp lệ (normalize) + unique
  ├─ Description không rỗng
  └─ Id = NewGuid(), CreatedAt = UtcNow

UC-06 Update
  ├─ Partial: null field = giữ nguyên
  ├─ Description đổi → không được khoảng trắng thuần
  └─ UpdatedAt = UtcNow

UC-07 Delete
  └─ Hard delete trong PermissionsDb
     (Roles/Positions có thể giữ Guid mồ côi — không cascade)

UC-08 / UC-09 / UC-10
  └─ Role Admin; import max 10 MB; format .csv / .xlsx
     Headers: Code, Description (cả hai bắt buộc khi import)

Seed (khởi động, không qua API)
  └─ AppPermissions.DefaultCatalog() — 64 mã; CodeExists → skip (idempotent)
```

---

### 8. User Story Mapping

**Persona:** Admin (IAM), Developer / Ops (seed), RolesService / PositionsService (consumer nội bộ), User đã login (đọc catalog).

```text
EPIC: Catalog quyền hệ thống (PermissionsService)
│
├─ ACTIVITY: Duyệt catalog
│   ├─ US-01  User đã login xem toàn bộ danh sách permission.
│   ├─ US-02  Tìm kiếm / phân trang theo Code hoặc Description.
│   ├─ US-03  Tra cứu theo Id hoặc theo mã RESOURCE.ACTION.
│   └─ US-04  Roles/Positions đọc catalog qua Internal Key để validate Id.
│
├─ ACTIVITY: Quản trị mã quyền
│   ├─ US-05  Admin thêm permission mới (Code unique).
│   ├─ US-06  Admin sửa Code / Description (partial update).
│   ├─ US-07  Admin xóa permission khỏi catalog.
│   └─ US-08  Admin import/export CSV/XLSX (upsert theo Code).
│
├─ ACTIVITY: Khởi tạo hệ thống
│   ├─ US-09  Khi start, tự seed 64 permission mặc định nếu thiếu.
│   └─ US-10  Chạy lại seed không ghi đè Description đã sửa tay.
│
└─ ACTIVITY: Toàn vẹn IAM
    ├─ US-11  Code luôn uppercase, ≤ 100; Description không rỗng.
    └─ US-12  Chỉ Admin được ghi; mọi role đã login được đọc.
```

#### MoSCoW

| ID | Story | Priority | Endpoint / cơ chế |
|----|-------|----------|-------------------|
| US-01 | List catalog | Must | `GET /api/permissions` |
| US-02 | Paged + search | Should | `GET /paged?q=` |
| US-03 | Get by id/code | Must | `GET /{id}`, `GET /by-code/{code}` |
| US-04 | Internal validate | Must | JWT / Internal Key |
| US-05 | Create | Must | `POST /` Admin |
| US-06 | Partial update | Must | `PUT /{id}` |
| US-07 | Delete | Must | `DELETE /{id}` |
| US-08 | Import / Export | Should | `/export`, `/import` |
| US-09 | Seed 64 mã | Must | `PermissionSeedService` |
| US-10 | Seed idempotent | Must | `CodeExists` skip |
| US-11 | Validate Code | Must | `NormalizeCode` |
| US-12 | Phân quyền API | Must | `AppRoles.Admin` / `All` |

Chưa đáp ứng (backlog): soft delete; cascade / sync khi xóa sang Roles/Positions; versioning catalog; nhóm permission theo Resource.

#### Story → Component

```mermaid
flowchart LR
    subgraph Stories
        US05[US-05 Create]
        US09[US-09 Seed]
        US08[US-08 Import]
        US04[US-04 Internal đọc]
    end
    subgraph Components
        C[PermissionsController]
        S[PermissionAppService]
        Seed[PermissionSeedService]
        R[PermissionRepository]
    end

    US05 --> C --> S --> R
    US09 --> Seed --> S
    US09 --> Seed --> R
    US08 --> C --> S
    US04 --> C --> S --> R
```

---

## Nguyên lý hoạt động

### 1. Khởi động service

```
EnvLoader.Load()
      │
      ├─ SQL_*, JWT_*, INTERNAL_SERVICE_KEY
      ▼
WebApplicationBuilder
      ├─ AddControllers + JSON camelCase
      ├─ AddSharedJwtAuthentication (JWT / Internal Key)
      ├─ AddFrontendCors
      ├─ AddPermissionsDatabase → PermissionsDbContext → PermissionsDb
      ├─ AddScoped<IPermissionRepository, PermissionRepository>
      └─ AddScoped<IPermissionAppService, PermissionAppService>
      ▼
InitializePermissionsDatabaseAsync()  → EnsureCreated (retry)
PermissionSeedService.SeedDefaultPermissionsAsync()
      └─ AppPermissions.DefaultCatalog() → tạo từng Code còn thiếu
      ▼
CORS → Authentication → Authorization → Controllers
GET /health  → CanConnectAsync(PermissionsDb)
```

Nên chạy sớm trong `start.sh` để Roles/Positions seed gán quyền khi catalog đã sẵn.

### 2. Phân quyền API

| Hành động | Role |
|-----------|------|
| List / paged / get by id\|code | `AppRoles.All` (đã login) |
| Create / Update / Delete | Admin |
| Export / Import / Template | Admin |

RolesService / PositionsService gọi đọc với **Internal Service Key** (không cần JWT user).

### 3. Mô hình & chuẩn mã

```
PermissionsDb.Permissions
      ├─ Id (Guid)
      ├─ Code (unique, uppercase, max 100)   ← RESOURCE.ACTION
      ├─ Description (max 255)
      └─ CreatedAt / UpdatedAt
```

Chuẩn mã (`Shared.Auth.AppPermissions`):

| Phần | Ví dụ |
|------|--------|
| Resource | `STUDENT`, `CLASS`, `USER`, `ROLE`, `PERMISSION`, `POSITION`, `DEPARTMENT`, `TYPE`, `CONTRACT`, `INSURANCE`, `CERTIFICATE`, `EXPERIENCE`, `RESEARCH`, `PROFILE`, `AUDIT`, `SESSION` |
| Action | `VIEW`, `CREATE`, `UPDATE`, `DELETE` |
| Code đầy đủ | `STUDENT.VIEW`, `CONTRACT.CREATE`, … |

Normalize khi ghi / tra cứu: `Trim` → `ToUpperInvariant`; độ dài ≤ 100.

PermissionsService **không** gán quyền cho user — chỉ catalog. Gán nằm ở:

```
Permission (catalog)
      │  PermissionId (Guid logic)
      ├─ RolesService.RolePermissions
      └─ PositionsService.PositionPermissions
              │
              └─ AuthService nhúng claim "permission" vào JWT lúc login
```

### 4. Seed mặc định

```
foreach (code, description) in AppPermissions.DefaultCatalog()
      ├─ CodeExists → skip
      └─ CreateAsync → +1 created

16 resources × 4 actions = 64 permission
Description mẫu: "Xem học viên", "Thêm hợp đồng", …
```

Idempotent: chạy lại chỉ bổ sung mã còn thiếu (không xóa / không ghi đè description đã sửa tay).

### 5. CRUD

```
POST /api/permissions  (Admin)
      ├─ Code hợp lệ + unique
      ├─ Description không rỗng
      └─ Id = NewGuid(), CreatedAt = UtcNow

PUT /api/permissions/{id}  (Admin)
      ├─ Partial: Code/Description null = giữ nguyên
      ├─ Code đổi → kiểm unique (exclude chính nó)
      └─ UpdatedAt = UtcNow

DELETE /api/permissions/{id}  (Admin)
      └─ Hard delete trong PermissionsDb
         (không cascade Roles/Positions — service kia giữ Guid mồ côi nếu không validate lại)
```

### 6. Đọc / tìm kiếm

```
GET /api/permissions              → OrderBy Code
GET /api/permissions/paged?q=     → Approximate(Code, Description)
GET /api/permissions/{id}
GET /api/permissions/by-code/{code}  → NormalizeCode rồi lookup
```

### 7. Import / Export

**Headers:** `Code`, `Description`

```
Import (Admin, ≤ 10 MB)
      ├─ bắt buộc cả hai cột
      ├─ Normalize Code
      ├─ đã có Code → UpdateAsync
      └─ chưa có    → CreateAsync

Export / Template → TabularIO xlsx|csv
```

### 8. Liên kết chéo IAM

```
RolesService / PositionsService
      │  HttpClient + X-Internal-Service-Key
      ▼
PermissionsService :5008
      GET api/permissions
      GET api/permissions/{id}
      → ValidateIdsAsync khi gán RolePermission / PositionPermission
```

Frontend quản trị quyền / gán role cũng gọi qua Gateway `/api/permissions`.

### 9. Phân loại lỗi

| Trường hợp | HTTP |
|------------|------|
| Chưa login / JWT invalid | `401` |
| Không phải Admin (ghi) | `403` |
| Không tìm thấy (get) | `404` |
| Code trùng / mô tả trống / mã không hợp lệ | `400` |
| File import sai / trống | `400` |
| Health DB lỗi | `503` |

---

## Chi tiết từng file & biến / trường

### `Program.cs`
| Bước | Việc |
|------|------|
| `EnvLoader.Load()` | Đọc `.env` |
| `AddPermissionsDatabase` | `PermissionsDb` |
| Seed sau EnsureCreated | `PermissionSeedService` |
| `/health` | `{ status, service, database }` |

### `Controllers/PermissionsController.cs`
| Action | Route | Việc |
|--------|-------|------|
| `GetAll` | `GET /` | List toàn catalog |
| `GetPaged` | `GET /paged` | Phân trang + `q` |
| `GetById` | `GET /{id}` | Chi tiết |
| `GetByCode` | `GET /by-code/{code}` | Theo mã chuẩn hóa |
| `Create` / `Update` / `Delete` | Admin | CRUD |
| `Export` / `Import` / `ImportTemplate` | Admin | Tabular |

### `Entities/Permission.cs`
| Field | Ý nghĩa |
|-------|---------|
| `Id` | Guid PK |
| `Code` | `RESOURCE.ACTION`, unique |
| `Description` | Mô tả hiển thị |
| `CreatedAt` / `UpdatedAt` | UTC |

### `Dto/PermissionDtos.cs`
| Record | Trường |
|--------|--------|
| `PermissionDto` | Id, Code, Description, timestamps |
| `CreatePermissionDto` | Code, Description (bắt buộc) |
| `UpdatePermissionDto` | Code?, Description? — null = không đổi |

### `Data/PermissionsDbContext.cs`
| Cấu hình | Việc |
|----------|------|
| Unique index `Code` | Tránh trùng mã |
| Code | max 100, non-Unicode |
| Description | max 255 |

### `Data/DatabaseBootstrap.cs`
`ServiceDatabase.Permissions` → `PermissionsDb`; `EnsureCreated`.

### `Repositories/PermissionRepository.cs`
| Method | Cơ chế |
|--------|--------|
| `GetAll` / `GetPaged` / `SearchAll` | OrderBy Code; search Approximate Code+Description |
| `GetById` / `GetByCode` / `CodeExists` | Lookup unique |
| `CountAsync` | Có trên interface (seed hiện dùng `CodeExists` từng mã) |
| `Add` / `Update` / `Delete` | EF SaveChanges |

### `Services/PermissionAppService.cs`
| Thành viên | Việc |
|------------|------|
| `ImportHeaders` | Code, Description |
| `NormalizeCode` | Upper + max 100 |
| `Create` / `Update` / `Delete` | Validate + persist |
| `ImportAsync` | Upsert theo Code |
| `ToDto` | Entity → DTO |

### `Services/PermissionSeedService.cs`
| Việc | Chi tiết |
|------|----------|
| Nguồn | `AppPermissions.DefaultCatalog()` trong Shared |
| Guard | Skip nếu `CodeExists` |
| Log | Số permission seed mới / lỗi từng mã |

### `Properties/launchSettings.json`
`applicationUrl`: `http://localhost:5008`.

Chi tiết kiến trúc chung: [`../README.md`](../README.md).
