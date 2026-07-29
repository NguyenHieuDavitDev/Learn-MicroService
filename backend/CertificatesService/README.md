# CertificatesService

Chứng chỉ gắn nhân sự. Port **5014** → **CertificatesDb**. Gateway: `/api/certificates`.

## Cấu trúc thư mục

```
CertificatesService/
├── CertificatesService.csproj
├── Program.cs
├── appsettings.json
├── README.md
├── Controllers/
│   └── CertificatesController.cs   ← api/certificates (+ expiring, import/export)
├── Dto/
│   └── CertificateDtos.cs          ← CertificateDto, Create/Update, CertificateLabels
├── Entities/
│   └── Certificate.cs              ← Entity + CertificateType enum
├── Data/
│   ├── CertificatesDbContext.cs
│   └── DatabaseBootstrap.cs        ← CertificatesDb, EnsureCreated
├── Repositories/
│   ├── ICertificateRepository.cs
│   └── CertificateRepository.cs    ← filter, search, expiring, unique số CC
├── Services/
│   └── CertificateAppService.cs    ← validate, CRUD, import/export, map DTO
├── Messaging/
│   └── UsersApiClient.cs           ← HTTP → UsersService :5005
└── Properties/
    └── launchSettings.json         ← Port 5014
```

## Luồng tổng

`Controller` → `CertificateAppService` → `CertificateRepository` → `CertificatesDb`  
Validate / enrich nhân sự: `UsersApiClient` → UsersService (`:5005`).

---

## Phân tích Class Diagram

Ký hiệu visibility: `+` public · `-` private · `#` protected · `~` internal · «interface» / «record» / «enumeration» / «static».

### Sơ đồ tổng quan (Mermaid)

```mermaid
classDiagram
    direction TB

    class CertificatesController {
        -ICertificateAppService _certificates
        +GetAll(Guid?, byte?) IActionResult
        +GetPaged(...) ActionResult
        +Export(...) IActionResult
        +ImportTemplate(string) IActionResult
        +Import(IFormFile, string?) ActionResult
        +GetExpiring(int) IActionResult
        +GetById(Guid) IActionResult
        +Create(CreateCertificateDto) IActionResult
        +Update(Guid, UpdateCertificateDto) IActionResult
        +Delete(Guid) IActionResult
        -ResolveFormat(string, string?) TabularFormat$
    }

    class ICertificateAppService {
        <<interface>>
        +GetAllAsync(Guid?, byte?)
        +GetPagedAsync(PagedQuery, Guid?, byte?, int?)
        +ExportAsync(...)
        +GetImportTemplateAsync(TabularFormat)
        +ImportAsync(Stream, TabularFormat)
        +GetExpiringAsync(int)
        +GetByIdAsync(Guid)
        +CreateAsync(CreateCertificateDto)
        +UpdateAsync(Guid, UpdateCertificateDto)
        +DeleteAsync(Guid)
    }

    class CertificateAppService {
        +ImportHeaders string[]$
        -ExpiringSoonDays int$
        -ICertificateRepository _certificates
        -IUsersApiClient _users
        -ValidateAsync(...)
        -MapListAsync(List~Certificate~)
        -MapOneAsync(Certificate)
        -NormalizeNumber(string?)$
        -ToDto(Certificate, string?)$
        -ParseByte(string?, byte)$
    }

    class ICertificateRepository {
        <<interface>>
        +GetPagedAsync(...)
        +SearchAllAsync(...)
        +GetAllAsync(Guid?, byte?)
        +GetExpiringAsync(int)
        +GetByIdAsync(Guid)
        +GetByNumberAsync(string)
        +NumberExistsAsync(string, Guid?)
        +AddAsync(Certificate)
        +UpdateAsync(Certificate)
        +DeleteAsync(Guid)
    }

    class CertificateRepository {
        -CertificatesDbContext _db
        -ApplyFilters(...)$
        -ApplySearch(IQueryable, string?)$
    }

    class Certificate {
        +Guid Id
        +Guid StaffId
        +string CertificateName
        +string CertificateNumber
        +CertificateType CertificateType
        +string IssuedBy
        +DateOnly IssuedDate
        +DateOnly? ExpiryDate
        +string? FileUrl
        +DateTime CreatedAt
    }

    class CertificateType {
        <<enumeration>>
        Professional = 1
        Language = 2
        It = 3
        SoftSkill = 4
        Other = 5
    }

    class CertificatesDbContext {
        +DbSet~Certificate~ Certificates
        #OnModelCreating(ModelBuilder)
    }

    class DatabaseBootstrap {
        <<static>>
        +ServiceDatabase Database$
        +string DatabaseName$
        +AddCertificatesDatabase()*
        +InitializeCertificatesDatabaseAsync()*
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

    class CertificateDto {
        <<record>>
        +Guid Id
        +Guid StaffId
        +string? StaffFullName
        +int? DaysUntilExpiry
        +bool IsExpiringSoon
        +bool IsExpired
    }

    class CreateCertificateDto {
        <<record>>
        +Guid StaffId
        +string CertificateName
        +string CertificateNumber
        +byte CertificateType
    }

    class UpdateCertificateDto {
        <<record>>
        +Guid StaffId
        +string CertificateName
        +string CertificateNumber
        +byte CertificateType
    }

    class CertificateLabels {
        <<static>>
        +TypeOf(CertificateType) string$
        +IsValidType(byte) bool$
    }

    CertificatesController --> ICertificateAppService : dependency
    ICertificateAppService <|.. CertificateAppService : realization
    CertificateAppService --> ICertificateRepository : uses
    CertificateAppService --> IUsersApiClient : uses
    CertificateAppService ..> Certificate : creates
    CertificateAppService ..> CertificateDto : maps
    CertificateAppService ..> CertificateLabels : uses
    ICertificateRepository <|.. CertificateRepository : realization
    CertificateRepository --> CertificatesDbContext : uses
    CertificatesDbContext "1" --> "*" Certificate : manages
    Certificate --> CertificateType : typed by
    DatabaseBootstrap ..> CertificatesDbContext : configures
    IUsersApiClient <|.. UsersApiClient : realization
    UsersApiClient ..> ExternalUserDto : deserializes
    CertificatesController ..> CreateCertificateDto : receives
    CertificatesController ..> CertificateDto : returns
```

### Quan hệ tổng hợp

| Quan hệ (UML) | Từ → Đến | Ý nghĩa |
|---------------|----------|---------|
| **Dependency** | `CertificatesController` → `ICertificateAppService` | Controller ủy thác CRUD / import-export |
| **Realization** | `CertificateAppService` → `ICertificateAppService` | Application service |
| **Realization** | `CertificateRepository` → `ICertificateRepository` | Persist entity |
| **Realization** | `UsersApiClient` → `IUsersApiClient` | HTTP sang UsersService |
| **Association (EF)** | `CertificatesDbContext` → `Certificate` | 1 context quản lý N bản ghi |
| **Dependency** | `CertificateAppService` → `Certificate` | Tạo / cập nhật / map |
| **Dependency** | `CertificateAppService` → `IUsersApiClient` | Validate `StaffId`, enrich tên, import theo username |
| **Dependency** | Entity → `CertificateType` | Enum TINYINT 1–5 |
| **Dependency (DTO)** | Controller/Service ↔ DTO | Request/Response |
| **Uses (Shared)** | Controller → `CanManageStaff` / `AppRoles` | Phân quyền chủ sở hữu hoặc Admin |
| **Uses (Shared)** | AppService → `TabularIO` / `PagedQuery` | Import-export & phân trang |
| **Generalization** | `CertificatesController` → `ControllerBase` | ASP.NET |
| **Generalization** | `CertificatesDbContext` → `DbContext` | EF Core |

---

### 1. `CertificatesController` — Presentation

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `CertificatesController` |
| **Namespace** | `CertificatesService.Controllers` |
| **Kế thừa** | `ControllerBase` |
| **Stereotype** | `[ApiController]`, `[Route("api/certificates")]`, `[Authorize]` |

**Thuộc tính**

| Visibility | Tên | Kiểu | Ghi chú |
|------------|-----|------|---------|
| `-` private readonly | `_certificates` | `ICertificateAppService` | DI constructor |

**Phương thức**

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `+` | `GetAll(Guid? staffId, byte? certificateType)` | List; non-Admin ép `staffId = me` |
| `+` | `GetPaged(...)` | Phân trang + `q` + filters |
| `+` | `Export(format, q, filters)` | Admin — file xlsx/csv |
| `+` | `ImportTemplate(format)` | Admin — file mẫu |
| `+` | `Import(IFormFile, format?)` | Admin — ≤ 10 MB |
| `+` | `GetExpiring(int days)` | Sắp hết hạn; non-Admin filter self |
| `+` | `GetById(Guid id)` | + `CanManageStaff` |
| `+` | `Create(CreateCertificateDto)` | + `CanManageStaff(StaffId)` |
| `+` | `Update(Guid, UpdateCertificateDto)` | Check staff cũ **và** mới |
| `+` | `Delete(Guid id)` | Hard delete + ownership |
| `-` static | `ResolveFormat(fileName, format?)` | Query format hoặc suy từ `.csv`/`.xlsx` |

**Mối quan hệ**

- **Dependency** → `ICertificateAppService`.
- **Dependency** → DTO + Shared (`AppRoles`, `CanManageStaff`, `TabularFormatParser`, `PagedQuery`).
- **Không** gọi Repository / DbContext trực tiếp.

---

### 2. `ICertificateAppService` / `CertificateAppService` — Application

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `ICertificateAppService` («interface»), `CertificateAppService` |
| **Namespace** | `CertificatesService.Services` |

**Thuộc tính `CertificateAppService`**

| Visibility | Tên | Kiểu | Ghi chú |
|------------|-----|------|---------|
| `+` static readonly | `ImportHeaders` | `string[]` | Cột CSV/XLSX cố định |
| `-` const | `ExpiringSoonDays` | `int` | `30` — ngưỡng `IsExpiringSoon` |
| `-` private readonly | `_certificates` | `ICertificateRepository` | Persist |
| `-` private readonly | `_users` | `IUsersApiClient` | Validate / enrich staff |

**Phương thức public (interface)**

| Visibility | Signature | Kết quả |
|------------|-----------|---------|
| `+` | `GetAllAsync(staffId?, certificateType?)` | `List<CertificateDto>` |
| `+` | `GetPagedAsync(PagedQuery, …)` | `PagedResultDto<CertificateDto>` |
| `+` | `ExportAsync(q, format, filters)` | `byte[]` tabular |
| `+` | `GetImportTemplateAsync(format)` | `byte[]` template |
| `+` | `ImportAsync(Stream, format)` | `ImportResult` |
| `+` | `GetExpiringAsync(withinDays)` | List sắp hết hạn (clamp 1–365) |
| `+` | `GetByIdAsync(Guid)` | `(CertificateDto?, Error?)` |
| `+` | `CreateAsync(CreateCertificateDto)` | Validate → persist → map |
| `+` | `UpdateAsync(Guid, UpdateCertificateDto)` | Validate (excludeId) → update |
| `+` | `DeleteAsync(Guid)` | `(bool, Error?)` |

**Phương thức private**

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `-` | `ValidateAsync(staffId, name, number, type, …)` | Staff tồn tại, unique số CC, type 1–5, ngày, độ dài |
| `-` | `MapListAsync(List<Certificate>)` | `GetNameMapAsync` → DTO |
| `-` | `MapOneAsync(Certificate)` | `GetById` user → DTO |
| `-` static | `NormalizeNumber(string?)` | Trim + Upper; max 50 |
| `-` static | `ToDto(Certificate, staffName?)` | Computed expiry flags |
| `-` static | `ParseByte(string?, fallback)` | Import type |

**Mối quan hệ**

- **Realization** → `ICertificateAppService`.
- **Uses** → `ICertificateRepository`, `IUsersApiClient`, `CertificateLabels`, Shared `TabularIO`.
- **Creates** → `Certificate`.
- **Maps to** → `CertificateDto`.
- **Được dùng bởi** → `CertificatesController`.

---

### 3. `Certificate` / `CertificateType` — Entity & Enum

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `Certificate`, `CertificateType` |
| **Namespace** | `CertificatesService.Entities` |

**Thuộc tính `Certificate`**

| Visibility | Tên | Kiểu | Ghi chú |
|------------|-----|------|---------|
| `+` | `Id` | `Guid` | PK |
| `+` | `StaffId` | `Guid` | Logic → Users (không FK cross-DB) |
| `+` | `CertificateName` | `string` | max 150 |
| `+` | `CertificateNumber` | `string` | max 50, uppercase, indexed |
| `+` | `CertificateType` | `CertificateType` | byte 1–5 |
| `+` | `IssuedBy` | `string` | max 150 |
| `+` | `IssuedDate` | `DateOnly` | Ngày cấp |
| `+` | `ExpiryDate` | `DateOnly?` | null = không hạn |
| `+` | `FileUrl` | `string?` | max 255 |
| `+` | `CreatedAt` | `DateTime` | UTC |

**Phương thức**: không có method nghiệp vụ (anemic entity).

**Enum `CertificateType`**

| Literal | Value | Nhãn (`CertificateLabels`) |
|---------|-------|----------------------------|
| `Professional` | 1 | Chuyên môn / nghề |
| `Language` | 2 | Ngoại ngữ |
| `It` | 3 | Tin học |
| `SoftSkill` | 4 | Kỹ năng mềm |
| `Other` | 5 | Khác |

**Mối quan hệ**: managed by `CertificatesDbContext`; typed by `CertificateType`; operated by Repository / AppService.

---

### 4. `ICertificateRepository` / `CertificateRepository` — Persistence

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `ICertificateRepository`, `CertificateRepository` |
| **Namespace** | `CertificatesService.Repositories` |

**Thuộc tính**

| Visibility | Tên | Kiểu |
|------------|-----|------|
| `-` private readonly | `_db` | `CertificatesDbContext` |

**Phương thức public**

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `+` | `GetAllAsync` / `GetPagedAsync` / `SearchAllAsync` | Filter + search |
| `+` | `GetExpiringAsync(withinDays)` | `ExpiryDate ∈ [today, today+days]` |
| `+` | `GetByIdAsync` / `GetByNumberAsync` | Lookup |
| `+` | `NumberExistsAsync(number, excludeId?)` | Unique check |
| `+` | `AddAsync` / `UpdateAsync` / `DeleteAsync` | CUD |

**Phương thức private static**

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `-` | `ApplyFilters(query, staffId, type, expiringDays?)` | WHERE filters |
| `-` | `ApplySearch(query, q)` | `WhereApproximate` Name/Number/IssuedBy |

**Mối quan hệ**: Realization interface; Association → `CertificatesDbContext`; Operates on `Certificate`.

---

### 5. `CertificatesDbContext` / `DatabaseBootstrap`

| Class | Visibility members | Quan hệ |
|-------|-------------------|---------|
| `CertificatesDbContext` | `+ Certificates : DbSet<Certificate>`; `# OnModelCreating` (indexes StaffId, Number, ExpiryDate, composite) | Extends `DbContext`; manages `Certificate` |
| `DatabaseBootstrap` «static» | `+ Database`, `+ DatabaseName`; `+ AddCertificatesDatabase`; `+ InitializeCertificatesDatabaseAsync` | Configures context → `CertificatesDb` |

---

### 6. `IUsersApiClient` / `UsersApiClient` — Messaging

| Visibility | Thành viên | HTTP / hành vi |
|------------|------------|----------------|
| `-` | `_http : HttpClient` | Base `:5005` + Internal Key |
| `+` | `GetByIdAsync(Guid)` | `GET api/users/{id}` |
| `+` | `GetAllAsync()` | `GET api/users` |
| `+` | `GetByUsernameAsync(string)` | Filter GetAll (ignore case) |
| `+` | `GetNameMapAsync()` | `Id → FullName` |
| «record» | `ExternalUserDto` | Id, Username, FullName, Email? |

Lỗi HTTP → `null` / `[]` (không throw).

---

### 7. DTO layer (`CertificateDtos.cs`)

| Class Name | Stereotype | Attributes chính | Operations | Quan hệ |
|------------|------------|------------------|------------|---------|
| `CertificateDto` | «record» | Id, StaffId, StaffFullName, Name, Number, Type, TypeLabel, IssuedBy, dates, FileUrl, DaysUntilExpiry, IsExpiringSoon, IsExpired, CreatedAt | — | Output API |
| `CreateCertificateDto` | «record» | StaffId, Name, Number, Type, IssuedBy, IssuedDate, ExpiryDate, FileUrl | — | Input Create |
| `UpdateCertificateDto` | «record» | (giống Create) | — | Input Update |
| `CertificateLabels` | «static» | — | `+ TypeOf`, `+ IsValidType` | Dùng bởi AppService |

**Visibility**: toàn bộ primary ctor / static methods là `+` public.

---

### Ma trận phụ thuộc (tóm tắt)

```
┌───────────────────────┐
│ CertificatesController│
└───────────┬───────────┘
            │ «dependency»
            ▼
┌───────────────────────┐
│ ICertificateAppService│◁···· CertificateAppService
└───────────────────────┘              │
                     ┌─────────────────┼─────────────────┐
                     ▼                 ▼                 ▼
            ICertificateRepository  IUsersApiClient   CertificateLabels
                     │                 │
                     ▼                 ▼
            CertificateRepository  UsersApiClient → UsersService
                     │
                     ▼
            CertificatesDbContext ──▶ Certificate : CertificateType
                     ▲
             DatabaseBootstrap
```

---

## Các sơ đồ phân tích (UML & User Story)

### 1. Sơ đồ Trình tự — Sequence Diagram

#### 1.1 Tạo chứng chỉ (`POST /api/certificates`)

```mermaid
sequenceDiagram
    autonumber
    actor User as Nhân viên / Admin
    participant GW as Gateway :5000
    participant C as CertificatesController
    participant S as CertificateAppService
    participant U as UsersApiClient
    participant US as UsersService :5005
    participant R as CertificateRepository
    participant DB as CertificatesDb

    User->>GW: POST /api/certificates + JWT + CreateCertificateDto
    GW->>C: forward
    C->>C: CanManageStaff(dto.StaffId)?
    alt Không phải chủ / không Admin
        C-->>User: 403 Forbid
    else OK
        C->>S: CreateAsync(dto)
        S->>U: GetByIdAsync(StaffId)
        U->>US: GET api/users/{id}
        US-->>U: ExternalUserDto | null
        alt Staff không tồn tại / validate fail
            S-->>C: (null, error) → 400
        else Hợp lệ
            S->>R: NumberExistsAsync(number)
            R->>DB: SELECT
            S->>R: AddAsync(Certificate)
            R->>DB: INSERT
            S->>U: GetByIdAsync (enrich FullName)
            S-->>C: CertificateDto
            C-->>User: 201 Created
        end
    end
```

#### 1.2 Danh sách phân trang (`GET /api/certificates/paged`)

```mermaid
sequenceDiagram
    autonumber
    actor Client
    participant C as CertificatesController
    participant S as CertificateAppService
    participant R as CertificateRepository
    participant U as UsersApiClient

    Client->>C: GET paged?page&pageSize&q&filters + JWT
    alt Non-Admin
        C->>C: staffId := GetUserId()
    end
    C->>S: GetPagedAsync(query, staffId, type, expiringDays)
    S->>R: GetPagedAsync (ApplyFilters + ApplySearch)
    R-->>S: items, total
    S->>U: GetNameMapAsync()
    U-->>S: Id → FullName
    S->>S: ToDto (DaysUntilExpiry, IsExpired, IsExpiringSoon)
    S-->>Client: 200 PagedResultDto
```

#### 1.3 Import hàng loạt — Admin (`POST /api/certificates/import`)

```mermaid
sequenceDiagram
    autonumber
    actor Admin
    participant C as CertificatesController
    participant S as CertificateAppService
    participant U as UsersApiClient
    participant R as CertificateRepository

    Admin->>C: multipart file (.xlsx/.csv)
    C->>C: ResolveFormat + size check
    C->>S: ImportAsync(stream, format)
    loop Mỗi dòng
        S->>S: TabularIO đọc cột bắt buộc
        S->>U: GetByUsernameAsync(StaffUsername)
        alt Không tìm thấy user / lỗi parse
            S->>S: errors.Add(ImportRowError)
        else OK
            S->>R: GetByNumberAsync(normalized)
            alt Chưa có số CC
                S->>S: CreateAsync(...)
            else Đã có
                S->>S: UpdateAsync(...)
            end
        end
    end
    S-->>Admin: 200 ImportResult {created, updated, skipped, errors}
```

---

### 2. Sơ đồ Hoạt động — Activity Diagram

#### 2.1 Tạo / cập nhật chứng chỉ

```mermaid
flowchart TD
    A([Bắt đầu Create/Update]) --> B{JWT hợp lệ?}
    B -->|Không| Z0([401])
    B -->|Có| C{CanManageStaff<br/>StaffId?}
    C -->|Không| Z1([403 Forbid])
    C -->|Có| D[ValidateAsync]
    D --> E{StaffId tồn tại<br/>trên Users?}
    E -->|Không| Z2([400])
    E -->|Có| F{Name 1–150<br/>Number unique Upper<br/>Type 1–5<br/>Expiry ≥ Issued<br/>URL ≤ 255?}
    F -->|Fail| Z2
    F -->|OK| G{Create hay Update?}
    G -->|Create| H[new Certificate + AddAsync]
    G -->|Update| I[Gán field + UpdateAsync]
    H --> J[MapOneAsync → CertificateDto]
    I --> J
    J --> K([201 / 200 OK])
```

#### 2.2 Cảnh báo sắp hết hạn

```mermaid
flowchart TD
    A([GET /expiring?days]) --> B[Clamp days 1..365]
    B --> C[Repo: ExpiryDate trong khoảng today..today+days]
    C --> D[MapListAsync + tên nhân sự]
    D --> E{Role Admin?}
    E -->|Có| F([200 toàn bộ list])
    E -->|Không| G[Filter StaffId == me]
    G --> H([200 list của tôi])
```

#### 2.3 Phân quyền đọc danh sách

```mermaid
flowchart TD
    A([GET list / paged]) --> B{Is Admin?}
    B -->|Có| C[Giữ staffId query tùy chọn]
    B -->|Không| D[staffId := me]
    C --> E[Repository filter + search]
    D --> E
    E --> F[Enrich StaffFullName]
    F --> G([200])
```

---

### 3. Sơ đồ Trạng thái — State Machine Diagram (`Certificate` theo hạn)

Trạng thái **tính** từ `ExpiryDate` so với `today` (UTC DateOnly) — không lưu cột status riêng. Xóa = hard delete.

```mermaid
stateDiagram-v2
    [*] --> Drafting: CreateAsync bắt đầu

    Drafting --> Persisted: Validate OK + INSERT
    Drafting --> [*]: Validate fail (không lưu)

    state Persisted {
        [*] --> NoExpiry: ExpiryDate = null
        [*] --> Valid: ExpiryDate >= today\n& DaysUntilExpiry > 30
        [*] --> ExpiringSoon: 0 ≤ DaysUntilExpiry ≤ 30
        [*] --> Expired: ExpiryDate < today

        Valid --> ExpiringSoon: thời gian trôi\n(còn ≤ 30 ngày)
        ExpiringSoon --> Expired: quá ExpiryDate
        NoExpiry --> NoExpiry: luôn còn hiệu lực\n(theo nghiệp vụ ngày)
        Valid --> Valid: Update đổi hạn xa hơn
        Expired --> Valid: Update gia hạn ExpiryDate
        ExpiringSoon --> Valid: Update gia hạn
        NoExpiry --> Valid: Update gắn ExpiryDate
        Valid --> NoExpiry: Update xóa ExpiryDate
    }

    Persisted --> [*]: DeleteAsync (hard delete)
    Persisted --> Persisted: UpdateAsync (đổi field / StaffId)
```

| Trạng thái (view) | Điều kiện | Field DTO |
|-------------------|-----------|-----------|
| **NoExpiry** | `ExpiryDate == null` | `DaysUntilExpiry = null`, flags false |
| **Valid** | còn hạn & > 30 ngày | `IsExpiringSoon=false`, `IsExpired=false` |
| **ExpiringSoon** | còn hạn & ≤ 30 ngày | `IsExpiringSoon=true` |
| **Expired** | `ExpiryDate < today` | `IsExpired=true` |
| **Deleted** | đã `DeleteAsync` | Không còn trong DB |

---

### 4. Sơ đồ Triển khai — Deployment Diagram

```mermaid
flowchart TB
    subgraph ClientNode["Nút Client"]
        Browser["Web / SPA / CV Profile"]
    end

    subgraph EdgeNode["Nút Edge"]
        GW["Gateway YARP :5000<br/>/api/certificates/**"]
    end

    subgraph AppNodes["Nút Application"]
        Cert["«artifact» CertificatesService.dll<br/>Kestrel :5014"]
        Users["«artifact» UsersService.dll<br/>Kestrel :5005"]
    end

    subgraph DataNodes["Nút Data"]
        CertDb[("SQL Server<br/>CertificatesDb<br/>Table: Certificates")]
        UsersDb[("SQL Server<br/>UsersDb")]
    end

    Browser -->|"JWT Bearer"| GW
    GW -->|"certificates-cluster"| Cert
    Cert -->|"HTTP + InternalServiceKey"| Users
    Cert -->|"EF Core"| CertDb
    Users --> UsersDb
```

| Node / Artifact | Cổng / tài nguyên |
|-----------------|-------------------|
| Gateway | `:5000` → CertificatesService |
| CertificatesService | `:5014` |
| UsersService | `:5005` (`USERS_SERVICE_URL`) |
| CertificatesDb | SQL — bảng `Certificates` |
| Shared | JWT middleware, ImportExport, Pagination, Search |

**Không** dùng Redis / MassTransit trong service này.

---

### 5. Sơ đồ Thành phần — Component Diagram

```mermaid
flowchart TB
    subgraph Ext["External"]
        FE[Frontend]
        GW[Gateway]
        US[UsersService]
        SQL[(CertificatesDb)]
    end

    subgraph CertificatesService["«component» CertificatesService"]
        API["«component» API<br/>CertificatesController"]
        App["«component» Application<br/>CertificateAppService"]
        Msg["«component» Messaging<br/>UsersApiClient"]
        Dal["«component» Persistence<br/>CertificateRepository<br/>CertificatesDbContext"]
        Dto["«component» Contracts<br/>CertificateDtos + Labels"]
        Ent["«component» Domain model<br/>Certificate + CertificateType"]
    end

    subgraph SharedComp["«component» Shared"]
        Jwt[JWT / AppRoles / CanManageStaff]
        Tab[TabularIO ImportExport]
        Page[Pagination / Search]
    end

    FE --> GW --> API
    API --> App
    API -.-> Jwt
    API -.-> Dto
    App --> Dal
    App --> Msg
    App -.-> Tab
    App -.-> Dto
    App -.-> Ent
    Dal --> Ent
    Dal --> SQL
    Dal -.-> Page
    Msg --> US
```

| Thành phần | Trách nhiệm |
|------------|-------------|
| **API** | HTTP, role, ownership (`CanManageStaff`) |
| **Application** | Validate, CRUD, import/export, map DTO + expiry flags |
| **Messaging** | Resolve StaffId / username / FullName từ Users |
| **Persistence** | Filter, search, unique số CC, CUD |
| **Contracts / Domain** | DTO + entity + enum loại chứng chỉ |

---

### 6. Sơ đồ Đối tượng — Object Diagram (snapshot)

Sau khi Admin tạo chứng chỉ ngoại ngữ cho nhân viên `nguyenvana`; hôm nay còn 15 ngày hết hạn.

```mermaid
classDiagram
    direction LR

    class createDto {
        <<object : CreateCertificateDto>>
        StaffId = b2c3...
        CertificateName = "IELTS Academic"
        CertificateNumber = "IELTS-2024-001"
        CertificateType = 2
        IssuedDate = 2024-06-01
        ExpiryDate = today+15d
    }

    class ctrl {
        <<object : CertificatesController>>
        _certificates = appSvc
    }

    class appSvc {
        <<object : CertificateAppService>>
        ExpiringSoonDays = 30
    }

    class cert1 {
        <<object : Certificate>>
        Id = e7f8...
        StaffId = b2c3...
        CertificateNumber = "IELTS-2024-001"
        CertificateType = Language
        ExpiryDate = today+15d
        RevokedAt_N_A = "N/A — no revoke field"
    }

    class extUser {
        <<object : ExternalUserDto>>
        Id = b2c3...
        Username = "nguyenvana"
        FullName = "Nguyễn Văn A"
    }

    class dto1 {
        <<object : CertificateDto>>
        Id = e7f8...
        StaffFullName = "Nguyễn Văn A"
        CertificateTypeLabel = "Ngoại ngữ"
        DaysUntilExpiry = 15
        IsExpiringSoon = true
        IsExpired = false
    }

    createDto --> ctrl : body
    ctrl --> appSvc : CreateAsync
    appSvc --> extUser : validate StaffId
    appSvc --> cert1 : persists
    appSvc --> dto1 : returns
    cert1 ..> dto1 : maps
    cert1 ..> extUser : StaffId links
```

| Object | Điểm nổi bật |
|--------|----------------|
| `cert1` | Số CC đã uppercase; không FK SQL tới Users |
| `dto1` | `IsExpiringSoon=true` vì ≤ 30 ngày |
| `extUser` | Chỉ dùng lúc validate/enrich — không lưu trong CertificatesDb |

---

### 7. Sơ đồ Use Case — Use Case Diagram

**Hệ thống:** CertificatesService (chứng chỉ nhân sự, cảnh báo hết hạn, import/export)  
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

    subgraph System["«system» CertificatesService"]
        UC01(["UC-01 Xem danh sách chứng chỉ"])
        UC02(["UC-02 Xem phân trang / lọc / tìm kiếm"])
        UC03(["UC-03 Xem chứng chỉ sắp hết hạn"])
        UC04(["UC-04 Xem chi tiết theo Id"])
        UC05(["UC-05 Tạo chứng chỉ"])
        UC06(["UC-06 Cập nhật chứng chỉ"])
        UC07(["UC-07 Xóa chứng chỉ"])
        UC08(["UC-08 Export CSV/XLSX"])
        UC09(["UC-09 Tải template import"])
        UC10(["UC-10 Import upsert chứng chỉ"])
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

    UC01 -.->|«include» enrich StaffFullName| Users
    UC02 -.->|«include» enrich StaffFullName| Users
    UC03 -.->|«include» enrich StaffFullName| Users
    UC04 -.->|«include» enrich StaffFullName| Users
    UC05 -.->|«include» validate StaffId| Users
    UC06 -.->|«include» validate StaffId| Users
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
    Admin(["Admin"])

    subgraph SelfPkg["Gói: Self / chứng chỉ của tôi"]
        S1([List / paged của tôi])
        S2([Chi tiết CC của tôi])
        S3([Tạo / sửa / xóa CC của tôi])
        S4([Cảnh báo sắp hết hạn])
    end

    subgraph AdminPkg["Gói: Quản trị"]
        A1([Xem mọi chứng chỉ])
        A2([CRUD hộ nhân viên])
        A3([Import / Export / Template])
    end

    subgraph Computed["Gói: Computed DTO"]
        C1([DaysUntilExpiry / IsExpired])
        C2([IsExpiringSoon ≤ 30 ngày])
        C3([CertificateTypeLabel 1–5])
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
| **Nhân viên** | Primary | JWT đã login; chỉ thao tác chứng chỉ `StaffId == sub` (`CanManageStaff`); list/paged/expiring ép `staffId=me` |
| **Admin** | Primary | Role `Admin`; xem mọi CC; CRUD hộ; import/export/template |
| **UsersService** | Supporting | Validate `StaffId`; enrich `StaffFullName`; resolve `StaffUsername` khi import; map Username khi export |
| **Gateway / Auth** *(ngầm)* | Supporting | JWT edge; tiền điều kiện mọi UC API (trừ `/health`) |

### 7.4 Danh sách Use Case

| ID | Use Case | Actor chính | Include / Extend | API |
|----|----------|-------------|------------------|-----|
| UC-01 | Xem danh sách chứng chỉ | Nhân viên, Admin | Non-Admin ép `staffId=me`; include enrich StaffFullName | `GET /api/certificates` |
| UC-02 | Xem phân trang / lọc / tìm | Nhân viên, Admin | filter type, expiringDays, `q`; Non-Admin ép `staffId=me` | `GET /api/certificates/paged` |
| UC-03 | Xem CC sắp hết hạn | Nhân viên, Admin | ExpiryDate ∈ [today, today+N]; Non-Admin lọc `StaffId==me` | `GET /api/certificates/expiring` |
| UC-04 | Xem chi tiết theo Id | Chủ sở hữu / Admin | `CanManageStaff(StaffId)` | `GET /api/certificates/{id}` |
| UC-05 | Tạo chứng chỉ | Nhân viên, Admin | validate Users; `CanManageStaff(StaffId)`; Number unique Upper | `POST /api/certificates` |
| UC-06 | Cập nhật chứng chỉ | Chủ sở hữu / Admin | `CanManageStaff` StaffId cũ & mới; Number unique trừ chính nó | `PUT /api/certificates/{id}` |
| UC-07 | Xóa chứng chỉ | Chủ sở hữu / Admin | `CanManageStaff(StaffId)` | `DELETE /api/certificates/{id}` |
| UC-08 | Export CSV/XLSX | Admin | map StaffId → Username | `GET /api/certificates/export` |
| UC-09 | Tải template import | Admin | headers `ImportHeaders` | `GET /api/certificates/import-template` |
| UC-10 | Import upsert | Admin | upsert theo `CertificateNumber`; resolve StaffUsername | `POST /api/certificates/import` |
| UC-11 | Health check | Hệ thống / Ops | kiểm tra `CertificatesDb` | `GET /health` |

### 7.5 Quan hệ Include / Extend

| Quan hệ | Từ → Đến | Ý nghĩa |
|---------|----------|---------|
| «include» | UC-01…UC-04 → Enrich DTO | StaffFullName từ Users; DaysUntilExpiry / IsExpired / IsExpiringSoon |
| «include» | UC-05, UC-06 → Validate Users | StaffId phải tồn tại qua UsersApiClient |
| «include» | UC-05, UC-06 → Normalize Number | CertificateNumber trim + ToUpperInvariant, unique |
| «include» | UC-10 → UC-05 hoặc UC-06 | Upsert theo `CertificateNumber` uppercase |
| «include» | UC-10 → Resolve StaffUsername | Users GetByUsername → StaffId |
| «include» | UC-08 → Map Username | Users GetAll → StaffId → Username |
| «extend» | UC-02 ← filter expiringDays | Lọc CC có ExpiryDate trong N ngày khi query paged |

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
  ├─ CertificateNumber trim + Upper, ≤ 50, unique
  ├─ CertificateName 1–150; IssuedBy ≤ 150; FileUrl ≤ 255
  ├─ CertificateType ∈ 1..5
  ├─ ExpiryDate (nếu có) ≥ IssuedDate
  └─ StaffId hợp lệ (Users tồn tại)

DTO computed
  ├─ DaysUntilExpiry = ExpiryDate − today (null nếu không có hạn)
  ├─ IsExpired = ExpiryDate < today
  └─ IsExpiringSoon = còn hạn và DaysUntilExpiry ≤ 30

UC-08 / UC-09 / UC-10
  └─ Role Admin; import max 10 MB; .csv / .xlsx
     upsert khóa = CertificateNumber
```

---

### 8. User Story Mapping

**Persona:** Nhân viên (End User), Quản trị viên (Admin), Frontend CV.

```
EPIC: Quản lý chứng chỉ nhân sự (CertificatesService)
│
├─ ACTIVITY: Xem chứng chỉ của tôi / trên CV
│   ├─ US-01  Là nhân viên, tôi muốn xem danh sách chứng chỉ của mình
│   │         (list/paged) để theo dõi hồ sơ.
│   ├─ US-02  Là nhân viên, tôi muốn xem chi tiết 1 chứng chỉ của tôi.
│   └─ US-03  Là frontend CV, tôi muốn GET ?staffId=userId để gắn mục Chứng chỉ.
│
├─ ACTIVITY: Cập nhật hồ sơ chứng chỉ
│   ├─ US-04  Là nhân viên, tôi muốn thêm chứng chỉ gắn StaffId = tôi.
│   ├─ US-05  Là nhân viên, tôi muốn sửa / xóa chứng chỉ của mình.
│   └─ US-06  Là nhân viên, tôi muốn được cảnh báo chứng chỉ sắp hết hạn (≤ N ngày).
│
├─ ACTIVITY: Quản trị toàn hệ thống
│   ├─ US-07  Là Admin, tôi muốn xem / lọc chứng chỉ mọi nhân viên.
│   ├─ US-08  Là Admin, tôi muốn CRUD chứng chỉ hộ nhân viên khác.
│   ├─ US-09  Là Admin, tôi muốn export CSV/XLSX theo bộ lọc.
│   └─ US-10  Là Admin, tôi muốn import hàng loạt (create/update theo số CC).
│
└─ ACTIVITY: Toàn vẹn dữ liệu
    ├─ US-11  Hệ thống từ chối số hiệu trùng / staff không tồn tại / ngày sai.
    └─ US-12  Non-owner không xem/sửa chứng chỉ người khác (403).
```

#### MoSCoW

| ID | Story (rút gọn) | Priority | Endpoint |
|----|-----------------|----------|----------|
| US-01 | Xem list/paged của tôi | Must | `GET /`, `GET /paged` |
| US-02 | Xem chi tiết | Must | `GET /{id}` |
| US-03 | Gắn CV theo staffId | Must | `GET /?staffId=` |
| US-04 | Tạo chứng chỉ | Must | `POST /` |
| US-05 | Sửa / xóa của tôi | Must | `PUT/DELETE /{id}` |
| US-06 | Cảnh báo hết hạn | Should | `GET /expiring` |
| US-07 | Admin list mọi user | Must | `GET` (Admin) |
| US-08 | Admin CRUD hộ | Must | POST/PUT/DELETE |
| US-09 | Export | Should | `GET /export` |
| US-10 | Import + template | Should | `POST /import`, `GET /import-template` |
| US-11 | Validate nghiệp vụ | Must | trong AppService |
| US-12 | Ownership 403 | Must | Controller `CanManageStaff` |

#### Story → Component

```mermaid
flowchart LR
    subgraph Stories
        US04[US-04 Create]
        US06[US-06 Expiring]
        US10[US-10 Import]
        US12[US-12 Ownership]
    end

    subgraph Components
        C[CertificatesController]
        S[CertificateAppService]
        R[CertificateRepository]
        U[UsersApiClient]
    end

    US04 --> C --> S
    US04 --> U
    US04 --> R
    US06 --> S --> R
    US10 --> S
    US10 --> U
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
      ├─ AddCertificatesDatabase → CertificatesDbContext → CertificatesDb
      ├─ AddHttpClient<IUsersApiClient> → UsersService :5005
      │     + InternalServiceKeyHandler
      ├─ AddScoped<ICertificateRepository, CertificateRepository>
      └─ AddScoped<ICertificateAppService, CertificateAppService>
      ▼
InitializeCertificatesDatabaseAsync()  → EnsureCreated (retry)
      ▼
CORS → Authentication → Authorization → Controllers
GET /health  → CanConnectAsync(CertificatesDb)
```

Service **không** có MassTransit / Redis cache riêng. Mỗi request tạo scope DI mới cho AppService + Repository + DbContext.

### 2. Phân quyền đọc / ghi

| Hành động | Ai được | Cơ chế |
|-----------|---------|--------|
| List / paged | Mọi role đã login | Non-Admin: Controller ép `staffId = User.GetUserId()` |
| Get by id | Chủ sở hữu hoặc Admin | `User.CanManageStaff(result.StaffId)` |
| Create / Update / Delete | Chủ sở hữu hoặc Admin | `CanManageStaff(StaffId)` (Update check cả StaffId cũ và mới) |
| Export / Import / Template | Admin | `[Authorize(Roles = Admin)]` |
| Expiring | Mọi role | Admin xem tất cả; user thường filter `StaffId == me` |

`CanManageStaff(staffId)` (Shared):

```
Admin  → true
hoặc GetUserId() == staffId  → true
ngược lại → false (403 Forbid)
```

CertificatesService **không** join UsersDb. `StaffId` chỉ là Guid tham chiếu tới `Users.AppUser.Id` / `UserProfiles.UserId`.

### 3. Tạo chứng chỉ

```
POST /api/certificates
        │  JWT + CanManageStaff(dto.StaffId)
        ▼
CertificateAppService.CreateAsync
        ├─ ValidateAsync
        │     ├─ StaffId != Empty
        │     ├─ UsersApiClient.GetByIdAsync(StaffId)  → phải tồn tại
        │     ├─ CertificateName trim, length 1–150
        │     ├─ CertificateNumber trim + ToUpperInvariant, unique
        │     ├─ CertificateType ∈ enum 1..5
        │     ├─ IssuedBy length ≤ 150
        │     ├─ ExpiryDate (nếu có) ≥ IssuedDate
        │     └─ FileUrl length ≤ 255
        ├─ new Certificate { Id = NewGuid(), CreatedAt = UtcNow, … }
        ├─ Repository.AddAsync → CertificatesDb
        └─ MapOneAsync → CertificateDto (+ StaffFullName, DaysUntilExpiry, …)
```

Số chứng chỉ được **chuẩn hóa uppercase** trước khi lưu / so trùng.

### 4. Cập nhật / xóa

```
PUT /api/certificates/{id}
        ├─ GetById → 404 nếu không có
        ├─ CanManageStaff(existing.StaffId) AND CanManageStaff(dto.StaffId)
        │     → không cho non-owner chuyển chứng chỉ sang người khác
        ├─ ValidateAsync(..., excludeId: id)  // số CC unique trừ chính nó
        └─ cập nhật field → SaveChanges

DELETE /api/certificates/{id}
        ├─ GetById + CanManageStaff
        └─ Repository.DeleteAsync → 204 NoContent
```

### 5. Đọc danh sách & sắp hết hạn

**List / paged**

```
GET /api/certificates?staffId=&certificateType=
GET /api/certificates/paged?page=&pageSize=&q=&staffId=&certificateType=&expiringDays=
        │
        ├─ Non-Admin: staffId bị ghi đè = me
        ▼
Repository.ApplyFilters + ApplySearch(q trên Name/Number/IssuedBy)
        │
        ▼
MapListAsync → UsersApiClient.GetNameMapAsync() gắn StaffFullName
```

**Expiring**

```
GET /api/certificates/expiring?days=30
        │
        ├─ days clamp 1..365
        ├─ ExpiryDate ∈ [today, today+days]
        └─ Non-Admin: chỉ giữ bản ghi StaffId == me
```

DTO tính thêm:

| Field computed | Công thức |
|----------------|-----------|
| `DaysUntilExpiry` | `ExpiryDate - today` (null nếu không có hạn) |
| `IsExpired` | `ExpiryDate < today` |
| `IsExpiringSoon` | còn hạn và `DaysUntilExpiry ≤ 30` |
| `CertificateTypeLabel` | map enum → tiếng Việt |

### 6. Import / Export

**Export (Admin)**

1. `SearchAllAsync` theo `q` / filter.
2. `UsersApiClient.GetAllAsync` → map `StaffId → Username`.
3. `TabularIO.Write` với headers cố định.

**Import (Admin, ≤ 10 MB)**

```
Mỗi dòng CSV/XLSX:
  StaffUsername* | CertificateName* | CertificateNumber* | CertificateType
  IssuedBy | IssuedDate* | ExpiryDate | FileUrl

        ├─ bắt buộc: StaffUsername, CertificateName, CertificateNumber, IssuedDate
        ├─ UsersApiClient.GetByUsernameAsync → StaffId
        ├─ CertificateNumber normalize Upper
        ├─ đã có số CC → UpdateAsync
        └─ chưa có     → CreateAsync

Trả ImportResult { created, updated, skipped, errors[] }
```

Template: `GET /api/certificates/import-template?format=xlsx|csv`.

### 7. Gọi chéo UsersService

```
CertificatesService
        │  HttpClient + X-Internal-Service-Key
        ▼
UsersService :5005
        GET api/users/{id}     → validate StaffId
        GET api/users          → name map / export username
        (GetByUsername = filter GetAll theo Username)
```

Không đi qua Gateway. Không lưu tên nhân sự vào CertificatesDb — chỉ enrich lúc đọc.

### 8. Liên kết hồ sơ CV

Frontend tab Hồ sơ / `ProfileLinkedRecords`:

```
ProfileCvView (userId đang xem)
        │
        └─ GET /api/certificates?staffId={userId}  (qua Gateway)
                → CertificatesService trả list
                → hiển thị mục Chứng chỉ trên CV
```

Không có RabbitMQ sync với UserProfilesService.

### 9. Phân loại lỗi

| Trường hợp | HTTP |
|------------|------|
| Chưa login / JWT invalid | `401` |
| Không phải chủ / không Admin | `403 Forbid` |
| Không tìm thấy chứng chỉ | `404` |
| Validate fail (số trùng, staff không tồn tại, ngày sai…) | `400` |
| File import sai định dạng / trống | `400` |
| Health không kết nối DB | `503` |

---

## Chi tiết từng file & biến / trường

### `Program.cs`
| Bước | Việc |
|------|------|
| `EnvLoader.Load()` | Đọc `.env` |
| `AddCertificatesDatabase` | `CertificatesDb` |
| `AddHttpClient<IUsersApiClient>` | Base `USERS_SERVICE_URL` / `:5005` + Internal Key |
| Pipeline | CORS → AuthN → AuthZ → Controllers |
| `/health` | `{ status, service, database }` |

### `Controllers/CertificatesController.cs`
| Action | Tham số chính | Việc |
|--------|---------------|------|
| `GetAll` | `staffId`, `certificateType` | Non-Admin ép `staffId=me` |
| `GetPaged` | `page`, `pageSize`, `q`, filters, `expiringDays` | Phân trang |
| `GetExpiring` | `days=30` | Filter hạn + ownership |
| `GetById` | `id` | + `CanManageStaff` |
| `Create` | `CreateCertificateDto` | + `CanManageStaff(StaffId)` |
| `Update` | `id`, `UpdateCertificateDto` | Check staff cũ và mới |
| `Delete` | `id` | Soft? **Hard delete** |
| `Export` / `Import` / `ImportTemplate` | `format`, `file` | Admin only |

`ResolveFormat`: ưu tiên query `format`, không thì suy từ `.csv` / `.xlsx`.

### `Entities/Certificate.cs`
| Thành viên | Ý nghĩa |
|------------|---------|
| `CertificateType` enum | Professional=1, Language=2, It=3, SoftSkill=4, Other=5 |
| `Id` | Guid PK |
| `StaffId` | Guid = Users.UserId (không FK SQL) |
| `CertificateName` | Tên chứng chỉ |
| `CertificateNumber` | Số CC (unique, stored uppercase) |
| `CertificateType` | Loại |
| `IssuedBy` | Nơi cấp |
| `IssuedDate` / `ExpiryDate` | Ngày cấp / hết hạn |
| `FileUrl` | URL file đính kèm (optional) |
| `CreatedAt` | UTC lúc tạo |

### `Dto/CertificateDtos.cs`
| Record | Trường chính |
|--------|----------------|
| `CertificateDto` | Entity fields + `StaffFullName`, `CertificateTypeLabel`, `DaysUntilExpiry`, `IsExpiringSoon`, `IsExpired` |
| `CreateCertificateDto` / `UpdateCertificateDto` | `StaffId`, Name, Number, Type, IssuedBy, dates, FileUrl |
| `CertificateLabels.TypeOf` | Enum → nhãn tiếng Việt |
| `CertificateLabels.IsValidType` | `Enum.IsDefined` |

### `Data/CertificatesDbContext.cs`
`DbSet<Certificate> Certificates`.

### `Data/DatabaseBootstrap.cs`
`ServiceDatabase.Certificates` → `CertificatesDb`; `EnsureCreated`.

### `Repositories/CertificateRepository.cs`
| Method | Cơ chế |
|--------|--------|
| `ApplyFilters` | `staffId`, `certificateType`, `expiringDays` (ExpiryDate trong [today, today+days]) |
| `ApplySearch` | `WhereApproximate` trên Name, Number, IssuedBy |
| `GetByNumberAsync` / `NumberExistsAsync` | Unique số CC |
| `GetExpiringAsync` | OrderBy ExpiryDate |
| `Add` / `Update` / `Delete` | EF SaveChanges |

### `Services/CertificateAppService.cs`
| Thành viên | Việc |
|------------|------|
| `ImportHeaders` | Cột CSV/XLSX cố định |
| `ExpiringSoonDays = 30` | Ngưỡng `IsExpiringSoon` |
| `ValidateAsync` | Staff tồn tại + ràng buộc field + số unique |
| `CreateAsync` / `UpdateAsync` | Validate → persist → Map |
| `ImportAsync` | Username → UserId; create hoặc update theo số CC |
| `MapListAsync` / `MapOneAsync` | Gắn `StaffFullName` + computed expiry flags |

Deps: `ICertificateRepository`, `IUsersApiClient`.

### `Messaging/UsersApiClient.cs`
| Method | Việc |
|--------|------|
| `GetByIdAsync` | `GET api/users/{id}` |
| `GetAllAsync` | `GET api/users` |
| `GetByUsernameAsync` | Filter `GetAll` theo Username (ignore case) |
| `GetNameMapAsync` | `Id → FullName` |
| `ExternalUserDto` | `Id`, `Username`, `FullName`, `Email?` |

Lỗi HTTP → trả `null` / `[]` (không ném), để AppService xử lý thành message validate.

Chi tiết kiến trúc chung: [`../README.md`](../README.md).
