# DepartmentsService

Phòng ban theo cấu trúc cây (Parent → Children). Port **5010** → **DepartmentsDb**. Gateway: `/api/departments`.

## Cấu trúc thư mục

```
DepartmentsService/
├── DepartmentsService.csproj
├── Program.cs
├── appsettings.json
├── README.md
├── Controllers/
│   └── DepartmentsController.cs    ← api/departments (+ tree, by-code, import/export)
├── Dto/
│   └── DepartmentDtos.cs           ← DepartmentDto, TreeNode, Create/Update
├── Entities/
│   └── Department.cs               ← cây ParentId + navigation Children
├── Data/
│   ├── DepartmentsDbContext.cs
│   └── DatabaseBootstrap.cs        ← DepartmentsDb, EnsureCreated
├── Repositories/
│   ├── IDepartmentRepository.cs
│   └── DepartmentRepository.cs     ← CRUD, search, CountChildren
├── Services/
│   ├── DepartmentAppService.cs     ← validate cây, cycle check, import multi-pass
│   └── DepartmentSeedService.cs    ← seed sơ đồ mẫu khi DB trống
└── Properties/
    └── launchSettings.json         ← Port 5010
```

## Luồng tổng

`Controller` → `DepartmentAppService` → `DepartmentRepository` → `DepartmentsDb`  
Không Messaging / Redis / RabbitMQ — service tự chứa.

---

## Phân tích Class Diagram

Ký hiệu visibility: `+` public · `-` private · `#` protected · «interface» / «record» / «static». `$` = static, `*` = extension method.

### Sơ đồ tổng quan (Mermaid)

```mermaid
classDiagram
    direction TB

    class DepartmentsController {
        -IDepartmentAppService _departments
        +GetAll() IActionResult
        +GetPaged(int, int, string?) ActionResult
        +Export(string, string?) IActionResult
        +ImportTemplate(string) IActionResult
        +Import(IFormFile, string?) ActionResult
        +GetTree() IActionResult
        +GetById(Guid) IActionResult
        +GetByCode(string) IActionResult
        +Create(CreateDepartmentDto) IActionResult
        +Update(Guid, UpdateDepartmentDto) IActionResult
        +Delete(Guid) IActionResult
        -ResolveFormat(string, string?) TabularFormat$
    }

    class IDepartmentAppService {
        <<interface>>
        +GetAllAsync()
        +GetPagedAsync(PagedQuery)
        +GetTreeAsync()
        +GetByIdAsync(Guid)
        +GetByCodeAsync(string)
        +CreateAsync(CreateDepartmentDto)
        +UpdateAsync(Guid, UpdateDepartmentDto)
        +DeleteAsync(Guid)
        +ExportAsync(string?, TabularFormat)
        +GetImportTemplateAsync(TabularFormat)
        +ImportAsync(Stream, TabularFormat)
    }

    class DepartmentAppService {
        +ImportHeaders string[]$
        -IDepartmentRepository _departments
        -WouldCreateCycle(List, Guid, Guid)$
        -BuildTree(List, Guid?)$
        -ToDto(Department, List)$
        -NormalizeCode(string?)$
        -NormalizeOptional(string?, int)$
    }

    class DepartmentSeedService {
        <<static>>
        +SeedDefaultDepartmentsAsync(IServiceProvider)$
    }

    class IDepartmentRepository {
        <<interface>>
        +GetPagedAsync(int, int, string?)
        +SearchAllAsync(string?)
        +GetAllAsync()
        +GetByIdAsync(Guid)
        +GetByCodeAsync(string)
        +CodeExistsAsync(string, Guid?)
        +ExistsAsync(Guid)
        +CountChildrenAsync(Guid)
        +AddAsync(Department)
        +UpdateAsync(Department)
        +DeleteAsync(Guid)
        +CountAsync()
    }

    class DepartmentRepository {
        -DepartmentsDbContext _db
        -ApplySearch(IQueryable, string?)$
    }

    class Department {
        +Guid Id
        +string Code
        +string Name
        +Guid? ParentId
        +string? Phone
        +string? Location
        +DateTime CreatedAt
        +DateTime? UpdatedAt
        +Department? Parent
        +ICollection~Department~ Children
    }

    class DepartmentsDbContext {
        +DbSet~Department~ Departments
        #OnModelCreating(ModelBuilder)
    }

    class DatabaseBootstrap {
        <<static>>
        +ServiceDatabase Database$
        +AddDepartmentsDatabase()*
        +InitializeDepartmentsDatabaseAsync()*
    }

    class DepartmentDto {
        <<record>>
        +Guid Id
        +string Code
        +Guid? ParentId
        +string? ParentName
        +int ChildCount
    }
    class DepartmentTreeNodeDto {
        <<record>>
        +Guid Id
        +string Code
        +List~DepartmentTreeNodeDto~ Children
    }
    class CreateDepartmentDto {
        <<record>>
        +string Code
        +string Name
        +Guid? ParentId
    }
    class UpdateDepartmentDto {
        <<record>>
        +string? Code
        +string? Name
        +Guid? ParentId
        +bool UpdateParent
    }

    DepartmentsController --> IDepartmentAppService : dependency
    IDepartmentAppService <|.. DepartmentAppService : realization
    DepartmentAppService --> IDepartmentRepository : uses
    DepartmentAppService ..> Department : creates
    DepartmentAppService ..> DepartmentDto : maps
    DepartmentAppService ..> DepartmentTreeNodeDto : builds
    DepartmentSeedService --> IDepartmentAppService : CreateAsync seed
    DepartmentSeedService --> IDepartmentRepository : CountAsync
    IDepartmentRepository <|.. DepartmentRepository : realization
    DepartmentRepository --> DepartmentsDbContext : uses
    DepartmentsDbContext "1" --> "*" Department : manages
    Department "0..1" o-- "*" Department : Parent / Children\n(FK Restrict)
    DatabaseBootstrap ..> DepartmentsDbContext : configures
    DepartmentsController ..> CreateDepartmentDto : receives
    DepartmentsController ..> DepartmentTreeNodeDto : returns
```

### Quan hệ tổng hợp

| Quan hệ (UML) | Từ → Đến | Ý nghĩa |
|---------------|----------|---------|
| **Dependency** | `DepartmentsController` → `IDepartmentAppService` | Ủy thác CRUD / tree / import |
| **Realization** | `DepartmentAppService` → `IDepartmentAppService` | Application + cycle check |
| **Realization** | `DepartmentRepository` → `IDepartmentRepository` | Persist |
| **Association (self)** | `Department` ↔ `Department` | Parent 0..1 — Children *; FK **Restrict** |
| **Dependency** | `DepartmentSeedService` → AppService + Repository | Seed khi DB trống |
| **Dependency (DTO)** | Controller/Service ↔ DTO | Flat list / tree / create / partial update |
| **Uses (Shared)** | Controller → `AppRoles` / `TabularIO` / `PagedQuery` | Role, import-export, phân trang |
| **Generalization** | Controller → `ControllerBase`; DbContext → `DbContext` | ASP.NET / EF |

---

### 1. `DepartmentsController` — Presentation

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `DepartmentsController` |
| **Namespace** | `DepartmentsService.Controllers` |
| **Stereotype** | `[ApiController]`, `[Route("api/[controller]")]`, `[Authorize]` |

**Thuộc tính**

| Visibility | Tên | Kiểu |
|------------|-----|------|
| `-` private readonly | `_departments` | `IDepartmentAppService` |

**Phương thức**

| Visibility | Signature | Role | Vai trò |
|------------|-----------|------|---------|
| `+` | `GetAll()` | All | List phẳng + ChildCount |
| `+` | `GetPaged(page, pageSize, q)` | All | Phân trang + search |
| `+` | `GetTree()` | All | Cây nested Children |
| `+` | `GetById(Guid)` / `GetByCode(string)` | All | Chi tiết |
| `+` | `Create` / `Update` / `Delete` | Admin | CRUD cây |
| `+` | `Export` / `ImportTemplate` / `Import` | Admin | Tabular |
| `-` static | `ResolveFormat(fileName, format?)` | — | Query hoặc đuôi file |

**Mối quan hệ**: Dependency → `IDepartmentAppService` + DTO + Shared. Không ownership theo user.

---

### 2. `IDepartmentAppService` / `DepartmentAppService` — Application

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `IDepartmentAppService`, `DepartmentAppService` |
| **Namespace** | `DepartmentsService.Services` |

**Thuộc tính**

| Visibility | Tên | Kiểu | Ghi chú |
|------------|-----|------|---------|
| `+` static readonly | `ImportHeaders` | `string[]` | Code, Name, Description, ParentCode |
| `-` private readonly | `_departments` | `IDepartmentRepository` | Persist |

**Phương thức public**

| Visibility | Signature | Kết quả |
|------------|-----------|---------|
| `+` | `GetAllAsync` / `GetPagedAsync` | List/DTO + enrich ParentName, ChildCount |
| `+` | `GetTreeAsync()` | `List<DepartmentTreeNodeDto>` đệ quy |
| `+` | `GetByIdAsync` / `GetByCodeAsync` | `(DepartmentDto?, Error?)` |
| `+` | `CreateAsync` / `UpdateAsync` / `DeleteAsync` | Validate cây; Delete chặn nếu còn con |
| `+` | `ExportAsync` / `GetImportTemplateAsync` / `ImportAsync` | Import **multi-pass** theo ParentCode |

**Phương thức private static**

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `-` | `WouldCreateCycle(all, nodeId, newParentId)` | Đi ngược parent chain |
| `-` | `BuildTree(all, parentId)` | Đệ quy OrderBy Name |
| `-` | `ToDto(d, all)` | ParentName + ChildCount |
| `-` | `NormalizeCode` | Trim → Upper → space→`_`, max 50 |
| `-` | `NormalizeOptional(value, maxLen)` | Trim / cắt Phone≤20, Location≤255 |

**Mối quan hệ**: Realization; Uses Repository; Creates `Department`; Builds tree DTO.

---

### 3. `DepartmentSeedService` — Bootstrap seed

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `DepartmentSeedService` «static» |
| **Namespace** | `DepartmentsService.Services` |

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `+` static | `SeedDefaultDepartmentsAsync(IServiceProvider)` | Nếu `Count==0` → HQ → ACADEMIC/HR/SALES → ENGLISH/JLPT |

**Mối quan hệ**: Dependency → `IDepartmentRepository.CountAsync` + `IDepartmentAppService.CreateAsync`. Gọi từ `Program.cs` sau EnsureCreated.

---

### 4. `Department` — Entity (self-referencing tree)

| Visibility | Tên | Kiểu | Ghi chú |
|------------|-----|------|---------|
| `+` | `Id` | `Guid` | PK |
| `+` | `Code` | `string` | unique, max 50, non-unicode |
| `+` | `Name` | `string` | max 150 |
| `+` | `ParentId` | `Guid?` | null = gốc |
| `+` | `Phone` / `Location` | `string?` | max 20 / 255 |
| `+` | `CreatedAt` / `UpdatedAt` | `DateTime` / `DateTime?` | UTC |
| `+` | `Parent` | `Department?` | Navigation |
| `+` | `Children` | `ICollection<Department>` | Navigation |

**FK**: `OnDelete Restrict` — không cascade; xóa phải không còn con.

---

### 5. `IDepartmentRepository` / `DepartmentRepository`

| Visibility | Thành viên | Vai trò |
|------------|------------|---------|
| `-` | `_db : DepartmentsDbContext` | EF |
| `+` | `GetPaged` / `SearchAll` / `GetAll` | Search Approximate Code/Name/Phone/Location |
| `+` | `GetById` / `GetByCode` / `CodeExists` / `Exists` | Lookup |
| `+` | `CountChildrenAsync` / `CountAsync` | Chặn xóa / seed guard |
| `+` | `AddAsync` / `UpdateAsync` / `DeleteAsync` | CUD |
| `-` static | `ApplySearch` | Shared.Search |

---

### 6. `DepartmentsDbContext` / `DatabaseBootstrap`

| Class | Members | Quan hệ |
|-------|---------|---------|
| `DepartmentsDbContext` | `+ Departments`; `# OnModelCreating` (unique Code, index ParentId, Restrict) | Manages tree |
| `DatabaseBootstrap` «static» | `+ Database`; `+ AddDepartmentsDatabase`; `+ Initialize…` | → `DepartmentsDb` |

---

### 7. DTO layer

| Class Name | Stereotype | Attributes chính | Quan hệ |
|------------|------------|------------------|---------|
| `DepartmentDto` | «record» | Id, Code, Name, ParentId, **ParentName**, Phone, Location, timestamps, **ChildCount** | Output list/detail |
| `DepartmentTreeNodeDto` | «record» | + `Children[]` đệ quy | Output tree (composition) |
| `CreateDepartmentDto` | «record» | Code, Name, ParentId?, Phone?, Location? | Input create |
| `UpdateDepartmentDto` | «record» | Code?, Name?, ParentId?, **UpdateParent**, Phone?, Location? | Partial update; null = giữ nguyên |

---

### Ma trận phụ thuộc (tóm tắt)

```
┌──────────────────────┐
│ DepartmentsController│
└──────────┬───────────┘
           │ «dependency»
           ▼
┌──────────────────────┐     DepartmentSeedService
│ IDepartmentAppService│◁···· DepartmentAppService ◄── Seed (startup)
└──────────────────────┘              │
                                      ▼
                           IDepartmentRepository
                                      │
                                      ▼
                           DepartmentRepository
                                      │
                                      ▼
                           DepartmentsDbContext
                                      │
                    Department (Parent ── Restrict ── Children)
```

---

## Các sơ đồ phân tích (UML & User Story)

### 1. Sơ đồ Trình tự — Sequence Diagram

#### 1.1 Cập nhật parent (cycle check)

```mermaid
sequenceDiagram
    autonumber
    actor Admin
    participant GW as Gateway :5000
    participant C as DepartmentsController
    participant S as DepartmentAppService
    participant R as DepartmentRepository
    participant DB as DepartmentsDb

    Admin->>GW: PUT /api/departments/{id} { parentId, updateParent:true }
    GW->>C: forward (Admin)
    C->>S: UpdateAsync(id, dto)
    S->>R: GetByIdAsync(id)
    alt Không tìm thấy
        S-->>Admin: 400
    else UpdateParent
        alt ParentId == id
            S-->>Admin: 400 self-parent
        else
            S->>R: ExistsAsync(parentId)
            S->>R: GetAllAsync()
            S->>S: WouldCreateCycle(all, id, parentId)?
            alt Cycle
                S-->>Admin: 400 vòng lặp cây
            else OK
                S->>R: UpdateAsync
                R->>DB: UPDATE ParentId
                S-->>Admin: 200 DepartmentDto
            end
        end
    end
```

#### 1.2 Đọc sơ đồ cây (`GET /tree`)

```mermaid
sequenceDiagram
    autonumber
    actor Client
    participant C as DepartmentsController
    participant S as DepartmentAppService
    participant R as DepartmentRepository

    Client->>C: GET /api/departments/tree
    C->>S: GetTreeAsync()
    S->>R: GetAllAsync()
    R-->>S: List Department (flat)
    S->>S: BuildTree(all, parentId: null) đệ quy
    S-->>Client: 200 List DepartmentTreeNodeDto
```

#### 1.3 Import multi-pass

```mermaid
sequenceDiagram
    autonumber
    actor Admin
    participant C as DepartmentsController
    participant S as DepartmentAppService
    participant R as DepartmentRepository

    Admin->>C: POST import file
    C->>S: ImportAsync(stream, format)
    S->>S: Parse rows → pending[]
    S->>R: GetAllAsync → knownCodes
    loop while pending && progress
        loop mỗi item pending
            alt ParentCode chưa known
                S->>S: nextPass.Add
            else Parent sẵn sàng
                S->>R: GetByCode / CreateAsync hoặc UpdateAsync
                S->>S: knownCodes.Add(Code)
            end
        end
    end
    opt !progress còn pending
        S->>S: errors (parent thiếu / cycle)
    end
    S-->>Admin: 200 ImportResult
```

---

### 2. Sơ đồ Hoạt động — Activity Diagram

#### 2.1 Xóa phòng ban

```mermaid
flowchart TD
    A([DELETE /{id}]) --> B{Role Admin?}
    B -->|Không| Z0([403])
    B -->|Có| C[GetById]
    C --> D{Tồn tại?}
    D -->|Không| Z1([400])
    D -->|Có| E{CountChildren > 0?}
    E -->|Có| Z2([400 còn phòng con])
    E -->|Không| F[DeleteAsync hard]
    F --> G([204 NoContent])
```

#### 2.2 Create phòng ban

```mermaid
flowchart TD
    A([POST Create]) --> B[NormalizeCode Upper + space→_]
    B --> C{Code hợp lệ + unique?<br/>Name không rỗng?}
    C -->|Fail| Z([400])
    C -->|OK| D{ParentId có?}
    D -->|Có| E{Parent Exists?}
    E -->|Không| Z
    E -->|Có| F[AddAsync]
    D -->|Không = gốc| F
    F --> G[ToDto + ParentName/ChildCount]
    G --> H([201 Created])
```

---

### 3. Sơ đồ Trạng thái — State Machine Diagram (vị trí trên cây)

Không có cột Status — trạng thái **cấu trúc** theo `ParentId` và quan hệ con.

```mermaid
stateDiagram-v2
    [*] --> Creating: CreateAsync

    Creating --> Root: ParentId = null
    Creating --> Child: ParentId = parent hợp lệ
    Creating --> [*]: Validate fail

    Root --> Child: UpdateParent + ParentId set\n(không cycle)
    Child --> Root: UpdateParent + ParentId = null
    Child --> Child: Đổi parent khác\n(WouldCreateCycle = false)

    Root --> Root: Sửa Code/Name/Phone/Location
    Child --> Child: Sửa field (không đổi parent)

    state HasChildren {
        [*] --> BlockedDelete
    }
    state Leaf {
        [*] --> CanDelete
    }

    Root --> HasChildren: CountChildren > 0
    Root --> Leaf: CountChildren = 0
    Child --> HasChildren: có con
    Child --> Leaf: không con

    HasChildren --> [*]: không xóa được (400)
    Leaf --> [*]: DeleteAsync

    note right of Child
      FK Restrict:
      không cascade khi xóa cha
    end note
```

| Trạng thái cấu trúc | Điều kiện |
|---------------------|-----------|
| **Root** | `ParentId == null` |
| **Child** | `ParentId` trỏ parent tồn tại |
| **HasChildren** | `CountChildren > 0` — không xóa |
| **Leaf** | Không còn con — được hard delete |

---

### 4. Sơ đồ Triển khai — Deployment Diagram

```mermaid
flowchart TB
    subgraph ClientNode["Nút Client"]
        Browser["Web / SPA"]
    end

    subgraph EdgeNode["Nút Edge"]
        GW["Gateway YARP :5000<br/>/api/departments/**"]
    end

    subgraph AppNodes["Nút Application"]
        Dept["«artifact» DepartmentsService.dll<br/>Kestrel :5010"]
    end

    subgraph DataNodes["Nút Data"]
        DeptDb[("SQL Server<br/>DepartmentsDb<br/>Table: Departments<br/>self-FK Restrict")]
    end

    Browser -->|"JWT Bearer"| GW
    GW -->|"departments-cluster"| Dept
    Dept -->|"EF Core"| DeptDb
```

| Node | Cổng / tài nguyên |
|------|-------------------|
| Gateway | `:5000` |
| DepartmentsService | `:5010` |
| DepartmentsDb | SQL — unique `Code`, index `ParentId` |

**Không** HTTP outbound, Redis, MassTransit. Service khác gọi qua Gateway khi cần cây/tên phòng.

---

### 5. Sơ đồ Thành phần — Component Diagram

```mermaid
flowchart TB
    subgraph Ext["External"]
        FE[Frontend]
        GW[Gateway]
        SQL[(DepartmentsDb)]
        Other[Users / Positions / …\n(gọi qua Gateway)]
    end

    subgraph DepartmentsService["«component» DepartmentsService"]
        API["«component» API<br/>DepartmentsController"]
        App["«component» Application<br/>DepartmentAppService"]
        Seed["«component» Seed<br/>DepartmentSeedService"]
        Dal["«component» Persistence<br/>DepartmentRepository<br/>DepartmentsDbContext"]
        Dto["«component» Contracts<br/>DepartmentDtos"]
        Ent["«component» Domain<br/>Department tree"]
    end

    subgraph SharedComp["«component» Shared"]
        Jwt[JWT / AppRoles]
        Tab[TabularIO / Pagination / Search]
    end

    FE --> GW --> API
    Other -.-> GW
    API --> App
    API -.-> Jwt
    API -.-> Dto
    Seed --> App
    Seed --> Dal
    App --> Dal
    App -.-> Tab
    App -.-> Ent
    Dal --> Ent
    Dal --> SQL
```

| Thành phần | Trách nhiệm |
|------------|-------------|
| **API** | HTTP, Admin ghi / All đọc |
| **Application** | Validate cây, cycle, BuildTree, import multi-pass |
| **Seed** | Cây mẫu khi DB trống |
| **Persistence** | CRUD + CountChildren + Restrict FK |
| **Domain** | Self-referencing `Department` |

---

### 6. Sơ đồ Đối tượng — Object Diagram (snapshot sau seed)

```mermaid
classDiagram
    direction TB

    class hq {
        <<object : Department>>
        Code = "HQ"
        Name = "Ban Giám đốc"
        ParentId = null
    }
    class academic {
        <<object : Department>>
        Code = "ACADEMIC"
        ParentId = hq.Id
    }
    class english {
        <<object : Department>>
        Code = "ENGLISH"
        ParentId = academic.Id
    }
    class hr {
        <<object : Department>>
        Code = "HR"
        ParentId = hq.Id
    }
    class treeHq {
        <<object : DepartmentTreeNodeDto>>
        Code = "HQ"
        Children = [academicNode, hrNode, ...]
    }
    class dtoEng {
        <<object : DepartmentDto>>
        Code = "ENGLISH"
        ParentName = "Phòng Đào tạo"
        ChildCount = 0
    }

    hq o-- academic : Children
    hq o-- hr : Children
    academic o-- english : Children
    treeHq ..> hq : maps tree root
    dtoEng ..> english : maps flat
```

| Object | Điểm nổi bật |
|--------|----------------|
| `hq` | Root (`ParentId=null`) |
| `english` | Cháu của HQ; Leaf nếu chưa có con |
| `dtoEng` | Enrich `ParentName` + `ChildCount=0` |

---

### 7. Sơ đồ Use Case — Use Case Diagram

**Hệ thống:** DepartmentsService (sơ đồ tổ chức phòng ban — cây Parent → Children)  
**Actors chính:** Admin, Người dùng đã login.  
**Actors phụ (supporting):** *(không có outbound HTTP — service tự chứa)*.

### 7.1 Sơ đồ tổng quan

```mermaid
flowchart TB
    subgraph Actors["Actors"]
        Admin(["«actor»<br/>Admin"])
        User(["«actor»<br/>Người dùng đã login"])
    end

    subgraph System["«system» DepartmentsService"]
        UC01(["UC-01 Xem danh sách phòng ban"])
        UC02(["UC-02 Xem phân trang / tìm kiếm"])
        UC03(["UC-03 Xem sơ đồ cây nested"])
        UC04(["UC-04 Xem phòng ban theo Id"])
        UC05(["UC-05 Xem phòng ban theo Code"])
        UC06(["UC-06 Tạo phòng ban"])
        UC07(["UC-07 Cập nhật phòng ban"])
        UC08(["UC-08 Xóa phòng ban"])
        UC09(["UC-09 Export CSV/XLSX"])
        UC10(["UC-10 Tải template import"])
        UC11(["UC-11 Import upsert phòng ban"])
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

    UC01 -.->|«include» enrich ParentName / ChildCount| UC01
    UC02 -.->|«include» enrich ParentName / ChildCount| UC02
    UC06 -.->|«include» validate ParentId| UC06
    UC07 -.->|«include» cycle / self-parent guard| UC07
    UC08 -.->|«include» chỉ xóa khi không còn con| UC08
    UC11 -.->|«include» multi-pass ParentCode| UC11
    UC11 -.->|«include»| UC06
    UC11 -.->|«include»| UC07
```

> Mermaid không có kiểu `usecaseDiagram` chuẩn UML; sơ đồ trên dùng flowchart với stereotype «actor» / «system» / quan hệ `include` / `extend`.

### 7.2 Sơ đồ theo gói chức năng

```mermaid
flowchart LR
    Admin(["Admin"])
    User(["User đã login"])

    subgraph Browse["Gói: Tra cứu cấu trúc"]
        B1([List phẳng])
        B2([Paged / tìm q])
        B3([Tree nested])
        B4([By Id / By Code])
    end

    subgraph Manage["Gói: Quản trị cây"]
        M1([Tạo gốc hoặc con])
        M2([Sửa + đổi parent])
        M3([Xóa leaf only])
        M4([Cycle / self-parent guard])
    end

    subgraph DataOps["Gói: Dữ liệu"]
        D1([Export])
        D2([Import template])
        D3([Import upsert Code + ParentCode])
    end

    User --> Browse
    Admin --> Browse
    Admin --> Manage
    Admin --> DataOps
    Manage --> M4
```

### 7.3 Actors

| Actor | Loại | Mô tả |
|-------|------|--------|
| **Admin** | Primary | Role `Admin`; CRUD cây phòng ban, import/export; seed khi DB trống |
| **Người dùng đã login** | Primary | `AppRoles.All`; xem list/paged/tree/by-id/by-code (org chart đọc) |
| **Gateway / Auth** *(ngầm)* | Supporting | JWT edge; tiền điều kiện mọi UC API (trừ `/health`) |
| *(không có supporting HTTP)* | — | Không Messaging / UsersApiClient — service tự chứa trong `DepartmentsDb` |

### 7.4 Danh sách Use Case

| ID | Use Case | Actor chính | Include / Extend | API |
|----|----------|-------------|------------------|-----|
| UC-01 | Xem danh sách phòng ban | Người dùng, Admin | enrich `ParentName`, `ChildCount` | `GET /api/departments` |
| UC-02 | Xem phân trang / tìm kiếm | Người dùng, Admin | `q` trên Code/Name; enrich | `GET /api/departments/paged` |
| UC-03 | Xem sơ đồ cây nested | Người dùng, Admin | build tree từ ParentId | `GET /api/departments/tree` |
| UC-04 | Xem phòng ban theo Id | Người dùng, Admin | enrich ParentName / ChildCount | `GET /api/departments/{id}` |
| UC-05 | Xem phòng ban theo Code | Người dùng, Admin | Code uppercase lookup | `GET /api/departments/by-code/{code}` |
| UC-06 | Tạo phòng ban | Admin | Code unique; ParentId null = gốc hoặc parent tồn tại | `POST /api/departments` |
| UC-07 | Cập nhật phòng ban | Admin | partial; đổi parent → cycle / self-parent guard | `PUT /api/departments/{id}` |
| UC-08 | Xóa phòng ban | Admin | chỉ khi `ChildCount = 0` (leaf) | `DELETE /api/departments/{id}` |
| UC-09 | Export CSV/XLSX | Admin | gồm ParentCode | `GET /api/departments/export` |
| UC-10 | Tải template import | Admin | headers `ImportHeaders` | `GET /api/departments/import-template` |
| UC-11 | Import upsert | Admin | upsert Code; resolve ParentCode multi-pass | `POST /api/departments/import` |
| UC-12 | Health check | Hệ thống / Ops | kiểm tra `DepartmentsDb` | `GET /health` |

### 7.5 Quan hệ Include / Extend

| Quan hệ | Từ → Đến | Ý nghĩa |
|---------|----------|---------|
| «include» | UC-01, UC-02, UC-04 → Enrich | `ParentName` từ ParentId; `ChildCount` từ `CountChildren` |
| «include» | UC-06 → Validate ParentId | ParentId null = root; khác null → parent phải tồn tại |
| «include» | UC-07 → Cycle / self-parent guard | Không `ParentId = Id`; không đưa node thành hậu duệ của chính nó |
| «include» | UC-08 → Leaf-only delete | Có children → 400; không cascade xóa cây |
| «include» | UC-11 → UC-06 hoặc UC-07 | Upsert theo `Code` uppercase |
| «include» | UC-11 → Multi-pass ParentCode | Nhiều vòng resolve ParentCode đến khi ổn định / báo lỗi còn lại |
| «extend» | Seed (startup) | DB trống → seed cây HQ mẫu (`DepartmentSeedService`) |

### 7.6 Ràng buộc nghiệp vụ gắn Use Case

```text
«precondition» mọi UC API (trừ /health)
  └─ JWT hợp lệ HOẶC X-Internal-Service-Key (→ role Admin)

UC-01…UC-05 Đọc
  └─ Authorize AppRoles.All (mọi user đã login)

UC-06 Create
  ├─ Code trim + Upper, unique, không rỗng
  ├─ Name bắt buộc
  ├─ ParentId null = phòng gốc; có giá trị → parent tồn tại
  └─ Id = NewGuid()

UC-07 Update
  ├─ Partial: null field = giữ nguyên
  ├─ Đổi Code → unique exclude chính nó
  ├─ ParentId = Id → 400 (self-parent)
  └─ ParentId tạo chu trình trong cây → 400

UC-08 Delete
  └─ Chỉ xóa khi không còn phòng con (leaf only)

UC-09 / UC-10 / UC-11
  └─ Role Admin; import max 10 MB; .csv / .xlsx
     Upsert key = Code (UPPER)
     ParentCode: multi-pass (tạo cha trước / gắn parent sau)

Seed (khởi động, không qua API)
  └─ Chỉ khi DB trống → cây HQ mẫu (idempotent theo empty-check)

Không outbound HTTP
  └─ Không gọi Users / Permissions / service khác từ process này
```

---

### 8. User Story Mapping

**Persona:** Người dùng đã login (All), Quản trị viên (Admin), Service khác (qua Gateway).

```
EPIC: Sơ đồ tổ chức phòng ban (DepartmentsService)
│
├─ ACTIVITY: Xem cấu trúc
│   ├─ US-01  Xem danh sách phẳng phòng ban (+ ParentName, ChildCount).
│   ├─ US-02  Xem / tìm kiếm phân trang.
│   ├─ US-03  Xem sơ đồ cây nested (org chart).
│   └─ US-04  Tra cứu theo Id hoặc Code.
│
├─ ACTIVITY: Quản trị cây (Admin)
│   ├─ US-05  Tạo phòng gốc hoặc phòng con.
│   ├─ US-06  Sửa thông tin; đổi parent không tạo cycle / self-parent.
│   ├─ US-07  Xóa chỉ khi không còn phòng con.
│   └─ US-08  Import/Export CSV/XLSX (ParentCode, multi-pass).
│
├─ ACTIVITY: Khởi tạo hệ thống
│   └─ US-09  Khi DB trống, seed cây HQ mẫu.
│
└─ ACTIVITY: Tích hợp
    └─ US-10  Service khác đọc /api/departments qua Gateway (không gọi DB chung).
```

#### MoSCoW

| ID | Story | Priority | Endpoint / cơ chế |
|----|-------|----------|-------------------|
| US-01 | List phẳng | Must | `GET /` |
| US-02 | Paged + search | Must | `GET /paged` |
| US-03 | Tree | Must | `GET /tree` |
| US-04 | By id / code | Must | `GET /{id}`, `by-code/{code}` |
| US-05 | Create | Must | `POST /` |
| US-06 | Update + cycle check | Must | `PUT /{id}` |
| US-07 | Delete leaf only | Must | `DELETE /{id}` |
| US-08 | Import multi-pass / Export | Should | Admin tabular |
| US-09 | Seed mặc định | Should | `DepartmentSeedService` |
| US-10 | Master data cho service khác | Must | Gateway |

#### Story → Component

```mermaid
flowchart LR
    subgraph Stories
        US03[US-03 Tree]
        US06[US-06 Cycle]
        US07[US-07 Delete leaf]
        US08[US-08 Import]
    end
    subgraph Components
        C[DepartmentsController]
        S[DepartmentAppService]
        R[DepartmentRepository]
        Seed[DepartmentSeedService]
    end
    US03 --> C --> S --> R
    US06 --> S
    US07 --> S --> R
    US08 --> S --> R
    US09 -.-> Seed --> S
```

---

## Nguyên lý hoạt động

### 1. Khởi động service

```
EnvLoader.Load()
      │
      ├─ SQL_*, JWT_*, INTERNAL_SERVICE_KEY (nếu gọi nội bộ)
      ▼
WebApplicationBuilder
      ├─ AddControllers + JSON camelCase
      ├─ AddSharedJwtAuthentication
      ├─ AddFrontendCors
      ├─ AddDepartmentsDatabase → DepartmentsDbContext → DepartmentsDb
      ├─ AddScoped<IDepartmentRepository, DepartmentRepository>
      └─ AddScoped<IDepartmentAppService, DepartmentAppService>
      ▼
InitializeDepartmentsDatabaseAsync()  → EnsureCreated (retry)
DepartmentSeedService.SeedDefaultDepartmentsAsync()
      └─ Count == 0 → tạo cây HQ → ACADEMIC/HR/SALES → ENGLISH/JLPT
      ▼
CORS → Authentication → Authorization → Controllers
GET /health  → CanConnectAsync(DepartmentsDb)
```

### 2. Phân quyền

| Hành động | Role |
|-----------|------|
| List / paged / tree / get by id|code | `AppRoles.All` (đã login) |
| Create / Update / Delete | Admin |
| Export / Import / Template | Admin |

Không có ownership theo user — phòng ban là master data dùng chung.

### 3. Mô hình cây

```
DepartmentsDb.Departments
      ├─ Id (Guid)
      ├─ Code (unique, uppercase, space → _)
      ├─ Name, Phone?, Location?
      └─ ParentId?  ──FK Restrict──►  Parent
              │
              └── Children (navigation)
```

| Quy tắc | Chi tiết |
|---------|----------|
| Gốc | `ParentId = null` |
| Parent phải tồn tại | Create/Update kiểm `ExistsAsync` |
| Không self-parent | `ParentId != Id` |
| Không cycle | `WouldCreateCycle` — đi ngược từ parent mới lên gốc |
| Xóa | Chỉ khi `CountChildren == 0`; FK `Restrict` không cascade |
| Code | Trim → Upper → thay space bằng `_`, max 50 |

### 4. Đọc list / tree / by-code

```
GET /api/departments
      └─ GetAll → mỗi node ToDto (+ ParentName, ChildCount)

GET /api/departments/paged?page&pageSize&q
      └─ Search Approximate(Code, Name, Phone, Location) + enrich ParentName

GET /api/departments/tree
      └─ BuildTree(all, parentId: null) đệ quy → DepartmentTreeNodeDto[]

GET /api/departments/{id}
GET /api/departments/by-code/{code}
      └─ Normalize code → tìm trong all → ToDto
```

`ToDto` luôn load full list để gắn `ParentName` và `ChildCount` (không join SQL).

### 5. Tạo / cập nhật / xóa

```
POST /api/departments  (Admin)
      ├─ Code unique, Name bắt buộc
      ├─ ParentId (nếu có) phải tồn tại
      └─ Phone ≤ 20, Location ≤ 255 (trim / cắt)

PUT /api/departments/{id}  (Admin)
      ├─ Field null = không đổi (partial update)
      ├─ UpdateParent = true mới áp dụng ParentId
      │     (ParentId null + UpdateParent → đưa về gốc)
      └─ Cycle check trước khi gắn parent mới

DELETE /api/departments/{id}  (Admin)
      └─ Còn con → 400; không thì hard delete
```

### 6. Import / Export (multi-pass)

**Headers:** `Code`, `Name`, `Description`, `ParentCode`

Lưu ý: cột `Description` trong file map sang field **`Location`** trên entity (không có cột Description riêng).

```
Export
      └─ Code | Name | Location (cột Description) | ParentCode (resolve từ ParentId)

Import (Admin, ≤ 10 MB) — nhiều vòng:
      1. Parse mọi dòng → pending[]
      2. Mỗi pass: chỉ xử lý dòng có ParentCode đã nằm trong knownCodes
         (hoặc không có ParentCode = gốc)
      3. Create hoặc Update theo Code
      4. Thêm Code vào knownCodes → lặp đến hết / không progress
      5. Dòng còn lại → error (parent không tìm thấy / cycle)
```

Cho phép import file sắp xếp con trước cha: pass sau sẽ tạo khi parent đã có.

### 7. Seed mặc định

Khi `CountAsync() == 0`:

```
HQ (Ban Giám đốc)
├── ACADEMIC (Phòng Đào tạo)
│   ├── ENGLISH (Tổ Tiếng Anh)
│   └── JLPT (Tổ Tiếng Nhật)
├── HR (Phòng Nhân sự)
└── SALES (Phòng Tuyển sinh)
```

### 8. Liên kết service khác

DepartmentsService **không** gọi HTTP ra ngoài. Service khác (Users, Positions, Profiles…) giữ `DepartmentId` / mã phòng và gọi Gateway `/api/departments` khi cần tên / cây.

### 9. Phân loại lỗi

| Trường hợp | HTTP |
|------------|------|
| Chưa login | `401` |
| Không phải Admin (ghi) | `403` |
| Không tìm thấy (get) | `404` |
| Validate / còn con / cycle / mã trùng | `400` |
| File import sai / trống | `400` |
| Health DB lỗi | `503` |

---

## Chi tiết từng file & biến / trường

### `Program.cs`
| Bước | Việc |
|------|------|
| `EnvLoader.Load()` | Đọc `.env` |
| `AddDepartmentsDatabase` | `DepartmentsDb` |
| `Initialize…` + `DepartmentSeedService` | DB + seed nếu trống |
| `/health` | `{ status, service, database }` |

### `Controllers/DepartmentsController.cs`
| Action | Route | Việc |
|--------|-------|------|
| `GetAll` | `GET /` | List phẳng + ChildCount |
| `GetPaged` | `GET /paged` | Phân trang + `q` |
| `GetTree` | `GET /tree` | Cây nested `Children` |
| `GetById` | `GET /{id}` | Chi tiết |
| `GetByCode` | `GET /by-code/{code}` | Theo mã |
| `Create` / `Update` / `Delete` | Admin | CRUD |
| `Export` / `Import` / `ImportTemplate` | Admin | Tabular |

### `Entities/Department.cs`
| Field | Ý nghĩa |
|-------|---------|
| `Id` | Guid PK |
| `Code` | Mã unique |
| `Name` | Tên phòng |
| `ParentId` | Guid? — null = gốc |
| `Phone` / `Location` | Liên hệ / địa điểm |
| `CreatedAt` / `UpdatedAt` | UTC |
| `Parent` / `Children` | Navigation EF |

### `Dto/DepartmentDtos.cs`
| Record | Trường chính |
|--------|----------------|
| `DepartmentDto` | Id, Code, Name, ParentId, **ParentName**, Phone, Location, timestamps, **ChildCount** |
| `DepartmentTreeNodeDto` | Như trên (không ParentName/ChildCount) + `Children[]` đệ quy |
| `CreateDepartmentDto` | Code, Name, ParentId?, Phone?, Location? |
| `UpdateDepartmentDto` | Code?, Name?, ParentId?, **UpdateParent**, Phone?, Location? — null = giữ nguyên |

### `Data/DepartmentsDbContext.cs`
| Cấu hình | Việc |
|----------|------|
| Unique index `Code` | Tránh trùng mã |
| Index `ParentId` | Query theo cha |
| FK Parent → Children | `OnDelete Restrict` |
| Max length | Code 50, Name 150, Phone 20, Location 255 |

### `Data/DatabaseBootstrap.cs`
`ServiceDatabase.Departments` → `DepartmentsDb`; `EnsureCreated`.

### `Repositories/DepartmentRepository.cs`
| Method | Cơ chế |
|--------|--------|
| `GetPaged` / `SearchAll` | `WhereApproximate` Code/Name/Phone/Location, OrderBy Name |
| `GetAllAsync` | AsNoTracking, OrderBy Name |
| `GetById` / `GetByCode` / `CodeExists` / `Exists` | Lookup |
| `CountChildrenAsync` | Đếm `ParentId == id` |
| `CountAsync` | Dùng cho seed |
| `Add` / `Update` / `Delete` | EF SaveChanges |

### `Services/DepartmentAppService.cs`
| Thành viên | Việc |
|------------|------|
| `ImportHeaders` | Code, Name, Description, ParentCode |
| `NormalizeCode` | Upper + space→`_` + max 50 |
| `WouldCreateCycle` | Đi ngược parent chain |
| `BuildTree` | Đệ quy theo ParentId, OrderBy Name |
| `ToDto` | Gắn ParentName + ChildCount |
| `Create` / `Update` / `Delete` | Validate cây + persist |
| `ImportAsync` | Multi-pass theo ParentCode đã biết |

### `Services/DepartmentSeedService.cs`
| Việc | Chi tiết |
|------|----------|
| Guard | `CountAsync() > 0` → skip |
| Seed | Tạo HQ rồi các phòng/tổ con qua `CreateAsync` |
| Log | Console khi thành công / HQ fail |

### `Properties/launchSettings.json`
`applicationUrl`: `http://localhost:5010`.

Chi tiết kiến trúc chung: [`../README.md`](../README.md).
