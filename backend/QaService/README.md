# QaService

Quản lý **hỏi đáp (Q&A)**. Port **5021** → **QaDb**. Gateway: `/api/qa`.

Phụ thuộc: `UsersService` (`:5005`) — validate / enrich `AskerId` và `ResponderId`.

## Luồng tổng

`QaController` → `IQaAppService` / `QaAppService` → `IQaRepository` / `QaRepository` → `QaDbContext` → `QaDb`.  
Validate / enrich người hỏi & người trả lời: `IUsersApiClient` → UsersService.

---

## 1. Phân tích Class Diagram

Ký hiệu visibility: `+` public · `-` private · `#` protected · `~` internal · «interface» / «record» / «enumeration» / «static».  
`$` = static · `*` = extension method.

### 1.0 Cấu trúc thư mục ↔ lớp

```text
QaService/
├── Program.cs                         ← Composition root (DI + middleware + /health)
├── QaService.csproj                   ← net10.0, EF SQL Server, Shared
├── appsettings.json                   ← Logging / AllowedHosts
├── Controllers/
│   └── QaController.cs                ← QaController
├── Data/
│   ├── QaDbContext.cs                 ← QaDbContext
│   └── DatabaseBootstrap.cs           ← DatabaseBootstrap «static»
├── Dto/
│   └── QaDtos.cs                      ← QaItemDto, CreateQaItemDto, UpdateQaItemDto, QaLabels
├── Entities/
│   └── QaItem.cs                      ← QaCategory «enum», QaStatus «enum», QaItem
├── Messaging/
│   └── UsersApiClient.cs              ← ExternalUserDto, IUsersApiClient, UsersApiClient
├── Properties/
│   └── launchSettings.json            ← profile http :5021 (không phải class C#)
├── Repositories/
│   ├── IQaRepository.cs               ← IQaRepository «interface»
│   └── QaRepository.cs                ← QaRepository
└── Services/
    └── QaAppService.cs                ← IQaAppService, QaAppService, QaFields
```

| Thư mục / File | Stereotype UML | Vai trò trong Class Diagram |
|----------------|----------------|-----------------------------|
| `Program.cs` | «composition root» | Wiring DI, pipeline, health |
| `Controllers/` | Presentation | HTTP + authz + map status |
| `Services/` | Application | Nghiệp vụ, validate, import/export, map DTO |
| `Repositories/` | Persistence port/adapter | Truy vấn / ghi `QaItem` |
| `Data/` | Infrastructure EF | DbContext + bootstrap DB |
| `Entities/` | Domain model | Aggregate `QaItem` + 2 enum |
| `Dto/` | Data Transfer | Request/response + label helper |
| `Messaging/` | Anti-corruption / HTTP client | Sync sang UsersService |
| `Properties/` | Runtime config | Port/profile launch |

### 1.1 Sơ đồ lớp tổng quan

```mermaid
classDiagram
    direction TB

    class Program {
        <<composition root>>
        +DI wiring
        +Middleware pipeline
        +/health endpoint
    }

    class QaController {
        -IQaAppService qa
        +GetAll(Guid?, byte?, byte?) IActionResult
        +GetPaged(int, int, string?, Guid?, byte?, byte?, bool?, bool?) ActionResult
        +GetById(Guid) IActionResult
        +Create(CreateQaItemDto) IActionResult
        +Update(Guid, UpdateQaItemDto) IActionResult
        +Delete(Guid) IActionResult
        +Export(string, string?, Guid?, byte?, byte?, bool?, bool?) IActionResult
        +ImportTemplate(string) IActionResult
        +Import(IFormFile, string?) ActionResult
    }

    class IQaAppService {
        <<interface>>
        +GetAllAsync(Guid?, byte?, byte?)
        +GetPagedAsync(PagedQuery, Guid?, byte?, byte?, bool?, bool?)
        +ExportAsync(string?, TabularFormat, Guid?, byte?, byte?, bool?, bool?)
        +GetImportTemplateAsync(TabularFormat)
        +ImportAsync(Stream, TabularFormat)
        +GetByIdAsync(Guid)
        +CreateAsync(CreateQaItemDto)
        +UpdateAsync(Guid, UpdateQaItemDto)
        +DeleteAsync(Guid)
    }

    class QaAppService {
        +ImportHeaders string[]$
        -IQaRepository qa
        -IUsersApiClient users
        -ValidateAsync(...) QaFields
        -MapListAsync(List~QaItem~)
        -MapOneAsync(QaItem)
        -ToDto(QaItem, string?, string?) QaItemDto$
        -Trim(string?, int, bool) string?$
        -ParseByte(string?, byte) byte$
        -ParseNullableInt(string?) int?$
        -ParseBool(string?, bool) bool$
    }

    class QaFields {
        <<record struct>>
        -string Question
        -string? Answer
        -QaCategory Category
        -QaStatus Status
        -int SortOrder
        -string? Tags
        -string? Note
        -DateTime? AnsweredAt
    }

    class IQaRepository {
        <<interface>>
        +GetPagedAsync(...)
        +SearchAllAsync(...)
        +GetAllAsync(Guid?, byte?, byte?)
        +GetByIdAsync(Guid)
        +AddAsync(QaItem)
        +UpdateAsync(QaItem)
        +DeleteAsync(Guid)
    }

    class QaRepository {
        -QaDbContext db
        -ApplyFilters(IQueryable, Guid?, byte?, byte?, bool?, bool?)$
        -ApplySearch(IQueryable, string?)$
    }

    class QaItem {
        +Guid Id
        +Guid AskerId
        +Guid? ResponderId
        +string Question
        +string? Answer
        +QaCategory Category
        +QaStatus Status
        +int SortOrder
        +bool IsFeatured
        +bool IsPublic
        +string? Tags
        +string? Note
        +DateTime CreatedAt
        +DateTime? AnsweredAt
        +DateTime? UpdatedAt
    }

    class QaCategory {
        <<enumeration>>
        General = 1
        Admission = 2
        Training = 3
        Technical = 4
        Other = 5
    }

    class QaStatus {
        <<enumeration>>
        Pending = 1
        Answered = 2
        Published = 3
        Closed = 4
    }

    class QaLabels {
        <<static>>
        +CategoryOf(QaCategory) string$
        +StatusOf(QaStatus) string$
        +IsValidCategory(byte) bool$
        +IsValidStatus(byte) bool$
    }

    class QaDbContext {
        +DbSet~QaItem~ QaItems
        #OnModelCreating(ModelBuilder)
    }

    class DatabaseBootstrap {
        <<static>>
        +ServiceDatabase Database$
        +string DatabaseName$
        +AddQaDatabase()*
        +InitializeQaDatabaseAsync()*
    }

    class IUsersApiClient {
        <<interface>>
        +GetByIdAsync(Guid)
        +GetByUsernameAsync(string)
        +GetAllAsync()
        +GetNameMapAsync()
    }

    class UsersApiClient {
        -HttpClient http
    }

    class ExternalUserDto {
        <<record>>
        +Guid Id
        +string Username
        +string FullName
        +string? Email
    }

    class QaItemDto {
        <<record>>
        +Guid Id
        +Guid AskerId
        +string? AskerFullName
        +Guid? ResponderId
        +string? ResponderFullName
        +string Question
        +string? Answer
        +byte Category
        +string CategoryLabel
        +byte Status
        +string StatusLabel
        +bool IsFeatured
        +bool IsPublic
        +DateTime? AnsweredAt
    }

    class CreateQaItemDto {
        <<record>>
        +Guid AskerId
        +Guid? ResponderId
        +string Question
        +string? Answer
        +byte Category
        +byte Status
        +bool IsFeatured
        +bool IsPublic
    }

    class UpdateQaItemDto {
        <<record>>
        +Guid AskerId
        +Guid? ResponderId
        +string Question
        +string? Answer
        +byte Category
        +byte Status
        +bool IsFeatured
        +bool IsPublic
    }

    Program ..> QaController : maps
    Program ..> DatabaseBootstrap : registers / initializes
    Program ..> IQaRepository : DI
    Program ..> IQaAppService : DI
    Program ..> IUsersApiClient : HttpClient DI
    QaController --> IQaAppService : dependency
    IQaAppService <|.. QaAppService : realization
    QaAppService --> IQaRepository : persists
    QaAppService --> IUsersApiClient : validates / enriches
    QaAppService ..> QaFields : validated values
    QaAppService ..> QaItem : creates / updates
    QaAppService ..> QaItemDto : maps
    QaAppService ..> QaLabels : labels / validity
    IQaRepository <|.. QaRepository : realization
    QaRepository --> QaDbContext : uses
    QaDbContext "1" --> "*" QaItem : manages
    QaItem --> QaCategory : category
    QaItem --> QaStatus : status
    DatabaseBootstrap ..> QaDbContext : configures
    IUsersApiClient <|.. UsersApiClient : realization
    UsersApiClient ..> ExternalUserDto : deserializes
    QaController ..> CreateQaItemDto : receives
    QaController ..> UpdateQaItemDto : receives
```

### 1.2 Quan hệ tổng hợp (UML)

| Quan hệ (UML) | Từ → Đến | Ý nghĩa trong QaService |
|---------------|----------|-------------------------|
| **Dependency** | `Program` → service/repo/client | Composition root đăng ký DI |
| **Dependency** | `QaController` → `IQaAppService` | Ủy thác toàn bộ nghiệp vụ |
| **Realization** | `QaAppService` → `IQaAppService` | Application layer |
| **Realization** | `QaRepository` → `IQaRepository` | Persistence adapter |
| **Realization** | `UsersApiClient` → `IUsersApiClient` | HTTP sang UsersService |
| **Association (EF)** | `QaDbContext` → `QaItem` | 1 context quản lý N `QaItems` |
| **Dependency** | `QaItem` → `QaCategory`, `QaStatus` | Enum lưu TINYINT |
| **Dependency** | `QaAppService` → `QaFields` | Value đã validate trước khi gán entity |
| **Mapping** | `QaItem` + 2 × `ExternalUserDto` → `QaItemDto` | Enrich `AskerFullName`, `ResponderFullName` |
| **Dependency logic** | `QaItem.AskerId` / `ResponderId` → `User.Id` | Cross-service, không FK SQL |
| **Generalization** | `QaController` → `ControllerBase` | ASP.NET Core MVC |
| **Generalization** | `QaDbContext` → `DbContext` | EF Core |
| **Uses (Shared)** | Controller/Service → `PagedQuery`, `TabularIO`, `AppRoles`, `CanManageStaff` | Pagination, import/export, auth |

> Giống ArticlesService: `QaItem` **lưu trực tiếp `AskerId`**, nên ownership không phụ thuộc enrich (không fail-open).  
> Khác biệt: entity có **hai** tham chiếu User (`AskerId` bắt buộc, `ResponderId` tùy chọn) và cờ hiển thị công khai `IsPublic`.

---

### 1.3 `Program.cs` — Composition root

| Mục | Nội dung |
|-----|----------|
| **Tên** | `Program` (top-level statements) |
| **Stereotype** | «composition root» / «bootstrap» |
| **File** | `Program.cs` |

| Nhóm | Thành phần đăng ký / cấu hình |
|------|-------------------------------|
| Config | `EnvLoader.Load()`, `WebApplication.CreateBuilder` |
| HTTP | `AddControllers` + camelCase JSON, `AddOpenApi` |
| Auth/CORS | `AddSharedJwtAuthentication`, `AddFrontendCors` |
| Data | `AddQaDatabase` → `QaDbContext` |
| Messaging | `AddHttpClient<IUsersApiClient, UsersApiClient>` + `InternalServiceKeyHandler` |
| App DI | `AddScoped<IQaRepository, QaRepository>` |
| App DI | `AddScoped<IQaAppService, QaAppService>` |
| Startup | `InitializeQaDatabaseAsync()` |
| Pipeline | CORS → Authentication → Authorization → `MapControllers` |
| Health | `GET /health` kiểm `QaDbContext.Database.CanConnectAsync` |

**Cấu hình liên quan**

| File | Nội dung |
|------|----------|
| `appsettings.json` | Logging; connection/JWT từ env (Shared) |
| `Properties/launchSettings.json` | Profile `http` → `http://localhost:5021` |
| `QaService.csproj` | `net10.0`, EF SQL Server, reference `Shared` |

---

### 1.4 `Controllers/` — Presentation

#### `QaController`

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `QaController` |
| **Namespace** | `QaService.Controllers` |
| **File** | `Controllers/QaController.cs` |
| **Kế thừa** | `ControllerBase` |
| **Attributes** | `[ApiController]`, `[Route("api/qa")]`, `[Authorize]` |
| **DI** | Primary constructor `QaController(IQaAppService qa)` |

**Thuộc tính**

| Visibility | Tên | Kiểu | Ghi chú |
|------------|-----|------|---------|
| `-` private (primary ctor) | `qa` | `IQaAppService` | Inject qua primary constructor |

**Phương thức**

| Visibility | Signature | Route / Quyền | Vai trò |
|------------|-----------|---------------|---------|
| `+` | `GetAll(Guid? askerId, byte? category, byte? status)` | `GET /` · All | Admin: full; non-Admin: `(IsPublic && Status==Published)` hoặc `AskerId==me` |
| `+` | `GetPaged(page, pageSize, q, askerId, category, status, isFeatured, isPublic)` | `GET /paged` · All | Phân trang; non-Admin lọc **sau** page |
| `+` | `GetById(Guid id)` | `GET /{id}` · All | Forbid nếu không công khai và không quản lý được asker |
| `+` | `Create(CreateQaItemDto dto)` | `POST /` · All | `CanManageStaff(AskerId)`; nếu có `ResponderId` phải là Admin / quản lý được / chính mình |
| `+` | `Update(Guid id, UpdateQaItemDto dto)` | `PUT /{id}` · All | Quyền trên asker cũ (hoặc Admin) **và** asker mới |
| `+` | `Delete(Guid id)` | `DELETE /{id}` · All | `CanManageStaff(existing.AskerId)` rồi hard delete |
| `+` | `Export(...)` | `GET /export` · Admin | CSV/XLSX |
| `+` | `ImportTemplate(string format)` | `GET /import-template` · Admin | File mẫu |
| `+` | `Import(IFormFile, string?)` | `POST /import` · Admin · ≤10MB | Chỉ **create**, không update |

> Khác các service trước: `QaController` **không** có helper `ResolveFormat`; logic đoán định dạng theo đuôi file được viết inline trong `Import`.

**Mối quan hệ**

- **Dependency** → `IQaAppService`.
- **Dependency** → DTO: `QaItemDto`, `CreateQaItemDto`, `UpdateQaItemDto`.
- **Uses (Shared)** → `AppRoles`, `GetUserId`, `CanManageStaff`, `PagedQuery`/`PagedResultDto`, `TabularFormatParser`, `TabularFileResult`.
- **Không** gọi Repository / DbContext / UsersApiClient trực tiếp.

---

### 1.5 `Services/` — Application layer

#### `IQaAppService` / `QaAppService`

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `IQaAppService` «interface», `QaAppService` class |
| **Namespace** | `QaService.Services` |
| **File** | `Services/QaAppService.cs` |
| **DI** | Primary constructor `(IQaRepository qa, IUsersApiClient users)` |

**Thuộc tính**

| Visibility | Tên | Kiểu | Ghi chú |
|------------|-----|------|---------|
| `+` static readonly | `ImportHeaders` | `string[]` | 11 cột: AskerUsername … Note |
| `-` private (primary ctor) | `qa` | `IQaRepository` | Persist |
| `-` private (primary ctor) | `users` | `IUsersApiClient` | Validate/enrich user |

**Phương thức public**

| Visibility | Signature | Kết quả |
|------------|-----------|---------|
| `+` | `GetAllAsync(Guid? askerId, byte? category, byte? status)` | `List<QaItemDto>` đã enrich |
| `+` | `GetPagedAsync(PagedQuery, askerId?, category?, status?, isFeatured?, isPublic?)` | `PagedResultDto<QaItemDto>` |
| `+` | `ExportAsync(q, format, askerId?, category?, status?, isFeatured?, isPublic?)` | `byte[]` tabular |
| `+` | `GetImportTemplateAsync(TabularFormat)` | `byte[]` template |
| `+` | `ImportAsync(Stream, TabularFormat)` | `ImportResult` (**updated luôn = 0**) |
| `+` | `GetByIdAsync(Guid)` | `(QaItemDto?, string? Error)` |
| `+` | `CreateAsync(CreateQaItemDto)` | `(QaItemDto?, string?)` |
| `+` | `UpdateAsync(Guid, UpdateQaItemDto)` | `(QaItemDto?, string?)` |
| `+` | `DeleteAsync(Guid)` | `(bool Success, string? Error)` |

**Phương thức private**

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `-` | `ValidateAsync(askerId, responderId, question, answer, category, status, sortOrder, tags, note)` | Invariant + trả `QaFields` |
| `-` | `MapListAsync(List<QaItem>)` | `GetNameMapAsync` rồi `ToDto` |
| `-` | `MapOneAsync(QaItem)` | `GetByIdAsync` asker (+ responder nếu có) rồi `ToDto` |
| `-` static | `ToDto(QaItem, string? askerName, string? responderName)` | Map + `QaLabels` |
| `-` static | `Trim` / `ParseByte` / `ParseNullableInt` / `ParseBool` | Helpers |

**Nested type**

| Mục | Nội dung |
|-----|----------|
| **Tên** | `QaFields` «record struct» private |
| **Fields** | `Question`, `Answer`, `Category`, `Status`, `SortOrder`, `Tags`, `Note`, `AnsweredAt` |

**Quy tắc `ValidateAsync`**

| Rule | Điều kiện |
|------|-----------|
| AskerId | ≠ `Guid.Empty` và tồn tại qua Users API |
| ResponderId | nếu có: ≠ `Guid.Empty` và tồn tại |
| Question | trim, dài `1–1000` |
| Answer | max `8000` |
| Category | `IsValidCategory` → `1–5` |
| Status | `IsValidStatus` → `1–4` |
| **Invariant nghiệp vụ** | `Answered`/`Published` **bắt buộc có Answer** |
| SortOrder | mặc định `0`; `[0, 999999]` |
| Tags / Note | max `300` / `500` |
| AnsweredAt | set `UtcNow` khi có Answer và status là `Answered`/`Published` |

> Ở `UpdateAsync`: `AnsweredAt = fields.AnsweredAt ?? entity.AnsweredAt` (giữ mốc cũ nếu lần này không tính lại), và luôn set `UpdatedAt = UtcNow`.

**Mối quan hệ**

- **Realization** → `IQaAppService`.
- **Uses** → `IQaRepository`, `IUsersApiClient`.
- **Creates / Updates** → `QaItem`.
- **Maps to** → `QaItemDto`; **Uses** → `QaLabels`, `ExternalUserDto`.
- **Uses (Shared)** → `TabularIO`, `ImportResult`, `PagedQuery`/`PagedResultDto`.

---

### 1.6 `Repositories/` — Persistence

#### `IQaRepository`

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `+` | `GetPagedAsync(page, pageSize, q, askerId?, category?, status?, isFeatured?, isPublic?)` | Page + TotalCount |
| `+` | `SearchAllAsync(q, askerId?, category?, status?, isFeatured?, isPublic?)` | Export |
| `+` | `GetAllAsync(askerId?, category?, status?)` | List không search |
| `+` | `GetByIdAsync(Guid)` | `QaItem?` |
| `+` | `AddAsync(QaItem)` | Insert + SaveChanges |
| `+` | `UpdateAsync(QaItem)` | Update + SaveChanges |
| `+` | `DeleteAsync(Guid)` | Hard delete |

> Không có `GetBy…Number`/`SlugExists` như Chapters/Lessons/Articles: Q&A **không có khóa natural**, nên import chỉ tạo mới.

#### `QaRepository`

| Mục | Nội dung |
|-----|----------|
| **File** | `Repositories/QaRepository.cs` |
| **DI** | Primary constructor `(QaDbContext db)` |

| Visibility | Thành viên | Vai trò |
|------------|------------|---------|
| `-` | `db` | `QaDbContext` |
| `-` static | `ApplyFilters` | Filter AskerId / Category / Status / IsFeatured / IsPublic |
| `-` static | `ApplySearch` | `WhereApproximate` trên Question, Answer, Tags, Note |

**Thiết kế truy vấn**

| Hành vi | Chi tiết |
|---------|----------|
| Sort | `SortOrder` tăng dần → `CreatedAt` giảm dần |
| List/page/search | `AsNoTracking()` |
| GetById | tracking (phục vụ Update) |
| Delete | `FindAsync` → `Remove` → SaveChanges |

---

### 1.7 `Data/` — EF Core infrastructure

#### `QaDbContext`

| Visibility | Thành viên | Kiểu |
|------------|------------|------|
| `+` | `QaItems` | `DbSet<QaItem>` |
| `#` | `OnModelCreating` | Mapping |

**Mapping**

| Cấu hình | Giá trị |
|----------|---------|
| Table | `QaItems` |
| PK | `Id` |
| Indexes | `AskerId`; `ResponderId`; `Category`; `Status`; `(Status, IsFeatured, IsPublic)`; `SortOrder` |
| MaxLength | Question 1000 (required), Answer 8000, Tags 300, Note 500 |
| Conversion | `Category` → `byte`, `Status` → `byte` |
| Column type | `CreatedAt` / `AnsweredAt` / `UpdatedAt` → `datetime2(7)` |

Không có unique index nào ngoài PK.

#### `DatabaseBootstrap`

| Visibility | Thành viên | Vai trò |
|------------|------------|---------|
| `+` static | `Database` | `ServiceDatabase.Qa` |
| `+` static | `DatabaseName` | Default DB name |
| `+` static `*` | `AddQaDatabase` | Đăng ký EF |
| `+` static `*` | `InitializeQaDatabaseAsync` | Ensure DB lúc startup |

---

### 1.8 `Entities/` — Domain model

#### `QaCategory` «enumeration»

| Literal | Value | Nhãn |
|---------|-------|------|
| `General` | 1 | Chung |
| `Admission` | 2 | Tuyển sinh |
| `Training` | 3 | Đào tạo |
| `Technical` | 4 | Kỹ thuật |
| `Other` | 5 | Khác |

#### `QaStatus` «enumeration»

| Literal | Value | Nhãn |
|---------|-------|------|
| `Pending` | 1 | Chờ trả lời |
| `Answered` | 2 | Đã trả lời |
| `Published` | 3 | Đã công bố |
| `Closed` | 4 | Đã đóng |

#### `QaItem`

| Visibility | Tên | Kiểu | Ràng buộc / ghi chú |
|------------|-----|------|---------------------|
| `+` | `Id` | `Guid` | PK |
| `+` | `AskerId` | `Guid` | FK logic → Users (bắt buộc) |
| `+` | `ResponderId` | `Guid?` | FK logic → Users (null nếu chưa trả lời) |
| `+` | `Question` | `string` | Required, ≤ 1000 |
| `+` | `Answer` | `string?` | ≤ 8000 |
| `+` | `Category` | `QaCategory` | Default `General` |
| `+` | `Status` | `QaStatus` | Default `Pending` |
| `+` | `SortOrder` | `int` | Thứ tự hiển thị |
| `+` | `IsFeatured` | `bool` | Câu hỏi nổi bật |
| `+` | `IsPublic` | `bool` | Default `true` — điều kiện hiển thị công khai |
| `+` | `Tags` | `string?` | ≤ 300 |
| `+` | `Note` | `string?` | ≤ 500 |
| `+` | `CreatedAt` | `DateTime` | UTC |
| `+` | `AnsweredAt` | `DateTime?` | Mốc trả lời |
| `+` | `UpdatedAt` | `DateTime?` | Cập nhật khi Update |

**Phương thức**: không (anemic entity).

---

### 1.9 `Dto/` — Data Transfer Objects

File: `Dto/QaDtos.cs`

#### `QaItemDto` «record»

| Nhóm | Thuộc tính | Nguồn |
|------|------------|-------|
| Entity | `Id`, `AskerId`, `ResponderId`, `Question`, `Answer`, `SortOrder`, `IsFeatured`, `IsPublic`, `Tags`, `Note`, `CreatedAt`, `AnsweredAt`, `UpdatedAt` | `QaItem` |
| Enrich | `AskerFullName`, `ResponderFullName` | `ExternalUserDto.FullName` |
| Label | `Category`/`Status` (`byte`) + `CategoryLabel`/`StatusLabel` | enum + `QaLabels` |

#### `CreateQaItemDto` / `UpdateQaItemDto` «record»

Cùng shape: `AskerId`, `ResponderId?`, `Question`, `Answer?`, `Category`, `Status`, `SortOrder?`, `IsFeatured`, `IsPublic`, `Tags?`, `Note?`.

#### `QaLabels` «static»

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `+` static | `CategoryOf(QaCategory)` | `"Chung"` / `"Tuyển sinh"` / … |
| `+` static | `StatusOf(QaStatus)` | `"Chờ trả lời"` / `"Đã trả lời"` / `"Đã công bố"` / `"Đã đóng"` |
| `+` static | `IsValidCategory(byte)` | `Enum.IsDefined` |
| `+` static | `IsValidStatus(byte)` | `Enum.IsDefined` |

---

### 1.10 `Messaging/` — HTTP client tới UsersService

File: `Messaging/UsersApiClient.cs`

#### `ExternalUserDto` «record»

| Visibility | Tên | Kiểu | Vai trò |
|------------|-----|------|---------|
| `+` | `Id` | `Guid` | Users.Id → Asker/Responder |
| `+` | `Username` | `string` | Import theo username |
| `+` | `FullName` | `string` | Enrich tên hiển thị |
| `+` | `Email` | `string?` | Bổ sung |

#### `IUsersApiClient` / `UsersApiClient`

| Visibility | Signature | Hành vi lỗi |
|------------|-----------|-------------|
| `+` | `GetByIdAsync(Guid)` | `GET api/users/{id}` — catch → `null` |
| `+` | `GetByUsernameAsync(string)` | `GetAll` rồi FirstOrDefault ignore-case |
| `+` | `GetAllAsync()` | `GET api/users` — catch → `[]` |
| `+` | `GetNameMapAsync()` | `ToDictionary(u => u.Id, u => u.FullName)` |

**HTTP base**: `USERS_SERVICE_URL` / `UsersService:BaseUrl` / default `http://localhost:5005/`.  
**Auth nội bộ**: `InternalServiceKeyHandler`.

> Fail-soft khi đọc (mất tên hiển thị), fail-closed khi ghi (`ValidateAsync` coi Users lỗi là "không tìm thấy người hỏi/trả lời").

---

### 1.11 `Properties/` — Launch profile

| Mục | Nội dung |
|-----|----------|
| **File** | `Properties/launchSettings.json` |
| **applicationUrl** | `http://localhost:5021` |
| **ASPNETCORE_ENVIRONMENT** | `Development` |

---

### 1.12 Ma trận lớp × thư mục

| Class / Type | Thư mục | Quan hệ then chốt |
|--------------|---------|-------------------|
| `Program` | root | wires tất cả |
| `QaController` | Controllers | → AppService |
| `IQaAppService` / `QaAppService` | Services | → Repository, UsersClient |
| `QaFields` | Services (nested) | value sau validate |
| `IQaRepository` / `QaRepository` | Repositories | → DbContext |
| `QaDbContext` / `DatabaseBootstrap` | Data | → QaItem |
| `QaItem` / `QaCategory` / `QaStatus` | Entities | domain |
| DTO / `QaLabels` | Dto | boundary API |
| `ExternalUserDto` / Users client | Messaging | ACL Users |
| `launchSettings.json` | Properties | port 5021 |

---

## 2. Phân tích thiết kế dữ liệu

### 2.1 Lược đồ quan hệ

```mermaid
erDiagram
    QA_ITEMS {
        uniqueidentifier Id PK
        uniqueidentifier AskerId
        uniqueidentifier ResponderId
        nvarchar_1000 Question
        nvarchar_8000 Answer
        tinyint Category
        tinyint Status
        int SortOrder
        bit IsFeatured
        bit IsPublic
        nvarchar_300 Tags
        nvarchar_500 Note
        datetime2 CreatedAt
        datetime2 AnsweredAt
        datetime2 UpdatedAt
    }

    USERS_LOGICAL {
        uniqueidentifier Id PK
        string Username
        string FullName
    }

    USERS_LOGICAL ||--o{ QA_ITEMS : "AskerId logic"
    USERS_LOGICAL ||--o{ QA_ITEMS : "ResponderId logic (nullable)"
```

### 2.2 Index

| Index | Mục đích |
|-------|----------|
| `AskerId` | Câu hỏi của một người |
| `ResponderId` | Việc cần xử lý của người trả lời |
| `Category` | Lọc chủ đề |
| `Status` | Lọc trạng thái |
| `(Status, IsFeatured, IsPublic)` | Trang FAQ công khai / nổi bật |
| `SortOrder` | Thứ tự hiển thị |

### 2.3 Nhất quán cross-service

- Xóa User không cascade QaItem (không FK/message consumer).
- Đổi `FullName` phản ánh khi đọc nhờ enrich thời gian thực.
- UsersService lỗi → create/update bị chặn (fail-closed); đọc chỉ mất tên hiển thị.
- QaItem tồn tại nếu Asker/Responder đã bị xóa → mồ côi logic.

Khuyến nghị: consume `UserDeletedEvent` để ẩn/ẩn danh câu hỏi, hoặc snapshot tên hiển thị tại thời điểm tạo.

---

## 3. Phân tích bảo mật và phân quyền

### 3.1 Ma trận quyền

| Hành động | Admin | Người hỏi (owner) | User khác |
|-----------|-------|-------------------|-----------|
| List/paged | Tất cả | Câu hỏi của mình + Q&A công khai đã công bố | Chỉ `IsPublic && Published` |
| Detail | Có | Có | Chỉ `IsPublic && Published` |
| Create | Có | Có (AskerId = mình) | Không |
| Gán `ResponderId` khi tạo | Có | Chỉ khi là chính mình hoặc quản lý được người đó | Không |
| Update | Có | Asker cũ và mới đều thuộc mình | Không |
| Delete | Có | Có | Không |
| Import/export | Có | Không | Không |

### 3.2 Điều kiện hiển thị công khai

```text
Hiển thị cho non-Admin
   = (IsPublic == true AND Status == Published(3))
   OR AskerId == currentUser
```

Ownership dựa `AskerId` lưu tại chỗ → `User.CanManageStaff(AskerId)`, không cần enrich.

### 3.3 Rủi ro và ghi chú

1. **Phân trang non-Admin không chính xác**  
   Lọc visibility **sau** phân trang; `TotalCount = filtered.Count` trên page hiện tại.

2. **Không fail-open**  
   Ownership dùng `AskerId` tại chỗ, Users lỗi không vượt được kiểm tra.

3. **Update: người trả lời không bị kiểm quyền như lúc Create**  
   `Create` có ràng buộc `ResponderId` (Admin / quản lý được / chính mình), nhưng `Update` chỉ kiểm asker cũ + asker mới. Non-Admin owner có thể gán `ResponderId` tùy ý khi cập nhật.

4. **Status chuyển tự do**  
   Không có state guard ngoài "Answered/Published phải có Answer". Owner có thể tự đặt `Published`, kết hợp `IsPublic=true` là công khai câu hỏi.

Khuyến nghị:

- Lọc visibility xuống repository trước phân trang.
- Áp cùng ràng buộc `ResponderId` cho `Update` như `Create`.
- Chỉ Admin/moderator được chuyển sang `Published` hoặc bật `IsPublic`.

---

## 4. Các sơ đồ Trình tự — Sequence Diagram

### 4.1 Đặt câu hỏi

```mermaid
sequenceDiagram
    autonumber
    actor Asker as Người hỏi
    participant GW as Gateway
    participant C as QaController
    participant S as QaAppService
    participant UA as UsersApiClient
    participant US as UsersService
    participant R as QaRepository
    participant DB as QaDb

    Asker->>GW: POST /api/qa + JWT + DTO
    GW->>C: forward
    C->>C: CanManageStaff(dto.AskerId)
    C->>C: kiểm ResponderId (Admin / self / quản lý được)
    alt Không đủ quyền
        C-->>Asker: 403
    else Đủ quyền
        C->>S: CreateAsync(dto)
        S->>UA: GetByIdAsync(AskerId)
        UA->>US: GET /api/users/{id} + Internal Key
        opt Có ResponderId
            S->>UA: GetByIdAsync(ResponderId)
        end
        alt User không tồn tại / validate lỗi
            S-->>Asker: 400
        else Hợp lệ
            S->>R: AddAsync(QaItem)
            R->>DB: INSERT
            S->>UA: enrich FullName
            S-->>Asker: 201 QaItemDto
        end
    end
```

### 4.2 Trả lời và công bố

```mermaid
sequenceDiagram
    autonumber
    actor Staff as Người trả lời / Admin
    participant C as QaController
    participant S as QaAppService
    participant R as QaRepository

    Staff->>C: PUT /api/qa/{id} (Answer + Status=2/3)
    C->>S: GetByIdAsync(id)
    S->>R: GetByIdAsync
    C->>C: quyền trên AskerId cũ (hoặc Admin)
    C->>C: quyền trên dto.AskerId
    C->>S: UpdateAsync(id, dto)
    S->>S: Validate — Answered/Published bắt buộc có Answer
    alt Thiếu Answer
        S-->>Staff: 400
    else Hợp lệ
        S->>S: AnsweredAt = UtcNow (giữ mốc cũ nếu không tính lại)
        S->>R: UpdateAsync (set UpdatedAt)
        S-->>Staff: 200 QaItemDto
    end
```

### 4.3 Import (chỉ tạo mới)

```mermaid
sequenceDiagram
    autonumber
    actor Admin
    participant C as QaController
    participant S as QaAppService
    participant UA as UsersApiClient

    Admin->>C: POST /import CSV/XLSX
    C->>S: ImportAsync(stream, format)
    loop từng dòng
        S->>S: require AskerUsername + Question
        S->>UA: GetByUsernameAsync(AskerUsername)
        alt Không tìm thấy người hỏi
            S->>S: ImportRowError
        else Tìm thấy
            opt Có ResponderUsername
                S->>UA: GetByUsernameAsync(ResponderUsername)
            end
            S->>S: CreateAsync (luôn tạo mới)
        end
    end
    S-->>Admin: ImportResult (updated = 0)
```

### 4.4 Đọc danh sách non-Admin

```mermaid
sequenceDiagram
    autonumber
    actor User
    participant C as QaController
    participant S as QaAppService
    participant R as QaRepository
    participant UA as UsersApiClient

    User->>C: GET /paged?page=2
    C->>S: GetPagedAsync (chưa lọc visibility)
    S->>R: Query page 2 toàn hệ thống
    S->>UA: GetNameMapAsync tất cả users
    S-->>C: PagedResult đã enrich
    C->>C: lọc (IsPublic && Status==3) || AskerId == me
    C-->>User: totalCount = số item còn lại trên page
    Note over C: Có thể sai totalPages và bỏ sót Q&A ở page khác
```

---

## 5. Sơ đồ Hoạt động — Activity Diagram

### 5.1 Create / Update

```mermaid
flowchart TD
    A([Create / Update]) --> B{JWT hợp lệ?}
    B -->|Không| Z0([401])
    B -->|Có| C{CanManageStaff AskerId?<br/>Create: + kiểm ResponderId}
    C -->|Không| Z2([403])
    C -->|Có| D{Asker/Responder tồn tại?}
    D -->|Không| Z1([400])
    D -->|Có| E[Validate Question/Answer/Category/Status/SortOrder/Tags/Note]
    E --> F{Status = Answered/Published<br/>mà thiếu Answer?}
    F -->|Có| Z1
    F -->|Không| G{Create hay Update?}
    G -->|Create| H[New Guid + CreatedAt + INSERT]
    G -->|Update| I[Gán field + UpdatedAt + UPDATE]
    H --> J[AnsweredAt nếu đã trả lời]
    I --> J
    J --> K[Enrich tên + labels]
    K --> L([201 / 200])
```

### 5.2 Import

```mermaid
flowchart TD
    A([Admin import]) --> B{File có dữ liệu ≤ 10MB?}
    B -->|Không| Z0([400])
    B -->|Có| C[Read rows]
    C --> D{AskerUsername + Question hợp lệ?}
    D -->|Không| E[Thêm row error]
    D -->|Có| F[Resolve AskerUsername]
    F --> G{Người hỏi tìm thấy?}
    G -->|Không| E
    G -->|Có| H{Có ResponderUsername?}
    H -->|Có| I{Người trả lời tìm thấy?}
    I -->|Không| E
    I -->|Có| J[CreateAsync]
    H -->|Không| J
    J --> K{Còn dòng?}
    E --> K
    K -->|Có| C
    K -->|Không| L([ImportResult · updated = 0])
```

---

## 6. Sơ đồ Trạng thái — State Machine Diagram

```mermaid
stateDiagram-v2
    [*] --> Pending: Create Status=1

    Pending --> Answered: nhập Answer (bắt buộc)
    Pending --> Closed: đóng không trả lời
    Pending --> Deleted: hard delete

    Answered --> Published: công bố lên FAQ
    Answered --> Closed: đóng
    Answered --> Pending: thu hồi câu trả lời
    Answered --> Deleted: hard delete

    Published --> Answered: gỡ khỏi FAQ
    Published --> Closed: đóng
    Published --> Deleted: hard delete

    Closed --> Pending: mở lại
    Closed --> Deleted: hard delete

    Deleted --> [*]

    note right of Answered
      Invariant duy nhất trong code:
      Answered / Published bắt buộc có Answer.
      AnsweredAt được set khi thỏa điều kiện này.
    end note

    note right of Published
      Hiển thị công khai còn cần IsPublic = true.
    end note
```

---

## 7. Sơ đồ Triển khai — Deployment Diagram

```mermaid
flowchart TB
    subgraph Client["Client node"]
        FE[Web / SPA]
    end
    subgraph Edge["Edge node"]
        GW["Gateway YARP :5000<br/>/api/qa/**"]
    end
    subgraph Services["Application nodes"]
        QA["QaService :5021"]
        US["UsersService :5005"]
        Auth["Auth"]
    end
    subgraph Data["Data nodes"]
        QDB[("QaDb<br/>SQL Server")]
        UDB[("UsersDb")]
    end

    FE -->|JWT| GW --> QA
    QA -->|"HTTP + X-Internal-Service-Key"| US
    QA -->|EF Core| QDB
    US --> UDB
    GW -.-> Auth
```

| Node | Trách nhiệm |
|------|-------------|
| Gateway | Route và edge authentication |
| QaService `:5021` | Q&A API/business |
| UsersService `:5005` | Asker/Responder existence + enrichment |
| QaDb | Q&A data |

Không Redis, RabbitMQ hoặc background worker.

---

## 8. Sơ đồ Thành phần — Component Diagram

```mermaid
flowchart TB
    subgraph QaService["«component» QaService"]
        API["API<br/>QaController"]
        APP["Application<br/>QaAppService"]
        DAL["Persistence<br/>QaRepository"]
        EF["Data<br/>QaDbContext"]
        INT["Integration<br/>UsersApiClient"]
        DOM["Domain<br/>QaItem + Category/Status"]
        DTO["Contracts<br/>QaDtos + Labels"]
    end

    Shared["Shared<br/>Auth / Pagination / Search / ImportExport"]
    Users[UsersService]
    DB[(QaDb)]

    API --> APP
    API -.-> Shared
    APP --> DAL --> EF --> DB
    APP --> INT --> Users
    APP --> DOM
    APP --> DTO
    DAL --> DOM
```

---

## 9. Sơ đồ Đối tượng — Object Diagram

```mermaid
classDiagram
    direction LR

    class asker1 {
        <<object : ExternalUserDto>>
        Id = u1...
        Username = "sinhvien01"
        FullName = "Trần Thị B"
    }

    class responder1 {
        <<object : ExternalUserDto>>
        Id = u2...
        Username = "tuvan01"
        FullName = "Nguyễn Văn A"
    }

    class qa1 {
        <<object : QaItem>>
        Id = q1...
        AskerId = u1...
        ResponderId = u2...
        Question = "Hồ sơ tuyển sinh gồm gì?"
        Category = Admission
        Status = Published
        IsPublic = true
        IsFeatured = true
        AnsweredAt = 2026-07-10
    }

    class dto1 {
        <<object : QaItemDto>>
        AskerFullName = "Trần Thị B"
        ResponderFullName = "Nguyễn Văn A"
        CategoryLabel = "Tuyển sinh"
        StatusLabel = "Đã công bố"
    }

    asker1 ..> qa1 : AskerId logic
    responder1 ..> qa1 : ResponderId logic
    qa1 --> dto1 : entity fields
    asker1 --> dto1 : enrich AskerFullName
    responder1 --> dto1 : enrich ResponderFullName
```

---

## 10. Sơ đồ Use Case — Use Case Diagram

**Hệ thống:** QaService (hỏi đáp / FAQ) — Port **5021**, DB **QaDb**, Gateway `/api/qa`.  
**Actors chính:** Người hỏi (Asker), Người trả lời / Admin.  
**Actor phụ (supporting):** UsersService — validate/enrich `AskerId` / `ResponderId`.

### 10.1 Sơ đồ tổng quan

```mermaid
flowchart TB
    subgraph Actors["Actors"]
        Asker(["«actor»<br/>Người hỏi<br/>(Asker)"])
        Responder(["«actor»<br/>Người trả lời / Admin"])
        Users(["«actor»<br/>UsersService"])
    end

    subgraph System["«system» QaService"]
        UC01(["UC-01 Xem danh sách Q&A"])
        UC02(["UC-02 Xem danh sách phân trang / tìm kiếm"])
        UC03(["UC-03 Xem chi tiết theo Id"])
        UC04(["UC-04 Đặt câu hỏi / Tạo Q&A"])
        UC05(["UC-05 Cập nhật / Trả lời"])
        UC06(["UC-06 Xóa Q&A"])
        UC07(["UC-07 Export CSV/XLSX"])
        UC08(["UC-08 Tải template import"])
        UC09(["UC-09 Import tạo mới (create-only)"])
        UC10(["UC-10 Kiểm tra sức khỏe dịch vụ"])
    end

    Asker --> UC01
    Asker --> UC02
    Asker --> UC03
    Asker --> UC04
    Asker --> UC05
    Asker --> UC06

    Responder --> UC01
    Responder --> UC02
    Responder --> UC03
    Responder --> UC04
    Responder --> UC05
    Responder --> UC06
    Responder --> UC07
    Responder --> UC08
    Responder --> UC09

    UC01 -.->|«include» enrich tên Asker/Responder| Users
    UC02 -.->|«include» enrich tên Asker/Responder| Users
    UC03 -.->|«include» enrich tên Asker/Responder| Users
    UC04 -.->|«include» validate AskerId / ResponderId| Users
    UC05 -.->|«include» validate AskerId / ResponderId| Users
    UC09 -.->|«include» resolve username| Users
    UC09 -.->|«include»| UC04
```

> Mermaid không có kiểu `usecaseDiagram` chuẩn UML; sơ đồ trên dùng flowchart với stereotype «actor» / «system» / quan hệ `include` / `extend`.

### 10.2 Sơ đồ theo gói chức năng

```mermaid
flowchart LR
    Asker(["Người hỏi"])
    Responder(["Người trả lời / Admin"])

    subgraph Browse["Gói: Tra cứu"]
        B1([List / paged])
        B2([Chi tiết theo Id])
        B3([Lọc category / status / featured / public])
        B4([Tìm kiếm q])
        B5([Non-Admin: public Published HOẶC AskerId==me])
    end

    subgraph AskAnswer["Gói: Hỏi & trả lời"]
        A1([Đặt câu hỏi])
        A2([Cập nhật / trả lời])
        A3([Xóa câu hỏi của mình])
        A4([Category 1–5])
        A5([Pending / Answered / Published / Closed])
        A6([IsPublic / IsFeatured])
    end

    subgraph AdminOps["Gói: Quản trị dữ liệu"]
        D1([Export])
        D2([Import template])
        D3([Import CREATE-ONLY — không upsert])
        D4([Xem toàn bộ Q&A])
    end

    Asker --> Browse
    Asker --> AskAnswer
    Responder --> Browse
    Responder --> AskAnswer
    Responder --> AdminOps
```

### 10.3 Actors

| Actor | Loại | Mô tả |
|-------|------|--------|
| **Người hỏi (Asker)** | Primary | JWT đã login; tạo/sửa/xóa Q&A của mình (`CanManageStaff(AskerId)`); xem `(IsPublic && Published)` **hoặc** `AskerId==me` |
| **Người trả lời / Admin** | Primary | Trả lời, công bố FAQ, bật `IsFeatured`/`IsPublic`; Admin xem mọi bản ghi + import/export |
| **UsersService** | Supporting | Validate `AskerId`/`ResponderId`; enrich `AskerFullName`/`ResponderFullName`; resolve username khi import |
| **Gateway / Auth** *(ngầm)* | Supporting | JWT edge; tiền điều kiện mọi UC API (trừ `/health`) |

### 10.4 Danh sách Use Case

| ID | Use Case | Actor chính | Include / Extend | API |
|----|----------|-------------|------------------|-----|
| UC-01 | Xem danh sách Q&A | Asker, Responder/Admin | Non-Admin: `(IsPublic && Published)` OR `AskerId==me`; include enrich | `GET /api/qa` |
| UC-02 | Xem phân trang / tìm kiếm | Asker, Responder/Admin | cùng visibility; filter category/status/featured/public/`q` | `GET /api/qa/paged` |
| UC-03 | Xem chi tiết theo Id | Asker, Responder/Admin | public Published **hoặc** `CanManageStaff(AskerId)` / Admin | `GET /api/qa/{id}` |
| UC-04 | Đặt câu hỏi / Tạo | Asker, Admin | `CanManageStaff(AskerId)`; validate Users | `POST /api/qa` |
| UC-05 | Cập nhật / Trả lời | Asker, Responder/Admin | asker hoặc Admin; có thể ghi Answer + đổi Status | `PUT /api/qa/{id}` |
| UC-06 | Xóa Q&A | Asker, Admin | `CanManageStaff(AskerId)` | `DELETE /api/qa/{id}` |
| UC-07 | Export CSV/XLSX | Admin | — | `GET /api/qa/export` |
| UC-08 | Tải template import | Admin | — | `GET /api/qa/import-template` |
| UC-09 | Import tạo mới | Admin | **CREATE-ONLY** — không upsert; include UC-04 | `POST /api/qa/import` |
| UC-10 | Health check | Hệ thống / Ops | kiểm tra `QaDb` | `GET /health` |

### 10.5 Quan hệ Include / Extend

| Quan hệ | Từ → Đến | Ý nghĩa |
|---------|----------|---------|
| «include» | UC-01…UC-03 → Enrich Users | Map AskerId/ResponderId → FullName |
| «include» | UC-04, UC-05 → Validate Users | AskerId (bắt buộc) / ResponderId (nếu có) phải tồn tại |
| «include» | UC-09 → UC-04 | Mỗi dòng import chỉ **tạo mới**, không cập nhật bản ghi cũ |
| «include» | UC-09 → Resolve username | Users GetByUsername / GetAll khi map Asker/Responder |
| «extend» | UC-05 ← Trả lời | Ghi `Answer` → có thể chuyển Answered; auto `AnsweredAt` |
| «extend» | UC-05 ← Công bố / nổi bật | Status=Published; `IsFeatured` / `IsPublic` |

### 10.6 Ràng buộc nghiệp vụ gắn Use Case

```text
«precondition» mọi UC CRUD/đọc (trừ health)
  └─ JWT hợp lệ (Authorize)

UC-01 / UC-02 Non-Admin visibility
  └─ (IsPublic && Status == Published) OR AskerId == claim sub

UC-03 GetById Non-Admin
  └─ cùng điều kiện; ngược lại Forbid nếu không CanManageStaff(AskerId)

UC-04 Create
  ├─ CanManageStaff(AskerId)
  ├─ Category ∈ 1–5
  ├─ Status ∈ Pending / Answered / Published / Closed (1–4)
  └─ IsPublic / IsFeatured tùy chọn

UC-05 Update
  ├─ CanManageStaff(existing.AskerId) HOẶC Role Admin
  ├─ CanManageStaff(dto.AskerId) khi đổi người hỏi
  └─ Answered/Published thường yêu cầu Answer không rỗng

UC-06 Delete
  └─ CanManageStaff(AskerId)

UC-09 Import
  ├─ Role == Admin
  └─ CREATE-ONLY — không upsert theo khóa nghiệp vụ

UC-07 / UC-08 / UC-09
  └─ Role == Admin

QaStatus
  └─ Pending=1, Answered=2, Published=3, Closed=4
```

---

## 11. User Story Mapping

**Persona:** Người hỏi (sinh viên/khách), Cán bộ tư vấn (người trả lời), Admin nội dung.

```text
EPIC: Hỏi đáp và FAQ (QaService)
│
├─ ACTIVITY: Gửi câu hỏi
│   ├─ US-01  Người dùng đặt câu hỏi theo chủ đề.
│   ├─ US-02  Gắn tags và ghi chú cho câu hỏi.
│   ├─ US-03  Chọn câu hỏi công khai hay riêng tư (IsPublic).
│   └─ US-04  Chỉ định người trả lời khi được phép.
│
├─ ACTIVITY: Xử lý và trả lời
│   ├─ US-05  Cán bộ nhập câu trả lời (bắt buộc khi chuyển Đã trả lời).
│   ├─ US-06  Ghi nhận mốc AnsweredAt tự động.
│   ├─ US-07  Công bố câu hỏi lên FAQ (Published).
│   ├─ US-08  Đánh dấu nổi bật (IsFeatured) và SortOrder.
│   └─ US-09  Đóng câu hỏi khi không xử lý tiếp.
│
├─ ACTIVITY: Tra cứu
│   ├─ US-10  Lọc theo người hỏi/chủ đề/trạng thái/nổi bật/công khai.
│   ├─ US-11  Tìm kiếm question/answer/tags/note.
│   ├─ US-12  Xem tên người hỏi và người trả lời (enrich).
│   └─ US-13  Non-Admin chỉ xem Q&A công khai đã công bố hoặc của mình.
│
└─ ACTIVITY: Quản trị dữ liệu
    ├─ US-14  Admin xem toàn bộ.
    ├─ US-15  Admin import danh sách Q&A (chỉ tạo mới).
    └─ US-16  Admin export/template CSV/XLSX.
```

### MoSCoW

| ID | Story | Priority | Cơ chế |
|----|-------|----------|--------|
| US-01 | Đặt câu hỏi | Must | POST |
| US-02 | Tags / note | Could | Tags/Note |
| US-03 | Công khai / riêng tư | Must | IsPublic |
| US-04 | Chỉ định responder | Should | ResponderId + authz |
| US-05 | Trả lời | Must | Answer + invariant |
| US-06 | AnsweredAt | Should | tự động trong Validate |
| US-07 | Công bố FAQ | Must | Status=3 |
| US-08 | Nổi bật / thứ tự | Should | IsFeatured / SortOrder |
| US-09 | Đóng | Should | Status=4 |
| US-10 | Filter | Must | askerId/category/status/isFeatured/isPublic |
| US-11 | Search | Should | Approximate |
| US-12 | Enrich tên | Must | UsersApiClient |
| US-13 | Visibility | Must | IsPublic + Published + owner |
| US-14 | Admin view | Must | role bypass |
| US-15 | Import | Should | create-only |
| US-16 | Export/template | Should | TabularIO |

---

## 12. Đánh giá thuộc tính chất lượng

| Thuộc tính | Hiện trạng | Đánh giá |
|------------|------------|----------|
| Modularity | Controller/App/Repo/Data/Integration tách rõ | Tốt |
| Data integrity | Invariant "Answered/Published cần Answer" | Khá; không có unique constraint nghiệp vụ |
| Cross-service consistency | HTTP sync, không cascade/event | Trung bình |
| Availability | Đọc không phụ thuộc Users (chỉ enrich); ghi phụ thuộc Users | Khá |
| Performance | List enrich bằng một `GetAll` users; detail gọi 1–2 lần | Chấp nhận được quy mô nhỏ |
| Pagination visibility | Lọc sau phân trang | Không chính xác |
| Security | Ownership dựa AskerId tại chỗ | Tốt; còn lỗ hổng ResponderId khi Update |
| Auditability | CreatedAt / AnsweredAt / UpdatedAt, thiếu actor | Trung bình |
| Scalability | Stateless app + SQL | Có thể scale ngang; Users calls tăng khi list |

### Khuyến nghị thiết kế

1. Đẩy điều kiện visibility (`IsPublic && Status==Published` OR `AskerId==me`) xuống repository trước phân trang.
2. Áp ràng buộc `ResponderId` cho `Update` giống `Create`.
3. Giới hạn quyền chuyển `Published` / bật `IsPublic` cho Admin hoặc moderator.
4. Cache name-map users (short TTL) để giảm `GetAll` mỗi lần list/export.
5. Thêm `CreatedBy`, `UpdatedBy` để audit hành vi trả lời.
6. Import nên resolve username một lần thành map thay vì `GetAll` cho từng dòng; cân nhắc khóa chống trùng để hỗ trợ upsert.
7. Thêm event `UserDeleted` để ẩn danh hoặc reassign Q&A mồ côi.
8. Typed HttpClient resilience: timeout, retry jitter, circuit breaker.
9. Thêm integration test cho visibility non-Admin, invariant Answer, phân trang và import lỗi từng dòng.

---

## 13. Dữ liệu

| Trường | Mô tả |
|--------|--------|
| `AskerId` / `ResponderId` | Người hỏi (bắt buộc) · người trả lời (tùy chọn) → Users |
| `Question` / `Answer` | Câu hỏi (≤1000) · câu trả lời (≤8000) |
| `Category` | 1 Chung · 2 Tuyển sinh · 3 Đào tạo · 4 Kỹ thuật · 5 Khác |
| `Status` | 1 Chờ trả lời · 2 Đã trả lời · 3 Đã công bố · 4 Đã đóng |
| `SortOrder` / `IsFeatured` / `IsPublic` | Thứ tự · nổi bật · công khai |
| `Tags` / `Note` | Tags (≤300) · ghi chú (≤500) |
| `CreatedAt` / `AnsweredAt` / `UpdatedAt` | Mốc tạo · trả lời · cập nhật |

## 14. API

| Method | Path | Role |
|--------|------|------|
| GET | `/api/qa` | All |
| GET | `/api/qa/paged` | All |
| GET | `/api/qa/{id}` | All |
| POST | `/api/qa` | All (CanManageStaff AskerId) |
| PUT/DELETE | `/api/qa/{id}` | All (CanManageStaff) |
| GET | `/api/qa/export` | Admin |
| GET/POST | import-template / import | Admin |
| GET | `/health` | — |

## 15. Enum

**`QaCategory`**

| Giá trị | Nhãn |
|---------|------|
| 1 | Chung |
| 2 | Tuyển sinh |
| 3 | Đào tạo |
| 4 | Kỹ thuật |
| 5 | Khác |

**`QaStatus`**

| Giá trị | Nhãn |
|---------|------|
| 1 | Chờ trả lời |
| 2 | Đã trả lời |
| 3 | Đã công bố |
| 4 | Đã đóng |

## 16. Chạy riêng

```bash
dotnet run --project backend/QaService
```
