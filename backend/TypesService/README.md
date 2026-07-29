# TypesService

Danh mục loại dữ liệu dùng chung. Port **5011** → **TypesDb**. Gateway: `/api/types`.

## Cấu trúc thư mục

```
TypesService/
├── TypesService.csproj
├── Program.cs
├── appsettings.json
├── README.md
├── Controllers/
│   └── TypesController.cs          ← api/types (+ import/export)
├── Dto/
│   └── TypeDtos.cs                 ← TypeDto, Create/Update
├── Entities/
│   └── CatalogType.cs              ← Id, Name, Description
├── Data/
│   ├── TypesDbContext.cs
│   └── DatabaseBootstrap.cs        ← TypesDb, EnsureCreated
├── Repositories/
│   ├── ITypeRepository.cs
│   └── TypeRepository.cs           ← CRUD, by-name, search
├── Services/
│   ├── TypeAppService.cs           ← validate Name unique, import/export
│   └── TypeSeedService.cs          ← seed 4 loại dữ liệu mẫu
└── Properties/
    └── launchSettings.json         ← Port 5011
```

## Luồng tổng

`Controller` → `TypeAppService` → `TypeRepository` → `TypesDb`
ContractsService gọi HTTP nội bộ để validate `TypeItemId` và lấy tên.

---

## Phân tích Class Diagram

Ký hiệu visibility: `+` public · `-` private · `#` protected · «interface» / «record» / «static». `$` = static, `*` = extension method.

### Sơ đồ tổng quan

```mermaid
classDiagram
    direction TB

    class TypesController {
        -ITypeAppService _types
        +GetAll() IActionResult
        +GetPaged(int, int, string?) ActionResult
        +Export(string, string?) IActionResult
        +ImportTemplate(string) IActionResult
        +Import(IFormFile, string?) ActionResult
        +GetById(Guid) IActionResult
        +Create(CreateTypeDto) IActionResult
        +Update(Guid, UpdateTypeDto) IActionResult
        +Delete(Guid) IActionResult
        -ResolveFormat(string, string?) TabularFormat$
    }

    class ITypeAppService {
        <<interface>>
        +GetAllAsync()
        +GetPagedAsync(PagedQuery)
        +GetByIdAsync(Guid)
        +CreateAsync(CreateTypeDto)
        +UpdateAsync(Guid, UpdateTypeDto)
        +DeleteAsync(Guid)
        +ExportAsync(string?, TabularFormat)
        +GetImportTemplateAsync(TabularFormat)
        +ImportAsync(Stream, TabularFormat)
    }

    class TypeAppService {
        +ImportHeaders string[]$
        -ITypeRepository _types
        -ToDto(CatalogType) TypeDto$
    }

    class TypeSeedService {
        <<static>>
        -Defaults tuple[]$
        +SeedDefaultTypesAsync(IServiceProvider)$
    }

    class ITypeRepository {
        <<interface>>
        +GetPagedAsync(...)
        +SearchAllAsync(string?)
        +GetAllAsync()
        +GetByIdAsync(Guid)
        +GetByNameAsync(string)
        +NameExistsAsync(string, Guid?)
        +AddAsync(CatalogType)
        +UpdateAsync(CatalogType)
        +DeleteAsync(Guid)
        +CountAsync()
    }

    class TypeRepository {
        -TypesDbContext _db
        -ApplySearch(IQueryable, string?)$
    }

    class CatalogType {
        +Guid Id
        +string Name
        +string Description
        +DateTime CreatedAt
        +DateTime? UpdatedAt
    }

    class TypesDbContext {
        +DbSet~CatalogType~ Types
        #OnModelCreating(ModelBuilder)
    }

    class DatabaseBootstrap {
        <<static>>
        +ServiceDatabase Database$
        +string DatabaseName$
        +AddTypesDatabase()*
        +InitializeTypesDatabaseAsync()*
    }

    class TypeDto {
        <<record>>
        +Guid Id
        +string Name
        +string Description
        +DateTime CreatedAt
        +DateTime? UpdatedAt
    }

    class CreateTypeDto {
        <<record>>
        +string Name
        +string? Description
    }

    class UpdateTypeDto {
        <<record>>
        +string? Name
        +string? Description
    }

    TypesController --> ITypeAppService : dependency
    ITypeAppService <|.. TypeAppService : realization
    TypeAppService --> ITypeRepository : uses
    TypeAppService ..> CatalogType : creates
    TypeAppService ..> TypeDto : maps
    TypeSeedService ..> ITypeAppService : CreateAsync
    TypeSeedService ..> ITypeRepository : NameExistsAsync
    TypeSeedService ..> CreateTypeDto : uses
    ITypeRepository <|.. TypeRepository : realization
    TypeRepository --> TypesDbContext : uses
    TypesDbContext "1" --> "*" CatalogType : manages
    DatabaseBootstrap ..> TypesDbContext : configures
    TypesController ..> CreateTypeDto : receives
    TypesController ..> UpdateTypeDto : receives
    TypesController ..> TypeDto : returns
```

### Quan hệ tổng hợp

| Quan hệ | Từ → Đến | Ý nghĩa |
|---------|----------|---------|
| **Dependency** | `TypesController` → `ITypeAppService` | Controller ủy thác CRUD / import-export |
| **Realization** | `TypeAppService` → `ITypeAppService` | Application service |
| **Realization** | `TypeRepository` → `ITypeRepository` | Persist + unique `Name` |
| **Association (EF)** | `TypesDbContext` → `CatalogType` | Một context quản lý catalog |
| **Dependency** | `TypeSeedService` → AppService + Repository | Seed idempotent theo Name |
| **Dependency logic** | `CatalogType.Id` → Contracts `TypeItemId` | Guid logic (không FK SQL) |
| **Uses (Shared)** | Controller → `AppRoles` | Admin ghi; All đọc |
| **Uses (Shared)** | AppService/Repository → ImportExport, Pagination, Search | Tabular, phân trang, Approximate |
| **Generalization** | Controller → `ControllerBase`; DbContext → `DbContext` | ASP.NET Core / EF Core |

Điểm kiến trúc: **lá catalog** — không Redis/RabbitMQ/HTTP outbound; ContractsService gọi **vào** bằng Internal Service Key. Nhận diện unique bằng **Name** (không có `Code` / `Category` / `IsActive`).

---

### 1. `TypesController` — Presentation

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `TypesController` |
| **Namespace** | `TypesService.Controllers` |
| **Kế thừa / stereotype** | `ControllerBase`; `[ApiController]`, `[Route("api/[controller]")]`, `[Authorize]` |

**Thuộc tính**

| Visibility | Tên | Kiểu |
|------------|-----|------|
| `-` private readonly | `_types` | `ITypeAppService` |

**Phương thức**

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `+` | `GetAll()` | List toàn catalog, `OrderBy Name` |
| `+` | `GetPaged(page, pageSize, q?)` | Phân trang + Approximate |
| `+` | `GetById(Guid)` | Chi tiết |
| `+` | `Create` / `Update` / `Delete` | Chỉ Admin |
| `+` | `Export` / `ImportTemplate` / `Import` | Admin, ≤ 10 MB |
| `-` static | `ResolveFormat(fileName, format?)` | Query format hoặc phần mở rộng |

Không có `by-name` — consumer (Contracts) tải list rồi lọc Name.

---

### 2. `ITypeAppService` / `TypeAppService` — Application

**Thuộc tính**

| Visibility | Tên | Kiểu | Vai trò |
|------------|-----|------|---------|
| `+` static readonly | `ImportHeaders` | `string[]` | `Name`, `Description` |
| `-` private readonly | `_types` | `ITypeRepository` | Persistence |

**Phương thức public**

| Visibility | Signature | Kết quả |
|------------|-----------|---------|
| `+` | `GetAllAsync` / `GetPagedAsync` / `GetByIdAsync` | Map `ToDto` |
| `+` | `CreateAsync` | Name unique + length ≤ 150/255 |
| `+` | `UpdateAsync` | **Partial**: `null` = giữ nguyên field |
| `+` | `DeleteAsync` | Hard delete (không check tham chiếu Contracts) |
| `+` | `ExportAsync` / `GetImportTemplateAsync` / `ImportAsync` | Upsert theo Name |

**Private:** `-` static `ToDto(CatalogType)`.

---

### 3. `TypeSeedService` — Bootstrap

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `TypeSeedService` |
| **Stereotype** | «static» |
| **Gọi lúc** | Sau `InitializeTypesDatabaseAsync` |

| Visibility | Thành viên | Vai trò |
|------------|------------|---------|
| `-` static readonly | `Defaults` | 4 loại mẫu |
| `+` static | `SeedDefaultTypesAsync` | Skip nếu `NameExists`; `CreateAsync` nếu thiếu |

| Name | Description |
|------|-------------|
| Loại hợp đồng | Danh mục các loại hợp đồng dùng chung |
| Loại bảo hiểm | Danh mục các loại bảo hiểm |
| Loại bằng cấp | Danh mục bằng cấp / trình độ học vấn |
| Loại chứng chỉ | Danh mục chứng chỉ nghề nghiệp / ngoại ngữ |

Idempotent theo Name (không theo `Count == 0`). Đây là mục catalog tổng quát, chưa phải subtype cụ thể.

---

### 4. `CatalogType` — Domain

| Visibility | Tên | Kiểu | Ràng buộc / ý nghĩa |
|------------|-----|------|---------------------|
| `+` | `Id` | `Guid` | PK; Contracts `TypeItemId` tham chiếu |
| `+` | `Name` | `string` | Unique, ≤ 150 |
| `+` | `Description` | `string` | ≤ 255 |
| `+` | `CreatedAt` | `DateTime` | UTC lúc tạo |
| `+` | `UpdatedAt` | `DateTime?` | UTC lúc sửa |

Entity không có method nghiệp vụ, không enum, không Code/Category/IsActive.

---

### 5. `ITypeRepository` / `TypeRepository`

| Visibility | Thành viên | Cơ chế |
|------------|------------|--------|
| `-` | `_db : TypesDbContext` | EF Core |
| `+` | `GetAllAsync` | `OrderBy Name` |
| `+` | `GetPagedAsync` / `SearchAllAsync` | Approximate Name + Description |
| `+` | `GetByIdAsync` / `GetByNameAsync` / `NameExistsAsync` | Lookup unique (exact Name) |
| `+` | `AddAsync` / `UpdateAsync` / `DeleteAsync` | CUD |
| `+` | `CountAsync` | Đếm |
| `-` static | `ApplySearch` | `WhereApproximate` |

---

### 6. `TypesDbContext` / `DatabaseBootstrap`

| Class | Members | Quan hệ |
|-------|---------|---------|
| `TypesDbContext` | `+ Types`; `# OnModelCreating` (unique index `Name`, max 150/255) | Manages `CatalogType` |
| `DatabaseBootstrap` «static» | `+ Database`, `+ DatabaseName`, `+ AddTypesDatabase`, `+ Initialize…` | → `TypesDb` |

---

### 7. DTO layer

| Class Name | Stereotype | Thuộc tính | Quan hệ |
|------------|------------|-----------|---------|
| `TypeDto` | «record» | Id, Name, Description, CreatedAt, UpdatedAt | Output |
| `CreateTypeDto` | «record» | Name, Description? | Input tạo / seed / import |
| `UpdateTypeDto` | «record» | Name?, Description? — `null` = không đổi | Partial update |

---

### Ma trận phụ thuộc

```text
TypesController
        │
        ▼
ITypeAppService ◁·· TypeAppService
                        │
                        ▼
               ITypeRepository
                        │
                        ▼
               TypeRepository
                        │
                        ▼
               TypesDbContext ──▶ CatalogType
                        ▲
                 DatabaseBootstrap

TypeSeedService ──▶ ITypeAppService.CreateAsync
                ──▶ ITypeRepository.NameExistsAsync

ContractsService ──HTTP+Internal Key──▶ GET /api/types*
```

---

## Các sơ đồ phân tích (UML & User Story)

### 1. Sơ đồ Trình tự — Sequence Diagram

#### 1.1 Tạo loại dữ liệu (Admin)

```mermaid
sequenceDiagram
    autonumber
    actor Admin
    participant GW as Gateway :5000
    participant C as TypesController
    participant S as TypeAppService
    participant R as TypeRepository
    participant DB as TypesDb

    Admin->>GW: POST /api/types + JWT Admin + DTO
    GW->>C: forward
    C->>S: CreateAsync(dto)
    S->>S: Trim Name / Description + length check
    alt Name trống / quá dài
        S-->>Admin: 400
    else Hợp lệ
        S->>R: NameExistsAsync(name)
        alt Đã tồn tại
            S-->>Admin: 400 "Tên loại đã tồn tại"
        else Chưa có
            S->>R: AddAsync(CatalogType)
            R->>DB: INSERT
            S-->>Admin: 201 TypeDto
        end
    end
```

#### 1.2 Seed catalog khi khởi động

```mermaid
sequenceDiagram
    autonumber
    participant P as Program
    participant Seed as TypeSeedService
    participant R as TypeRepository
    participant S as TypeAppService
    participant DB as TypesDb

    P->>P: InitializeTypesDatabaseAsync
    P->>Seed: SeedDefaultTypesAsync(services)
    loop 4 mục Defaults
        Seed->>R: NameExistsAsync(name)
        alt Đã có
            Seed->>Seed: skip
        else Thiếu
            Seed->>S: CreateAsync(CreateTypeDto)
            S->>R: AddAsync
            R->>DB: INSERT
            Seed->>Seed: created++
        end
    end
    Seed-->>P: log số type seed mới
```

#### 1.3 ContractsService validate TypeItemId

```mermaid
sequenceDiagram
    autonumber
    participant Contracts as ContractsService
    participant Types as TypesService :5011
    participant C as TypesController
    participant S as TypeAppService
    participant DB as TypesDb

    Contracts->>Types: GET /api/types/{id}<br/>+ X-Internal-Service-Key
    Types->>C: GetById
    C->>S: GetByIdAsync(id)
    S->>DB: SELECT
    alt Tìm thấy
        S-->>Contracts: 200 TypeDto
        Note over Contracts: Gán Contract.TypeItemId; enrich TypeItemName
    else Không có
        S-->>Contracts: 404
        Note over Contracts: Từ chối tạo/sửa hợp đồng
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

    C -->|Create| D[Name bắt buộc ≤ 150 + unique]
    D --> E{OK?}
    E -->|Không| Z1([400])
    E -->|Có| F[New Guid + CreatedAt + AddAsync]
    F --> G([201])

    C -->|Update| H[Load by Id]
    H --> I{Tồn tại?}
    I -->|Không| Z2([400])
    I -->|Có| J{Name / Description null?}
    J -->|null| K[Giữ nguyên field]
    J -->|có giá trị| L[Validate length + unique]
    K --> M[UpdatedAt = UtcNow + UpdateAsync]
    L --> M
    M --> N([200])

    C -->|Delete| O[Hard delete trong TypesDb]
    O --> P{Xóa được?}
    P -->|Không| Z3([400])
    P -->|Có| Q([204])
    Note1[Không cascade Contracts<br/>có thể còn TypeItemId mồ côi]
    O -.-> Note1
```

#### 2.2 Import upsert theo Name

```mermaid
flowchart TD
    A([POST /import Admin]) --> B{File hợp lệ ≤ 10 MB?}
    B -->|Không| Z0([400])
    B -->|Có| C[TabularIO.Read từng dòng]
    C --> D{Name bắt buộc?}
    D -->|Thiếu| E[Ghi ImportRowError]
    D -->|Đủ| F[GetByNameAsync Trim]
    F --> G{Tồn tại?}
    G -->|null| H[CreateAsync → created++]
    G -->|có| I[UpdateAsync → updated++]
    H --> J{Còn dòng?}
    I --> J
    E --> J
    J -->|Có| C
    J -->|Hết| K([200 ImportResult])
```

---

### 3. Sơ đồ Trạng thái — State Machine Diagram

`CatalogType` không có enum Status — vòng đời dựa trên **tồn tại trong catalog** và **tham chiếu bởi Contracts**.

```mermaid
stateDiagram-v2
    [*] --> Absent: Catalog trống / Name chưa seed

    Absent --> Present: Seed CreateAsync\nhoặc Admin POST\nhoặc Import Create
    Present --> Present: Update (đổi Name / Description)\nImport Update cùng Name
    Present --> Deleted: Admin DELETE hard delete
    Deleted --> [*]

    state Present {
        [*] --> Fresh: vừa tạo, UpdatedAt = null
        Fresh --> Modified: Update / Import ghi đè Description
        Modified --> Modified: sửa tiếp
    }

    note right of Present
      Id Guid được Contracts
      lưu làm TypeItemId.
      Xóa catalog không cascade —
      Contract có thể giữ Guid mồ côi.
      Đổi Name phản ánh ở lần enrich tiếp theo.
    end note
```

Vòng đời **tham chiếu từ hợp đồng**:

```mermaid
stateDiagram-v2
    [*] --> InTypesDb: Seed / Create / Import
    InTypesDb --> ReferencedByContract: Contracts gán TypeItemId
    ReferencedByContract --> EnrichedInDto: Contracts đọc + map Name
    InTypesDb --> OrphanRef: DELETE type khi Contract còn giữ Id
    OrphanRef --> [*]
```

| Trạng thái | Ý nghĩa |
|------------|---------|
| **Absent** | Chưa có trong `TypesDb` |
| **Present / Fresh** | Có trong catalog, chưa sửa sau tạo |
| **Present / Modified** | Đã Update / import |
| **Deleted** | Hard delete |
| **OrphanRef** | Contract còn `TypeItemId` nhưng type đã xóa |

---

### 4. Sơ đồ Triển khai — Deployment Diagram

```mermaid
flowchart TB
    subgraph ClientNode["Nút Client"]
        Browser["Web / SPA — quản trị danh mục loại"]
    end

    subgraph EdgeNode["Nút Edge"]
        GW["Gateway YARP :5000<br/>/api/types/**"]
    end

    subgraph AppNodes["Nút Application"]
        Types["«artifact» TypesService.dll<br/>Kestrel :5011"]
        Contracts["«artifact» ContractsService"]
    end

    subgraph DataNodes["Nút Data"]
        TDb[("SQL Server<br/>TypesDb<br/>Table: Types<br/>UNIQUE Name")]
        CDb[("SQL Server<br/>ContractsDb<br/>TypeItemId logic")]
    end

    Browser -->|"JWT Bearer"| GW
    GW -->|"types-cluster"| Types
    Contracts -->|"HTTP + Internal Key"| Types
    Types -->|"EF Core"| TDb
    Contracts --> CDb
```

| Node | Cổng / tài nguyên |
|------|-------------------|
| Gateway | `:5000` |
| TypesService | `:5011` |
| TypesDb | SQL — unique index `Name` |

Không Redis, không RabbitMQ, không HTTP outbound từ TypesService.

---

### 5. Sơ đồ Thành phần — Component Diagram

```mermaid
flowchart TB
    subgraph Ext["External"]
        FE[Frontend]
        GW[Gateway]
        Contracts[ContractsService]
        SQL[(TypesDb)]
    end

    subgraph TypesService["«component» TypesService"]
        API["«component» API<br/>TypesController"]
        App["«component» Application<br/>TypeAppService"]
        Seed["«component» Bootstrap<br/>TypeSeedService"]
        Dal["«component» Persistence<br/>TypeRepository<br/>TypesDbContext"]
        Dom["«component» Domain / Contracts<br/>CatalogType + DTOs"]
    end

    subgraph SharedComp["«component» Shared"]
        Jwt[JWT / Internal Key]
        Common[ImportExport / Pagination / Search]
    end

    FE --> GW --> API
    Contracts -->|"Internal Key"| API
    API --> App
    API -.-> Jwt
    Seed --> App
    Seed --> Dal
    App --> Dal --> SQL
    App -.-> Common
    App -.-> Dom
    Dal --> Dom
```

| Thành phần | Trách nhiệm |
|------------|-------------|
| **API** | HTTP catalog; Admin ghi; All / Internal Key đọc |
| **Application** | Unique Name, partial update, import upsert |
| **Bootstrap** | Seed 4 loại mặc định idempotent |
| **Persistence** | Unique Name, OrderBy Name, Approximate search |
| **Domain / Contracts** | Entity phẳng + 3 DTO record |

---

### 6. Sơ đồ Đối tượng — Object Diagram

Snapshot sau seed: “Loại hợp đồng” vừa tạo và Contracts chuẩn bị gán.

```mermaid
classDiagram
    direction LR

    class catalogEntry {
        <<object : tuple from Defaults>>
        Name = "Loại hợp đồng"
        Description = "Danh mục các loại hợp đồng dùng chung"
    }

    class type1 {
        <<object : CatalogType>>
        Id = 8e1a...
        Name = "Loại hợp đồng"
        Description = "Danh mục các loại hợp đồng dùng chung"
        CreatedAt = 2026-07-25T13:00:00Z
        UpdatedAt = null
    }

    class dto1 {
        <<object : TypeDto>>
        Id = 8e1a...
        Name = "Loại hợp đồng"
        Description = "Danh mục các loại hợp đồng dùng chung"
    }

    class contractRef {
        <<object : Contract.TypeItemId — ContractsService>>
        TypeItemId = 8e1a...
        TypeItemName = "Loại hợp đồng" enrich lúc đọc
    }

    catalogEntry --> type1 : Seed CreateAsync
    type1 --> dto1 : ToDto
    dto1 ..> contractRef : Id tham chiếu logic
```

| Object | Điểm nổi bật |
|--------|---------------|
| `type1` | `UpdatedAt = null` (Fresh); unique theo Name |
| `dto1` | Ánh xạ 1-1, không enrich thêm |
| `contractRef` | Nằm ở ContractsService — TypesService không biết quan hệ này |

---

### 7. Sơ đồ Use Case — Use Case Diagram

**Hệ thống:** TypesService (catalog loại dữ liệu dùng chung — Name unique)  
**Actors chính:** Admin catalog, Người dùng đã đăng nhập.  
**Actors phụ (supporting):** ContractsService.

### 7.1 Sơ đồ tổng quan

```mermaid
flowchart TB
    subgraph Actors["Actors"]
        Admin(["«actor»<br/>Admin catalog"])
        User(["«actor»<br/>Người dùng đã login"])
        Contracts(["«actor»<br/>ContractsService"])
    end

    subgraph System["«system» TypesService"]
        UC01(["UC-01 Liệt kê toàn bộ loại"])
        UC02(["UC-02 Liệt kê phân trang / tìm kiếm"])
        UC03(["UC-03 Xem loại theo Id"])
        UC04(["UC-04 Tạo loại"])
        UC05(["UC-05 Cập nhật loại"])
        UC06(["UC-06 Xóa loại"])
        UC07(["UC-07 Export CSV/XLSX"])
        UC08(["UC-08 Tải template import"])
        UC09(["UC-09 Import upsert loại"])
        UC10(["UC-10 Kiểm tra sức khỏe dịch vụ"])
    end

    User --> UC01
    User --> UC02
    User --> UC03

    Admin --> UC01
    Admin --> UC02
    Admin --> UC03
    Admin --> UC04
    Admin --> UC05
    Admin --> UC06
    Admin --> UC07
    Admin --> UC08
    Admin --> UC09

    Contracts --> UC01
    Contracts --> UC03

    UC04 -.->|«include» Name unique ≤ 150| UC04
    UC05 -.->|«include» partial + unique Name| UC05
    UC09 -.->|«include»| UC04
    UC09 -.->|«include»| UC05
```

> Mermaid không có kiểu `usecaseDiagram` chuẩn UML; sơ đồ trên dùng flowchart với stereotype «actor» / «system» / quan hệ `include` / `extend`.

### 7.2 Sơ đồ theo gói chức năng

```mermaid
flowchart LR
    Admin(["Admin"])
    User(["User đã login"])
    Contracts(["ContractsService"])

    subgraph Browse["Gói: Tra cứu catalog"]
        B1([List toàn bộ])
        B2([Paged / tìm q])
        B3([Xem theo Id])
    end

    subgraph Manage["Gói: Quản trị loại"]
        M1([Tạo Name + Description])
        M2([Sửa Name / Description])
        M3([Xóa khỏi catalog])
        M4([Name unique])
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
    Contracts --> B1
    Contracts --> B3
    Manage --> M4
```

### 7.3 Actors

| Actor | Loại | Mô tả |
|-------|------|--------|
| **Admin catalog** | Primary | Role `Admin`; CRUD loại, import/export |
| **Người dùng đã login** | Primary | `AppRoles.All`; xem list/paged/get — UI chọn loại khi tạo hợp đồng |
| **ContractsService** | Supporting | Đọc catalog (`GET /`, `GET /{id}`) qua Internal Key để validate `TypeItemId` / map Name khi import hợp đồng |
| **Gateway / Auth** *(ngầm)* | Supporting | JWT edge; tiền điều kiện mọi UC API (trừ `/health`) |

### 7.4 Danh sách Use Case

| ID | Use Case | Actor chính | Include / Extend | API |
|----|----------|-------------|------------------|-----|
| UC-01 | Liệt kê toàn bộ loại | Người dùng, Admin, Contracts | OrderBy Name | `GET /api/types` |
| UC-02 | Liệt kê phân trang / tìm kiếm | Người dùng, Admin | `q` trên Name/Description (ApproximateSearch) | `GET /api/types/paged` |
| UC-03 | Xem loại theo Id | Người dùng, Admin, Contracts | validate `TypeItemId` từ Contracts | `GET /api/types/{id}` |
| UC-04 | Tạo loại | Admin | Name bắt buộc, unique, ≤ 150; Description ≤ 255 | `POST /api/types` |
| UC-05 | Cập nhật loại | Admin | partial; đổi Name → unique exclude chính nó | `PUT /api/types/{id}` |
| UC-06 | Xóa loại | Admin | hard delete; **không** cascade Contracts | `DELETE /api/types/{id}` |
| UC-07 | Export CSV/XLSX | Admin | headers `Name`, `Description` | `GET /api/types/export` |
| UC-08 | Tải template import | Admin | — | `GET /api/types/import-template` |
| UC-09 | Import upsert | Admin | include UC-04 hoặc UC-05 theo Name exact | `POST /api/types/import` |
| UC-10 | Health check | Hệ thống / Ops | kiểm tra kết nối `TypesDb` | `GET /health` |

### 7.5 Quan hệ Include / Extend

| Quan hệ | Từ → Đến | Ý nghĩa |
|---------|----------|---------|
| «include» | UC-04 → Validate Name | Trim, không rỗng, ≤ 150, unique |
| «include» | UC-05 → Unique Name | Đổi Name → `NameExistsAsync` exclude `id` |
| «include» | UC-09 → UC-04 hoặc UC-05 | Lookup `GetByNameAsync(Name.Trim())` → create hoặc update |
| «extend» | *(không có built-in / IsActive)* | Mọi loại đều xóa được; schema không có Code/Category |
| «include» | Contracts → UC-01 / UC-03 | Validate / enrich `TypeItemId`; GetByName = tải list rồi lọc client-side |

### 7.6 Ràng buộc nghiệp vụ gắn Use Case

```text
«precondition» mọi UC API (trừ /health)
  └─ JWT hợp lệ HOẶC X-Internal-Service-Key (→ role Admin)

UC-01…UC-03 Đọc
  └─ Authorize AppRoles.All (mọi user đã login + consumer Internal Key)

UC-04 Create
  ├─ Name trim, không rỗng, ≤ 150, unique
  ├─ Description trim, ≤ 255 (có thể rỗng)
  └─ Id = NewGuid(), CreatedAt = UtcNow

UC-05 Update
  ├─ Partial: null field = giữ nguyên
  └─ UpdatedAt = UtcNow

UC-06 Delete
  └─ Hard delete trong TypesDb
     (Contracts có thể giữ TypeItemId mồ côi — không cascade)

UC-07 / UC-08 / UC-09
  └─ Role Admin; import max 10 MB; format .csv / .xlsx
     Headers: Name (bắt buộc), Description

Seed (khởi động, không qua API)
  └─ 4 loại mặc định; NameExists → skip (idempotent, không ghi đè Description)

Không có endpoint by-name
  └─ Consumer lọc Name từ GET /api/types (không phân biệt hoa thường)
```

---

### 8. User Story Mapping

**Persona:** Admin (catalog), ContractsService (consumer nội bộ), User đã login (đọc danh mục).

```text
EPIC: Danh mục loại dữ liệu dùng chung (TypesService)
│
├─ ACTIVITY: Duyệt catalog
│   ├─ US-01  User đã login xem toàn bộ danh sách loại.
│   ├─ US-02  Tìm kiếm / phân trang theo Name hoặc Description.
│   ├─ US-03  Tra cứu theo Id.
│   └─ US-04  Contracts đọc catalog qua Internal Key để validate TypeItemId.
│
├─ ACTIVITY: Quản trị loại
│   ├─ US-05  Admin thêm loại mới (Name unique).
│   ├─ US-06  Admin sửa Name / Description (partial update).
│   ├─ US-07  Admin xóa loại khỏi catalog.
│   └─ US-08  Admin import/export CSV/XLSX (upsert theo Name).
│
├─ ACTIVITY: Khởi tạo hệ thống
│   ├─ US-09  Khi start, tự seed 4 loại mặc định nếu thiếu.
│   └─ US-10  Chạy lại seed không ghi đè Description đã sửa tay.
│
└─ ACTIVITY: Toàn vẹn
    ├─ US-11  Name không rỗng, ≤ 150; Description ≤ 255.
    └─ US-12  Chỉ Admin được ghi; mọi role đã login được đọc.
```

#### MoSCoW

| ID | Story | Priority | Endpoint / cơ chế |
|----|-------|----------|-------------------|
| US-01 | List catalog | Must | `GET /api/types` |
| US-02 | Paged + search | Should | `GET /paged?q=` |
| US-03 | Get by id | Must | `GET /{id}` |
| US-04 | Internal validate | Must | JWT / Internal Key |
| US-05 | Create | Must | `POST /` Admin |
| US-06 | Partial update | Must | `PUT /{id}` |
| US-07 | Delete | Must | `DELETE /{id}` |
| US-08 | Import / Export | Should | `/export`, `/import` |
| US-09 | Seed 4 loại | Must | `TypeSeedService` |
| US-10 | Seed idempotent | Must | `NameExists` skip |
| US-11 | Validate Name | Must | AppService |
| US-12 | Phân quyền API | Must | `AppRoles.Admin` / `All` |

Chưa đáp ứng (backlog): `by-name` endpoint; Code/Category/IsActive; soft delete; cascade / sync khi xóa sang Contracts; subtype theo nhóm (hợp đồng cụ thể…).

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
        C[TypesController]
        S[TypeAppService]
        Seed[TypeSeedService]
        R[TypeRepository]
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
      ├─ AddTypesDatabase → TypesDbContext → TypesDb
      ├─ AddScoped<ITypeRepository, TypeRepository>
      └─ AddScoped<ITypeAppService, TypeAppService>
      ▼
InitializeTypesDatabaseAsync() → EnsureCreated (retry)
TypeSeedService.SeedDefaultTypesAsync()
      └─ tạo từng Name mặc định còn thiếu
      ▼
CORS → Authentication → Authorization → Controllers
GET /health → CanConnectAsync(TypesDb)
```

Không Redis, RabbitMQ hoặc HTTP client ra ngoài. Đây là service catalog độc lập.

### 2. Phân quyền

| Hành động | Role |
|-----------|------|
| List / paged / get by id | `AppRoles.All` (đã login) |
| Create / Update / Delete | Admin |
| Export / Import / Template | Admin |

ContractsService đọc bằng `X-Internal-Service-Key` thông qua cơ chế auth dùng chung.

### 3. Mô hình dữ liệu thực tế

```
TypesDb.Types
      ├─ Id (Guid)
      ├─ Name (unique, max 150)
      ├─ Description (max 255)
      └─ CreatedAt / UpdatedAt
```

Entity hiện **không có** `Code`, `Category`, `Group` hoặc `IsActive`. Danh mục được nhận diện duy nhất bằng `Name`; nếu cần phân nhóm loại hợp đồng/bảo hiểm riêng, schema phải được mở rộng.

### 4. Seed mặc định

Seed idempotent: mỗi startup kiểm `NameExistsAsync`, chỉ thêm item còn thiếu.

| Name | Description |
|------|-------------|
| Loại hợp đồng | Danh mục các loại hợp đồng dùng chung |
| Loại bảo hiểm | Danh mục các loại bảo hiểm |
| Loại bằng cấp | Danh mục bằng cấp / trình độ học vấn |
| Loại chứng chỉ | Danh mục chứng chỉ nghề nghiệp / ngoại ngữ |

Seed không chạy theo điều kiện `Count == 0`, nên vẫn bổ sung item mặc định bị thiếu trong DB đã có dữ liệu.

Lưu ý: đây là bốn mục catalog tổng quát, chưa phải danh sách subtype cụ thể như “Hợp đồng xác định thời hạn”.

### 5. CRUD

```
POST /api/types  (Admin)
      ├─ Name trim, không rỗng, ≤ 150
      ├─ Name unique
      ├─ Description trim, ≤ 255
      └─ Id = NewGuid(), CreatedAt = UtcNow

PUT /api/types/{id}  (Admin)
      ├─ Partial: Name/Description null = giữ nguyên
      ├─ đổi Name → unique (exclude chính nó)
      └─ UpdatedAt = UtcNow

DELETE /api/types/{id}
      └─ Hard delete
```

Không có kiểm tra tham chiếu ngược tới ContractsService. Xóa type đang được `Contract.TypeItemId` sử dụng có thể để lại Guid mồ côi trong ContractsDb.

### 6. Đọc và tìm kiếm

```
GET /api/types                    → OrderBy Name
GET /api/types/paged?page=&pageSize=&q=
      └─ WhereApproximate(Name, Description)
GET /api/types/{id}
```

Không có endpoint `by-name`; `ContractsService.TypesApiClient.GetByNameAsync` tải `GET api/types` rồi lọc Name không phân biệt hoa thường.

### 7. Import / Export

**Headers:** `Name`, `Description`

```
Import (Admin, tối đa 10 MB)
      ├─ Name bắt buộc
      ├─ lookup exact theo Name.Trim()
      ├─ chưa có → CreateAsync
      └─ đã có  → UpdateAsync

Export / Template → TabularIO xlsx|csv
```

Kết quả import: `created`, `updated`, `skipped`, `errors[]`.

### 8. Liên kết ContractsService

```
ContractsService
      │  HttpClient + X-Internal-Service-Key
      ▼
TypesService :5011
      GET api/types/{id} → validate TypeItemId
      GET api/types      → TypeItemId→Name map / GetByName khi import
```

ContractsDb chỉ lưu `TypeItemId`; `TypeItemName` được enrich khi trả DTO. Vì vậy đổi Name tại TypesService được phản ánh ở lần đọc Contract tiếp theo.

### 9. Phân loại lỗi

| Trường hợp | HTTP |
|------------|------|
| JWT thiếu / invalid | `401` |
| Không phải Admin khi ghi | `403` |
| Không tìm thấy type | `404` |
| Name trống/trùng/quá dài, Description quá dài | `400` |
| File import rỗng hoặc sai định dạng | `400` |
| Health không kết nối DB | `503` |

---

## Chi tiết từng file & biến / trường

### `Program.cs`

| Thành phần | Việc |
|------------|------|
| `EnvLoader.Load()` | Đọc `.env` |
| `AddTypesDatabase` | Đăng ký TypesDb |
| Repository / AppService | Scoped DI |
| `SeedDefaultTypesAsync` | Seed sau khi DB sẵn sàng |
| `/health` | Trạng thái service + DB |

### `Controllers/TypesController.cs`

| Action | Route | Việc |
|--------|-------|------|
| `GetAll` | `GET /api/types` | Toàn bộ catalog |
| `GetPaged` | `GET /paged` | Phân trang + q |
| `GetById` | `GET /{id:guid}` | Chi tiết |
| `Create` / `Update` / `Delete` | Admin | CRUD |
| Export / Import / Template | Admin | CSV/XLSX |

### `Entities/CatalogType.cs`

| Field | Ý nghĩa |
|-------|---------|
| `Id` | Guid PK; được Contracts lưu làm TypeItemId |
| `Name` | Tên unique |
| `Description` | Mô tả |
| `CreatedAt` / `UpdatedAt` | UTC |

### `Dto/TypeDtos.cs`

| Record | Trường |
|--------|--------|
| `TypeDto` | Id, Name, Description, timestamps |
| `CreateTypeDto` | Name, Description? |
| `UpdateTypeDto` | Name?, Description?; null = không đổi |

### `Data/TypesDbContext.cs`

| Cấu hình | Việc |
|----------|------|
| Table `Types` | Mapping CatalogType |
| Unique index `Name` | Chống trùng |
| Max lengths | Name 150, Description 255 |
| Timestamps | `datetime2(7)` |

### `Data/DatabaseBootstrap.cs`

`ServiceDatabase.Types` → `TypesDb`; khởi tạo qua `InitializeServiceDatabaseAsync`.

### `Repositories/ITypeRepository.cs`

Contract: list/paged/search, get by ID/Name, unique check, CRUD và count.

### `Repositories/TypeRepository.cs`

| Method | Cơ chế |
|--------|--------|
| `GetAll/GetPaged/SearchAll` | AsNoTracking, OrderBy Name |
| `ApplySearch` | Approximate Name + Description |
| `GetByName/NameExists` | Exact Name |
| `Add/Update/Delete` | EF Core + SaveChanges |
| `CountAsync` | Tổng số type |

### `Services/TypeAppService.cs`

| Thành viên | Việc |
|------------|------|
| `ImportHeaders` | Name, Description |
| `Create/Update` | Validate length + unique Name |
| `Delete` | Hard delete |
| `ImportAsync` | Upsert theo Name |
| `ExportAsync` | Search rồi ghi tabular |
| `ToDto` | Entity → DTO |

### `Services/TypeSeedService.cs`

Lặp bốn mục mặc định, skip Name đã tồn tại, tạo phần còn thiếu và ghi số lượng ra console.

### `Properties/launchSettings.json`

`applicationUrl`: `http://localhost:5011`.

Chi tiết kiến trúc chung: [`../README.md`](../README.md).
