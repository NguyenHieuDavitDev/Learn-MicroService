# ArticlesService

Quản lý **bài viết / tin tức**. Port **5020** → **ArticlesDb**. Gateway: `/api/articles`.

Phụ thuộc: `UsersService` (`:5005`) — validate / enrich `AuthorId`.

## Luồng tổng

`ArticlesController` → `IArticleAppService` / `ArticleAppService` → `IArticleRepository` / `ArticleRepository` → `ArticlesDbContext` → `ArticlesDb`.  
Validate / enrich tác giả: `IUsersApiClient` → UsersService.

---

## 1. Phân tích Class Diagram

Ký hiệu visibility: `+` public · `-` private · `#` protected · `~` internal · «interface» / «record» / «enumeration» / «static».  
`$` = static · `*` = extension method.

### 1.0 Cấu trúc thư mục ↔ lớp

```text
ArticlesService/
├── Program.cs                         ← Composition root (DI + middleware + /health)
├── ArticlesService.csproj             ← net10.0, EF SQL Server, Shared
├── appsettings.json                   ← Logging / AllowedHosts
├── Controllers/
│   └── ArticlesController.cs          ← ArticlesController
├── Data/
│   ├── ArticlesDbContext.cs           ← ArticlesDbContext
│   └── DatabaseBootstrap.cs           ← DatabaseBootstrap «static»
├── Dto/
│   └── ArticleDtos.cs                 ← ArticleDto, CreateArticleDto, UpdateArticleDto, ArticleLabels
├── Entities/
│   └── Article.cs                     ← ArticleCategory «enum», ArticleStatus «enum», Article
├── Messaging/
│   └── UsersApiClient.cs              ← ExternalUserDto, IUsersApiClient, UsersApiClient
├── Properties/
│   └── launchSettings.json            ← profile http :5020 (không phải class C#)
├── Repositories/
│   ├── IArticleRepository.cs          ← IArticleRepository «interface»
│   └── ArticleRepository.cs           ← ArticleRepository
└── Services/
    └── ArticleAppService.cs           ← IArticleAppService, ArticleAppService (partial), ArticleFields
```

| Thư mục / File | Stereotype UML | Vai trò trong Class Diagram |
|----------------|----------------|-----------------------------|
| `Program.cs` | «composition root» | Không phải class domain; wiring DI, pipeline, health |
| `Controllers/` | Presentation | HTTP + authz + map status |
| `Services/` | Application | Nghiệp vụ, validate, slug, import/export, map DTO |
| `Repositories/` | Persistence port/adapter | Truy vấn / ghi `Article` |
| `Data/` | Infrastructure EF | DbContext + bootstrap DB |
| `Entities/` | Domain model | Aggregate `Article` + 2 enum |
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

    class ArticlesController {
        -IArticleAppService articles
        +GetAll(Guid?, byte?, byte?) IActionResult
        +GetPaged(int, int, string?, Guid?, byte?, byte?, bool?) ActionResult
        +GetBySlug(string) IActionResult
        +GetById(Guid) IActionResult
        +Create(CreateArticleDto) IActionResult
        +Update(Guid, UpdateArticleDto) IActionResult
        +Delete(Guid) IActionResult
        +Export(string, string?, Guid?, byte?, byte?, bool?) IActionResult
        +ImportTemplate(string) IActionResult
        +Import(IFormFile, string?) ActionResult
        -ResolveFormat(string, string?) TabularFormat$
    }

    class IArticleAppService {
        <<interface>>
        +GetAllAsync(Guid?, byte?, byte?)
        +GetPagedAsync(PagedQuery, Guid?, byte?, byte?, bool?)
        +ExportAsync(string?, TabularFormat, Guid?, byte?, byte?, bool?)
        +GetImportTemplateAsync(TabularFormat)
        +ImportAsync(Stream, TabularFormat)
        +GetByIdAsync(Guid)
        +GetBySlugAsync(string)
        +CreateAsync(CreateArticleDto)
        +UpdateAsync(Guid, UpdateArticleDto)
        +DeleteAsync(Guid)
    }

    class ArticleAppService {
        <<partial>>
        +ImportHeaders string[]$
        -IArticleRepository articles
        -IUsersApiClient users
        -ValidateAsync(...) ArticleFields
        -MapListAsync(List~Article~)
        -MapOneAsync(Article)
        -ToDto(Article, string?) ArticleDto$
        -Trim(string?, int, bool) string?$
        -GenerateSlug(string) string$
        -NormalizeSlug(string?) string?$
        -ParseByte(string?, byte) byte$
        -ParseBool(string?) bool$
        -HyphenCollapseRegex() Regex$
        -SlugRegex() Regex$
    }

    class ArticleFields {
        <<record struct>>
        -string Title
        -string Slug
        -string? Summary
        -string Content
        -ArticleCategory Category
        -ArticleStatus Status
        -string? CoverImageUrl
        -string? Tags
        -DateTime? PublishedAt
    }

    class IArticleRepository {
        <<interface>>
        +GetPagedAsync(...)
        +SearchAllAsync(...)
        +GetAllAsync(Guid?, byte?, byte?)
        +GetByIdAsync(Guid)
        +GetBySlugAsync(string)
        +SlugExistsAsync(string, Guid?)
        +AddAsync(Article)
        +UpdateAsync(Article)
        +DeleteAsync(Guid)
    }

    class ArticleRepository {
        -ArticlesDbContext db
        -ApplyFilters(IQueryable, Guid?, byte?, byte?, bool?)$
        -ApplySearch(IQueryable, string?)$
    }

    class Article {
        +Guid Id
        +Guid AuthorId
        +string Title
        +string Slug
        +string? Summary
        +string Content
        +ArticleCategory Category
        +ArticleStatus Status
        +string? CoverImageUrl
        +string? Tags
        +bool IsFeatured
        +DateTime? PublishedAt
        +DateTime CreatedAt
        +DateTime? UpdatedAt
    }

    class ArticleCategory {
        <<enumeration>>
        News = 1
        Announcement = 2
        Guide = 3
        Blog = 4
        Other = 5
    }

    class ArticleStatus {
        <<enumeration>>
        Draft = 1
        Published = 2
        Archived = 3
    }

    class ArticleLabels {
        <<static>>
        +CategoryOf(ArticleCategory) string$
        +StatusOf(ArticleStatus) string$
        +IsValidCategory(byte) bool$
        +IsValidStatus(byte) bool$
    }

    class ArticlesDbContext {
        +DbSet~Article~ Articles
        #OnModelCreating(ModelBuilder)
    }

    class DatabaseBootstrap {
        <<static>>
        +ServiceDatabase Database$
        +string DatabaseName$
        +AddArticlesDatabase()*
        +InitializeArticlesDatabaseAsync()*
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

    class ArticleDto {
        <<record>>
        +Guid Id
        +Guid AuthorId
        +string? AuthorFullName
        +string Title
        +string Slug
        +byte Category
        +string CategoryLabel
        +byte Status
        +string StatusLabel
        +bool IsFeatured
        +DateTime? PublishedAt
    }

    class CreateArticleDto {
        <<record>>
        +Guid AuthorId
        +string Title
        +string? Slug
        +string Content
        +byte Category
        +byte Status
        +bool IsFeatured
    }

    class UpdateArticleDto {
        <<record>>
        +Guid AuthorId
        +string Title
        +string? Slug
        +string Content
        +byte Category
        +byte Status
        +bool IsFeatured
    }

    Program ..> ArticlesController : maps
    Program ..> DatabaseBootstrap : registers / initializes
    Program ..> IArticleRepository : DI
    Program ..> IArticleAppService : DI
    Program ..> IUsersApiClient : HttpClient DI
    ArticlesController --> IArticleAppService : dependency
    IArticleAppService <|.. ArticleAppService : realization
    ArticleAppService --> IArticleRepository : persists
    ArticleAppService --> IUsersApiClient : validates / enriches
    ArticleAppService ..> ArticleFields : validated values
    ArticleAppService ..> Article : creates / updates
    ArticleAppService ..> ArticleDto : maps
    ArticleAppService ..> ArticleLabels : labels / validity
    IArticleRepository <|.. ArticleRepository : realization
    ArticleRepository --> ArticlesDbContext : uses
    ArticlesDbContext "1" --> "*" Article : manages
    Article --> ArticleCategory : category
    Article --> ArticleStatus : status
    DatabaseBootstrap ..> ArticlesDbContext : configures
    IUsersApiClient <|.. UsersApiClient : realization
    UsersApiClient ..> ExternalUserDto : deserializes
    ArticlesController ..> CreateArticleDto : receives
    ArticlesController ..> UpdateArticleDto : receives
```

### 1.2 Quan hệ tổng hợp (UML)

| Quan hệ (UML) | Từ → Đến | Ý nghĩa trong ArticlesService |
|---------------|----------|-------------------------------|
| **Dependency** | `Program` → service/repo/client | Composition root đăng ký DI Scoped / HttpClient |
| **Dependency** | `ArticlesController` → `IArticleAppService` | Ủy thác toàn bộ nghiệp vụ |
| **Realization** | `ArticleAppService` → `IArticleAppService` | Application layer |
| **Realization** | `ArticleRepository` → `IArticleRepository` | Persistence adapter |
| **Realization** | `UsersApiClient` → `IUsersApiClient` | HTTP sang UsersService |
| **Association (EF)** | `ArticlesDbContext` → `Article` | 1 context quản lý N `Articles` |
| **Dependency** | `Article` → `ArticleCategory`, `ArticleStatus` | Enum lưu TINYINT |
| **Dependency** | `ArticleAppService` → `ArticleFields` | Value đã validate trước khi gán entity |
| **Dependency** | `ArticleAppService` → `ArticleLabels` | Label + kiểm tra category/status hợp lệ |
| **Mapping** | `Article` + `ExternalUserDto` → `ArticleDto` | Enrich `AuthorFullName` |
| **Dependency logic** | `Article.AuthorId` → `User.Id` | Cross-service, không FK SQL |
| **Generalization** | `ArticlesController` → `ControllerBase` | ASP.NET Core MVC |
| **Generalization** | `ArticlesDbContext` → `DbContext` | EF Core |
| **Uses (Shared)** | Controller/Service → `PagedQuery`, `TabularIO`, `AppRoles`, `CanManageStaff` | Pagination, import/export, auth helpers |

> Khác với ChaptersService: `Article` **lưu trực tiếp `AuthorId`**, nên phân quyền `CanManageStaff(AuthorId)` không phụ thuộc enrich thành công từ service ngoài (không có fail-open như ownership qua CourseId).

---

### 1.3 `Program.cs` — Composition root

| Mục | Nội dung |
|-----|----------|
| **Tên** | `Program` (top-level statements) |
| **Stereotype** | «composition root» / «bootstrap» |
| **File** | `Program.cs` |

| Nhóm | Thành phần đăng ký / cấu hình | Visibility hiệu dụng |
|------|-------------------------------|----------------------|
| Config | `EnvLoader.Load()`, `WebApplication.CreateBuilder` | entry-point |
| HTTP | `AddControllers` + camelCase JSON, `AddOpenApi` | public API surface |
| Auth/CORS | `AddSharedJwtAuthentication`, `AddFrontendCors` | Shared |
| Data | `AddArticlesDatabase` → `ArticlesDbContext` | extension `*` |
| Messaging | `AddHttpClient<IUsersApiClient, UsersApiClient>` + `InternalServiceKeyHandler` | Typed client |
| App DI | `AddScoped<IArticleRepository, ArticleRepository>` | Scoped |
| App DI | `AddScoped<IArticleAppService, ArticleAppService>` | Scoped |
| Startup | `InitializeArticlesDatabaseAsync()` | ensure DB |
| Pipeline | CORS → Authentication → Authorization → `MapControllers` | middleware |
| Health | `GET /health` kiểm `ArticlesDbContext.Database.CanConnectAsync` | anonymous |

**Mối quan hệ**

- **Creates / Wires**: toàn bộ đồ thị phụ thuộc của Class Diagram.
- **Depends on**: `DatabaseBootstrap`, Shared Auth/Config, typed HttpClient Users.
- **Không** chứa logic nghiệp vụ Article.

**Cấu hình liên quan (không phải class)**

| File | Nội dung liên quan Class Diagram |
|------|----------------------------------|
| `appsettings.json` | Logging; connection string/JWT lấy từ env (Shared) |
| `Properties/launchSettings.json` | Profile `http` → `http://localhost:5020` |
| `ArticlesService.csproj` | `net10.0`, EF SQL Server, reference `Shared` |

---

### 1.4 `Controllers/` — Presentation

#### `ArticlesController`

| Mục | Nội dung |
|-----|----------|
| **Tên lớp (Class Name)** | `ArticlesController` |
| **Namespace** | `ArticlesService.Controllers` |
| **File** | `Controllers/ArticlesController.cs` |
| **Kế thừa** | `ControllerBase` |
| **Attributes** | `[ApiController]`, `[Route("api/articles")]`, `[Authorize]` |
| **DI** | Primary constructor `ArticlesController(IArticleAppService articles)` |

**Thuộc tính (Attributes)**

| Visibility | Tên | Kiểu | Ghi chú |
|------------|-----|------|---------|
| `-` private (primary ctor) | `articles` | `IArticleAppService` | Inject qua primary constructor |

**Phương thức (Operations)**

| Visibility | Signature | Route / Quyền | Vai trò |
|------------|-----------|---------------|---------|
| `+` | `GetAll(Guid? authorId, byte? category, byte? status)` | `GET /` · `AppRoles.All` | Admin: full; non-Admin: `Status==Published` hoặc `AuthorId==me` |
| `+` | `GetPaged(int page, int pageSize, string? q, Guid? authorId, byte? category, byte? status, bool? isFeatured)` | `GET /paged` · All | Phân trang; non-Admin lọc **sau** page (TotalCount local) |
| `+` | `GetBySlug(string slug)` | `GET /slug/{slug}` · All | 404 / Forbid nếu chưa publish và không quản lý được author |
| `+` | `GetById(Guid id)` | `GET /{id}` · All | 404 / Forbid theo publish + `CanManageStaff(AuthorId)` |
| `+` | `Create(CreateArticleDto dto)` | `POST /` · All | `CanManageStaff(dto.AuthorId)` rồi tạo |
| `+` | `Update(Guid id, UpdateArticleDto dto)` | `PUT /{id}` · All | Kiểm quyền author **cũ và mới** |
| `+` | `Delete(Guid id)` | `DELETE /{id}` · All | Ownership rồi hard delete |
| `+` | `Export(string format, string? q, Guid? authorId, byte? category, byte? status, bool? isFeatured)` | `GET /export` · Admin | CSV/XLSX |
| `+` | `ImportTemplate(string format)` | `GET /import-template` · Admin | File mẫu |
| `+` | `Import(IFormFile file, string? format)` | `POST /import` · Admin · ≤10MB | Upsert theo Slug |
| `-` static | `ResolveFormat(string fileName, string? format)` | — | Query `format` hoặc đuôi `.csv`/`.xlsx` |

**Mối quan hệ**

- **Dependency** → `IArticleAppService` (Scoped DI).
- **Dependency** → DTO: `ArticleDto`, `CreateArticleDto`, `UpdateArticleDto`.
- **Uses (Shared)** → `AppRoles`, `User.GetUserId()`, `User.CanManageStaff()`, `PagedQuery`/`PagedResultDto`, `TabularFormatParser`, `TabularFileResult`.
- **Không** gọi Repository / DbContext / UsersApiClient trực tiếp (ownership dựa `AuthorId` trong DTO đã có sẵn).

---

### 1.5 `Services/` — Application layer

#### `IArticleAppService` / `ArticleAppService`

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `IArticleAppService` «interface», `ArticleAppService` (`partial class`) |
| **Namespace** | `ArticlesService.Services` |
| **File** | `Services/ArticleAppService.cs` |
| **DI** | Primary constructor `(IArticleRepository articles, IUsersApiClient users)` |

> `partial` vì dùng `[GeneratedRegex]` (source generator) cho `HyphenCollapseRegex` / `SlugRegex`.

**Thuộc tính `ArticleAppService`**

| Visibility | Tên | Kiểu | Ghi chú |
|------------|-----|------|---------|
| `+` static readonly | `ImportHeaders` | `string[]` | 11 cột: AuthorUsername … PublishedAt |
| `-` private (primary ctor) | `articles` | `IArticleRepository` | Persist |
| `-` private (primary ctor) | `users` | `IUsersApiClient` | Validate/enrich tác giả |

**Phương thức public (`IArticleAppService` / impl)**

| Visibility | Signature | Kết quả |
|------------|-----------|---------|
| `+` | `GetAllAsync(Guid? authorId, byte? category, byte? status)` | `List<ArticleDto>` đã enrich |
| `+` | `GetPagedAsync(PagedQuery, Guid?, byte?, byte?, bool? isFeatured)` | `PagedResultDto<ArticleDto>` |
| `+` | `ExportAsync(string? q, TabularFormat, Guid?, byte?, byte?, bool?)` | `byte[]` tabular |
| `+` | `GetImportTemplateAsync(TabularFormat)` | `byte[]` template |
| `+` | `ImportAsync(Stream, TabularFormat)` | `ImportResult` (created/updated/skipped/errors) |
| `+` | `GetByIdAsync(Guid)` | `(ArticleDto?, string? Error)` |
| `+` | `GetBySlugAsync(string)` | `(ArticleDto?, string?)` — normalize slug trước |
| `+` | `CreateAsync(CreateArticleDto)` | `(ArticleDto?, string?)` |
| `+` | `UpdateAsync(Guid, UpdateArticleDto)` | `(ArticleDto?, string?)` |
| `+` | `DeleteAsync(Guid)` | `(bool Success, string? Error)` |

**Phương thức private**

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `-` | `ValidateAsync(... , Guid? excludeId)` | Invariant nghiệp vụ + slug + trả `ArticleFields` |
| `-` | `MapListAsync(List<Article>)` | `GetNameMapAsync` rồi `ToDto` từng phần tử |
| `-` | `MapOneAsync(Article)` | `GetByIdAsync` user rồi `ToDto` |
| `-` static | `ToDto(Article, string? authorName)` | Map + `ArticleLabels` |
| `-` static | `Trim(string?, int, out bool)` | Chuẩn hóa độ dài field text |
| `-` static | `GenerateSlug(string title)` | Bỏ dấu + slug hóa tiêu đề |
| `-` static | `NormalizeSlug(string?)` | Chuẩn hóa + validate theo `SlugRegex` |
| `-` static | `ParseByte` / `ParseBool` | Parse cột import |
| `-` static | `HyphenCollapseRegex()` / `SlugRegex()` | `[GeneratedRegex]` |

**Nested type**

| Mục | Nội dung |
|-----|----------|
| **Tên** | `ArticleFields` «record struct» private |
| **Fields** | `Title`, `Slug`, `Summary`, `Content`, `Category`, `Status`, `CoverImageUrl`, `Tags`, `PublishedAt` |
| **Vai trò** | Value object tạm sau validate, trước khi gán `Article` |

**Quy tắc `ValidateAsync` (invariants)**

| Rule | Điều kiện |
|------|-----------|
| AuthorId | ≠ `Guid.Empty` và tồn tại qua Users API |
| Title | trim, dài `1–250` |
| Slug | nếu trống → `GenerateSlug(title)`; ngược lại `NormalizeSlug`; dài `1–280`; unique (`SlugExistsAsync`) |
| Content | trim, dài `1–16000` |
| Category | `IsValidCategory` → `1–5` |
| Status | `IsValidStatus` → `1–3` |
| Summary / CoverImageUrl / Tags | max `500` / `500` / `300` |
| PublishedAt | nếu `Published` mà null → gán `UtcNow`; nếu `Draft` → giữ null nếu chưa có |

**Mối quan hệ**

- **Realization**: `ArticleAppService` implements `IArticleAppService`.
- **Uses**: `IArticleRepository`, `IUsersApiClient`.
- **Creates / Updates**: `Article` (set `UpdatedAt = UtcNow` khi update).
- **Maps to**: `ArticleDto`; **Uses**: `CreateArticleDto`, `UpdateArticleDto`, `ArticleLabels`, `ExternalUserDto`.
- **Uses (Shared)**: `TabularIO`, `ImportResult`, `PagedQuery` / `PagedResultDto`.
- **Được dùng bởi**: `ArticlesController`.

---

### 1.6 `Repositories/` — Persistence

#### `IArticleRepository`

| Mục | Nội dung |
|-----|----------|
| **Tên** | `IArticleRepository` «interface» |
| **Namespace** | `ArticlesService.Repositories` |
| **File** | `Repositories/IArticleRepository.cs` |

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `+` | `GetPagedAsync(page, pageSize, q, authorId?, category?, status?, isFeatured?)` | Page + TotalCount |
| `+` | `SearchAllAsync(q, authorId?, category?, status?, isFeatured?)` | Toàn bộ khớp filter (export) |
| `+` | `GetAllAsync(authorId?, category?, status?)` | List không search text |
| `+` | `GetByIdAsync(Guid)` | `Article?` (tracked khi cần update) |
| `+` | `GetBySlugAsync(string)` | Tra theo slug |
| `+` | `SlugExistsAsync(string, Guid? excludeId)` | Guard unique slug |
| `+` | `AddAsync(Article)` | Insert + SaveChanges |
| `+` | `UpdateAsync(Article)` | Update + SaveChanges |
| `+` | `DeleteAsync(Guid)` | Hard delete; `false` nếu không thấy |

#### `ArticleRepository`

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `ArticleRepository` |
| **Namespace** | `ArticlesService.Repositories` |
| **File** | `Repositories/ArticleRepository.cs` |
| **Implements** | `IArticleRepository` |
| **DI** | Primary constructor `(ArticlesDbContext db)` |

**Thuộc tính**

| Visibility | Tên | Kiểu |
|------------|-----|------|
| `-` private (primary ctor) | `db` | `ArticlesDbContext` |

**Phương thức private**

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `-` static | `ApplyFilters(IQueryable<Article>, Guid?, byte?, byte?, bool?)` | Filter AuthorId / Category / Status / IsFeatured |
| `-` static | `ApplySearch(IQueryable<Article>, string? q)` | `WhereApproximate` trên Title, Slug, Summary, Tags |

**Thiết kế truy vấn**

| Hành vi | Chi tiết |
|---------|----------|
| Sort mặc định | `PublishedAt ?? CreatedAt` giảm dần → `Title` |
| List/page/search | `AsNoTracking()` |
| GetById / GetBySlug | tracking (phục vụ Update) |
| Delete | `FindAsync` → `Remove` → SaveChanges |

**Mối quan hệ**

- **Realization** → `IArticleRepository`.
- **Dependency** → `ArticlesDbContext`.
- **Uses (Shared)** → `WhereApproximate` (`Shared.Search`).
- **Được dùng bởi**: `ArticleAppService`.

---

### 1.7 `Data/` — EF Core infrastructure

#### `ArticlesDbContext`

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `ArticlesDbContext` |
| **Namespace** | `ArticlesService.Data` |
| **File** | `Data/ArticlesDbContext.cs` |
| **Kế thừa** | `DbContext` |

**Thuộc tính**

| Visibility | Tên | Kiểu |
|------------|-----|------|
| `+` | `Articles` | `DbSet<Article>` |

**Phương thức**

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `+` ctor | `ArticlesDbContext(DbContextOptions<ArticlesDbContext>)` | DI options (primary ctor) |
| `#` | `OnModelCreating(ModelBuilder)` | Table/index/maxlength/conversion |

**Mapping trong `OnModelCreating`**

| Cấu hình | Giá trị |
|----------|---------|
| Table | `Articles` |
| PK | `Id` |
| Indexes | `AuthorId`; unique `Slug`; `Category`; `Status`; `PublishedAt`; `(Status, IsFeatured)` |
| MaxLength | Title 250, Slug 280 (non-unicode), Summary 500, Content 16000, CoverImageUrl 500 (non-unicode), Tags 300 |
| Conversion | `Category` → `byte`, `Status` → `byte` |
| Column type | `CreatedAt` / `UpdatedAt` / `PublishedAt` → `datetime2(7)` |

**Mối quan hệ**

- **Association** `1` → `*` `Article`.
- **Được dùng bởi**: `ArticleRepository`, endpoint `/health` trong `Program`.

#### `DatabaseBootstrap`

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `DatabaseBootstrap` «static» |
| **Namespace** | `ArticlesService.Data` |
| **File** | `Data/DatabaseBootstrap.cs` |

| Visibility | Thành viên | Kiểu / Signature | Vai trò |
|------------|------------|------------------|---------|
| `+` static | `Database` | `ServiceDatabase` | `ServiceDatabase.Articles` |
| `+` static | `DatabaseName` | `string` | Default DB name |
| `+` static `*` | `AddArticlesDatabase(IServiceCollection, IConfiguration)` | extension | Đăng ký EF |
| `+` static `*` | `InitializeArticlesDatabaseAsync(IHost)` | extension | Ensure/create DB lúc startup |

**Mối quan hệ**

- **Dependency** → `ArticlesDbContext`, Shared `AddServiceDatabase` / `InitializeServiceDatabaseAsync`.
- **Được gọi bởi**: `Program.cs`.

---

### 1.8 `Entities/` — Domain model

#### `ArticleCategory` «enumeration»

| Literal | Value | Ý nghĩa |
|---------|-------|---------|
| `News` | 1 | Tin tức |
| `Announcement` | 2 | Thông báo |
| `Guide` | 3 | Hướng dẫn |
| `Blog` | 4 | Blog |
| `Other` | 5 | Khác |

#### `ArticleStatus` «enumeration»

| Literal | Value | Ý nghĩa |
|---------|-------|---------|
| `Draft` | 1 | Nháp |
| `Published` | 2 | Đã xuất bản |
| `Archived` | 3 | Lưu trữ |

#### `Article`

| Mục | Nội dung |
|-----|----------|
| **Tên lớp (Class Name)** | `Article` |
| **Namespace** | `ArticlesService.Entities` |
| **File** | `Entities/Article.cs` |
| **Stereotype** | Entity / Aggregate root (trong biên giới Articles) |

**Thuộc tính (Attributes)**

| Visibility | Tên | Kiểu | Ràng buộc / ghi chú |
|------------|-----|------|---------------------|
| `+` | `Id` | `Guid` | PK |
| `+` | `AuthorId` | `Guid` | FK logic → Users/UserProfiles |
| `+` | `Title` | `string` | Required, ≤ 250 |
| `+` | `Slug` | `string` | Unique, ≤ 280, non-unicode |
| `+` | `Summary` | `string?` | ≤ 500 |
| `+` | `Content` | `string` | Required, ≤ 16000 |
| `+` | `Category` | `ArticleCategory` | Default `News` |
| `+` | `Status` | `ArticleStatus` | Default `Draft` |
| `+` | `CoverImageUrl` | `string?` | ≤ 500 |
| `+` | `Tags` | `string?` | ≤ 300, phân tách dấu phẩy |
| `+` | `IsFeatured` | `bool` | Nổi bật |
| `+` | `PublishedAt` | `DateTime?` | Ngày xuất bản |
| `+` | `CreatedAt` | `DateTime` | UTC |
| `+` | `UpdatedAt` | `DateTime?` | Có, cập nhật khi Update |

**Phương thức**: không (anemic entity; hành vi ở AppService).

**Mối quan hệ**

- **Dependency** → `ArticleCategory`, `ArticleStatus`.
- **Managed by** → `ArticlesDbContext`.
- **Không** có navigation property tới User (author enrich qua API).

---

### 1.9 `Dto/` — Data Transfer Objects

File: `Dto/ArticleDtos.cs` · Namespace: `ArticlesService.Dto`

#### `ArticleDto` «record»

| Visibility | Thuộc tính | Kiểu | Nguồn |
|------------|------------|------|-------|
| `+` | `Id`, `AuthorId`, `Title`, `Slug`, `Summary`, `Content`, `CoverImageUrl`, `Tags`, `IsFeatured`, `PublishedAt`, `CreatedAt`, `UpdatedAt` | từ `Article` | persist |
| `+` | `AuthorFullName` | `string?` | enrich từ `ExternalUserDto.FullName` |
| `+` | `Category` / `Status` | `byte` | cast enum |
| `+` | `CategoryLabel` / `StatusLabel` | `string` | `ArticleLabels.CategoryOf` / `StatusOf` |

#### `CreateArticleDto` / `UpdateArticleDto` «record»

| Visibility | Thuộc tính chung | Ghi chú |
|------------|------------------|---------|
| `+` | `AuthorId`, `Title`, `Content` | bắt buộc nghiệp vụ |
| `+` | `Slug` | `string?` — null → auto từ Title |
| `+` | `Summary`, `CoverImageUrl`, `Tags`, `PublishedAt` | optional |
| `+` | `Category`, `Status` | `byte` |
| `+` | `IsFeatured` | `bool` |

Hai record cùng shape; tách Create/Update để rõ semantics API.

#### `ArticleLabels` «static»

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `+` static | `CategoryOf(ArticleCategory)` | `"Tin tức"` / `"Thông báo"` / … |
| `+` static | `StatusOf(ArticleStatus)` | `"Nháp"` / `"Đã xuất bản"` / `"Lưu trữ"` |
| `+` static | `IsValidCategory(byte)` | `Enum.IsDefined(typeof(ArticleCategory), value)` |
| `+` static | `IsValidStatus(byte)` | `Enum.IsDefined(typeof(ArticleStatus), value)` |

**Mối quan hệ DTO**

- Controller **nhận** Create/Update; **trả** ArticleDto.
- AppService **map** Entity (+ authorName) → ArticleDto.
- `ArticleLabels` **dùng bởi** AppService khi validate/map.

---

### 1.10 `Messaging/` — HTTP client tới UsersService

File: `Messaging/UsersApiClient.cs` · Namespace: `ArticlesService.Messaging`

#### `ExternalUserDto` «record»

| Visibility | Tên | Kiểu | Vai trò |
|------------|-----|------|---------|
| `+` | `Id` | `Guid` | Users.Id → `AuthorId` |
| `+` | `Username` | `string` | Import theo username |
| `+` | `FullName` | `string` | Enrich `AuthorFullName` |
| `+` | `Email` | `string?` | Bổ sung |

#### `IUsersApiClient` «interface»

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `+` | `GetByIdAsync(Guid)` | Validate AuthorId / enrich 1 bản ghi |
| `+` | `GetByUsernameAsync(string)` | Import theo `AuthorUsername` (case-insensitive) |
| `+` | `GetAllAsync()` | List users |
| `+` | `GetNameMapAsync()` | `Dictionary<Guid, string>` (Id → FullName) cho map hàng loạt |

#### `UsersApiClient`

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `UsersApiClient` |
| **Implements** | `IUsersApiClient` |
| **DI** | Primary constructor `(HttpClient http)` |

**Thuộc tính**

| Visibility | Tên | Kiểu |
|------------|-----|------|
| `-` private (primary ctor) | `http` | `HttpClient` |

**Phương thức**

| Visibility | Signature | Hành vi lỗi |
|------------|-----------|-------------|
| `+` | `GetByIdAsync` | `GET api/users/{id}` — catch → `null` |
| `+` | `GetByUsernameAsync` | `GetAll` rồi FirstOrDefault theo username |
| `+` | `GetAllAsync` | `GET api/users` — catch → `[]` |
| `+` | `GetNameMapAsync` | `ToDictionary(u => u.Id, u => u.FullName)` |

**Mối quan hệ**

- **Realization** → `IUsersApiClient`.
- **Deserializes** → `ExternalUserDto`.
- **Được inject** vào `ArticleAppService`.
- **HTTP base**: `USERS_SERVICE_URL` / `UsersService:BaseUrl` / default `http://localhost:5005/`.
- **Auth nội bộ**: `InternalServiceKeyHandler` (Shared) gắn trong `Program`.

> Fail-soft (`null`/`[]`): nếu Users API lỗi lúc **enrich**, `AuthorFullName` chỉ bị null (không lộ dữ liệu, không fail-open) vì ownership dựa `AuthorId` lưu tại chỗ. Nhưng khi **validate create/update**, `GetByIdAsync` lỗi → coi như "không tìm thấy tác giả" → chặn ghi.

---

### 1.11 `Properties/` — Launch profile (không phải class)

| Mục | Nội dung |
|-----|----------|
| **File** | `Properties/launchSettings.json` |
| **Stereotype** | «configuration» |
| **Profile** | `http` |
| **applicationUrl** | `http://localhost:5020` |
| **ASPNETCORE_ENVIRONMENT** | `Development` |

Không xuất hiện trên Class Diagram C#; quyết định **deployment address** khi `dotnet run`.

---

### 1.12 Ma trận lớp × thư mục (tóm tắt nhanh)

| Class / Type | Thư mục | Visibility chính | Quan hệ then chốt |
|--------------|---------|------------------|-------------------|
| `Program` | root | entry | wires tất cả |
| `ArticlesController` | Controllers | `+` actions, `-` field | → AppService |
| `IArticleAppService` / `ArticleAppService` | Services | `+` API, `-` helpers | → Repository, UsersClient |
| `ArticleFields` | Services (nested) | `-` | value sau validate |
| `IArticleRepository` / `ArticleRepository` | Repositories | `+` CRUD | → DbContext |
| `ArticlesDbContext` | Data | `+` DbSet, `#` OnModelCreating | → Article |
| `DatabaseBootstrap` | Data | `+` static `*` | → DbContext |
| `Article` / `ArticleCategory` / `ArticleStatus` | Entities | `+` props / literals | domain |
| `ArticleDto` / Create / Update / `ArticleLabels` | Dto | `+` | boundary API |
| `ExternalUserDto` / `IUsersApiClient` / `UsersApiClient` | Messaging | `+` / `-` HttpClient | ACL Users |
| `launchSettings.json` | Properties | n/a | port 5020 |

---

## 2. Phân tích thiết kế dữ liệu

### 2.1 Lược đồ quan hệ

```mermaid
erDiagram
    ARTICLES {
        uniqueidentifier Id PK
        uniqueidentifier AuthorId
        nvarchar_250 Title
        varchar_280 Slug UK
        nvarchar_500 Summary
        nvarchar_16000 Content
        tinyint Category
        tinyint Status
        varchar_500 CoverImageUrl
        nvarchar_300 Tags
        bit IsFeatured
        datetime2 PublishedAt
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }

    USERS_LOGICAL {
        uniqueidentifier Id PK
        string Username
        string FullName
    }

    USERS_LOGICAL ||--o{ ARTICLES : "AuthorId logic"
```

### 2.2 Index

| Index | Mục đích |
|-------|----------|
| `AuthorId` | List bài theo tác giả |
| Unique `Slug` | Invariant slug duy nhất (URL) |
| `Category` | Lọc loại bài |
| `Status` | Lọc trạng thái |
| `PublishedAt` | Sắp xếp/lọc theo ngày xuất bản |
| `(Status, IsFeatured)` | Truy vấn bài nổi bật đã xuất bản |

### 2.3 Nhất quán cross-service

- Xóa User không tự cascade Articles vì không có FK/message consumer.
- Đổi tên tác giả (`FullName`) được phản ánh khi đọc vì DTO enrich thời gian thực.
- UsersService tạm lỗi làm validation create/update thất bại (fail-closed).
- Bài viết vẫn tồn tại nếu User đã bị xóa, trở thành bản ghi mồ côi logic (chỉ mất `AuthorFullName`).

Khuyến nghị: UsersService phát `UserDeletedEvent`; ArticlesService consume để reassign/archive bài, hoặc kiểm tra tham chiếu trước khi xóa User.

---

## 3. Phân tích bảo mật và phân quyền

### 3.1 Ma trận quyền

| Hành động | Admin | Tác giả (owner) | User khác |
|-----------|-------|-----------------|-----------|
| List/paged | Tất cả | Bài của mình + bài Published | Chỉ bài Published |
| Detail / slug | Có | Có | Chỉ khi Published |
| Create | Có | Có (AuthorId = mình) | Không |
| Update | Có | Author cũ và mới đều thuộc mình | Không |
| Delete | Có | Có | Không |
| Import/export | Có | Không | Không |

### 3.2 Cách xác định ownership

`Article` **lưu trực tiếp `AuthorId`**, nên quyền được kiểm ngay không cần enrich:

```text
Article.AuthorId
      │
      ▼
User.CanManageStaff(AuthorId)
```

Với đọc (list/detail), non-Admin còn được xem mọi bài `Status == Published` bất kể tác giả.

### 3.3 Rủi ro và ghi chú

1. **Phân trang non-Admin không chính xác**  
   Service phân trang toàn bộ trước, Controller mới lọc `Status==Published || AuthorId==me` trên page hiện tại rồi đặt `TotalCount = filtered.Count`. Có thể trả page rỗng dù còn bài phù hợp ở page khác.

2. **Không fail-open (khác ChaptersService)**  
   Vì ownership dựa `AuthorId` lưu tại chỗ, UsersService lỗi chỉ làm mất `AuthorFullName` khi đọc; không vượt được ownership check.

3. **Validate create/update fail-closed**  
   `ValidateAsync` gọi `users.GetByIdAsync(authorId)`; nếu Users lỗi → coi như "không tìm thấy tác giả" → chặn ghi.

4. **Slug race**  
   `SlugExistsAsync` guard ở app-layer, nhưng unique index DB mới là chốt chặn cuối chống trùng slug khi ghi đồng thời.

Khuyến nghị ưu tiên:

- Lọc `authorId`/`status` xuống repository **trước** phân trang cho non-Admin.
- Thêm timeout, retry có giới hạn, circuit breaker cho Users HTTP.
- Cân nhắc caching name-map để giảm `GetAll` users mỗi lần list.

---

## 4. Các sơ đồ Trình tự — Sequence Diagram

### 4.1 Tạo bài viết

```mermaid
sequenceDiagram
    autonumber
    actor Author as Tác giả / Admin
    participant GW as Gateway
    participant C as ArticlesController
    participant S as ArticleAppService
    participant UA as UsersApiClient
    participant US as UsersService
    participant R as ArticleRepository
    participant DB as ArticlesDb

    Author->>GW: POST /api/articles + JWT + DTO
    GW->>C: forward
    C->>C: CanManageStaff(dto.AuthorId)
    alt Không có quyền
        C-->>Author: 403
    else Có quyền
        C->>S: CreateAsync(dto)
        S->>UA: GetByIdAsync(AuthorId)
        UA->>US: GET /api/users/{id} + Internal Key
        alt Tác giả không tồn tại
            S-->>Author: 400
        else Hợp lệ
            S->>S: Validate + slug (generate/normalize)
            S->>R: SlugExistsAsync(slug, exclude=null)
            alt Slug trùng / validate lỗi
                S-->>Author: 400
            else OK
                S->>R: AddAsync(Article)
                R->>DB: INSERT
                S->>UA: GetByIdAsync (enrich FullName)
                S-->>Author: 201 ArticleDto
            end
        end
    end
```

### 4.2 Cập nhật (đổi tác giả)

```mermaid
sequenceDiagram
    autonumber
    actor Author
    participant C as ArticlesController
    participant S as ArticleAppService
    participant R as ArticleRepository

    Author->>C: PUT /api/articles/{id}
    C->>S: GetByIdAsync(id)
    S->>R: GetByIdAsync
    C->>C: CanManageStaff(AuthorId cũ)
    C->>C: CanManageStaff(dto.AuthorId mới)
    alt Thiếu quyền một trong hai
        C-->>Author: 403
    else Đủ quyền
        C->>S: UpdateAsync(id, dto)
        S->>S: Validate + slug (exclude id)
        S->>R: SlugExistsAsync(exclude id)
        S->>R: UpdateAsync (set UpdatedAt)
        S-->>Author: 200 ArticleDto
    end
```

### 4.3 Import upsert theo Slug

```mermaid
sequenceDiagram
    autonumber
    actor Admin
    participant C as ArticlesController
    participant S as ArticleAppService
    participant UA as UsersApiClient
    participant R as ArticleRepository

    Admin->>C: POST /import CSV/XLSX
    C->>S: ImportAsync(stream, format)
    loop từng dòng
        S->>S: require AuthorUsername/Title/Content
        S->>UA: GetByUsernameAsync(AuthorUsername)
        Note over UA: GetAll users rồi lọc ignore-case
        alt Không tìm thấy tác giả
            S->>S: ImportRowError
        else Tìm thấy
            S->>R: GetBySlugAsync(normalized slug)
            alt Chưa có
                S->>S: CreateAsync
            else Đã có
                S->>S: UpdateAsync
            end
        end
    end
    S-->>Admin: ImportResult
```

### 4.4 Đọc danh sách non-Admin

```mermaid
sequenceDiagram
    autonumber
    actor Author
    participant C as ArticlesController
    participant S as ArticleAppService
    participant R as ArticleRepository
    participant UA as UsersApiClient

    Author->>C: GET /paged?page=2
    C->>S: GetPagedAsync (chưa truyền filter owner)
    S->>R: Query page 2 toàn hệ thống
    S->>UA: GetNameMapAsync tất cả users
    S-->>C: PagedResult đã enrich
    C->>C: lọc Items (Status==Published || AuthorId==me)
    C-->>Author: totalCount = số item còn lại trên page
    Note over C: Có thể sai totalPages và bỏ sót bài ở page khác
```

---

## 5. Sơ đồ Hoạt động — Activity Diagram

### 5.1 Create / Update

```mermaid
flowchart TD
    A([Create / Update]) --> B{JWT hợp lệ?}
    B -->|Không| Z0([401])
    B -->|Có| C{CanManageStaff AuthorId?<br/>Update: cả cũ và mới}
    C -->|Không| Z2([403])
    C -->|Có| D{Tác giả tồn tại?}
    D -->|Không| Z1([400])
    D -->|Có| E[Chuẩn hóa slug<br/>generate/normalize]
    E --> F{Slug unique?<br/>Title/Content/Category/Status/text hợp lệ?}
    F -->|Không| Z1
    F -->|Có| G{Create hay Update?}
    G -->|Create| H[New Guid + CreatedAt + INSERT]
    G -->|Update| I[Gán field + UpdatedAt + UPDATE]
    H --> J[Auto PublishedAt nếu Published]
    I --> J
    J --> K[Enrich AuthorFullName + labels]
    K --> L([201 / 200])
```

### 5.2 Import

```mermaid
flowchart TD
    A([Admin import]) --> B{File có dữ liệu ≤ 10MB?}
    B -->|Không| Z0([400])
    B -->|Có| C[Read rows]
    C --> D{Required fields hợp lệ?<br/>AuthorUsername/Title/Content}
    D -->|Không| E[Thêm row error]
    D -->|Có| F[Resolve AuthorUsername]
    F --> G{Tác giả tìm thấy?}
    G -->|Không| E
    G -->|Có| H{Slug đã tồn tại?}
    H -->|Không| I[Create]
    H -->|Có| J[Update]
    I --> K{Còn dòng?}
    J --> K
    E --> K
    K -->|Có| C
    K -->|Không| L([ImportResult])
```

---

## 6. Sơ đồ Trạng thái — State Machine Diagram

```mermaid
stateDiagram-v2
    [*] --> Draft: Create Status=1

    Draft --> Published: xuất bản (auto PublishedAt)
    Draft --> Archived: lưu trữ bản nháp
    Draft --> Deleted: hard delete

    Published --> Draft: thu hồi về nháp
    Published --> Archived: ngừng hiển thị
    Published --> Deleted: hard delete

    Archived --> Draft: khôi phục để sửa
    Archived --> Published: xuất bản lại
    Archived --> Deleted: hard delete

    Deleted --> [*]

    note right of Published
      Khi chuyển sang Published mà PublishedAt null
      → gán DateTime.UtcNow.
      Không áp đặt điều kiện nội dung khác.
    end note
```

`ArticleStatus` là trạng thái dữ liệu; mọi chuyển đổi 1↔2↔3 đều được phép qua Update. Chỉ có side-effect duy nhất: tự set `PublishedAt` khi publish.

---

## 7. Sơ đồ Triển khai — Deployment Diagram

```mermaid
flowchart TB
    subgraph Client["Client node"]
        FE[Web / SPA]
    end
    subgraph Edge["Edge node"]
        GW["Gateway YARP :5000<br/>/api/articles/**"]
    end
    subgraph Services["Application nodes"]
        AR["ArticlesService :5020"]
        US["UsersService :5005"]
        Auth["Auth"]
    end
    subgraph Data["Data nodes"]
        ADB[("ArticlesDb<br/>SQL Server")]
        UDB[("UsersDb")]
    end

    FE -->|JWT| GW --> AR
    AR -->|"HTTP + X-Internal-Service-Key"| US
    AR -->|EF Core| ADB
    US --> UDB
    GW -.-> Auth
```

| Node | Trách nhiệm |
|------|-------------|
| Gateway | Route và edge authentication |
| ArticlesService `:5020` | Article API/business |
| UsersService `:5005` | Author existence / enrichment |
| ArticlesDb | Article data |

Không Redis, RabbitMQ hoặc background worker.

---

## 8. Sơ đồ Thành phần — Component Diagram

```mermaid
flowchart TB
    subgraph ArticlesService["«component» ArticlesService"]
        API["API<br/>ArticlesController"]
        APP["Application<br/>ArticleAppService"]
        DAL["Persistence<br/>ArticleRepository"]
        EF["Data<br/>ArticlesDbContext"]
        INT["Integration<br/>UsersApiClient"]
        DOM["Domain<br/>Article + Category/Status"]
        DTO["Contracts<br/>ArticleDtos + Labels"]
    end

    Shared["Shared<br/>Auth / Pagination / Search / ImportExport"]
    Users[UsersService]
    DB[(ArticlesDb)]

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

    class user1 {
        <<object : ExternalUserDto>>
        Id = u1...
        Username = "vana"
        FullName = "Nguyễn Văn A"
    }

    class article1 {
        <<object : Article>>
        Id = a1...
        AuthorId = u1...
        Title = "Khai giảng khóa mới"
        Slug = "khai-giang-khoa-moi"
        Category = Announcement
        Status = Published
        IsFeatured = true
        PublishedAt = 2026-07-01
    }

    class dto1 {
        <<object : ArticleDto>>
        AuthorFullName = "Nguyễn Văn A"
        CategoryLabel = "Thông báo"
        StatusLabel = "Đã xuất bản"
    }

    user1 ..> article1 : AuthorId logic
    article1 --> dto1 : entity fields
    user1 --> dto1 : enrich AuthorFullName
```

---

## 10. Sơ đồ Use Case — Use Case Diagram

**Hệ thống:** ArticlesService (quản lý bài viết / tin tức)  
**Actors chính:** Tác giả / biên tập viên (User đã đăng nhập), Admin nội dung.  
**Actor phụ (supporting):** UsersService — validate/enrich `AuthorId`.

### 10.1 Sơ đồ tổng quan

```mermaid
flowchart TB
    subgraph Actors["Actors"]
        Author(["«actor»<br/>Tác giả / Biên tập"])
        Admin(["«actor»<br/>Admin"])
        Users(["«actor»<br/>UsersService"])
    end

    subgraph System["«system» ArticlesService"]
        UC01(["UC-01 Xem danh sách bài viết"])
        UC02(["UC-02 Xem danh sách phân trang / tìm kiếm"])
        UC03(["UC-03 Xem chi tiết theo Id"])
        UC04(["UC-04 Xem chi tiết theo Slug"])
        UC05(["UC-05 Tạo bài viết"])
        UC06(["UC-06 Cập nhật bài viết"])
        UC07(["UC-07 Xóa bài viết"])
        UC08(["UC-08 Xuất bản / chuyển trạng thái"])
        UC09(["UC-09 Đánh dấu nổi bật"])
        UC10(["UC-10 Export CSV/XLSX"])
        UC11(["UC-11 Tải template import"])
        UC12(["UC-12 Import upsert bài viết"])
        UC13(["UC-13 Kiểm tra sức khỏe dịch vụ"])
    end

    Author --> UC01
    Author --> UC02
    Author --> UC03
    Author --> UC04
    Author --> UC05
    Author --> UC06
    Author --> UC07
    Author --> UC08
    Author --> UC09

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
    Admin --> UC12

    UC05 -.->|«include» validate AuthorId| Users
    UC06 -.->|«include» validate AuthorId| Users
    UC01 -.->|«include» enrich AuthorFullName| Users
    UC02 -.->|«include» enrich AuthorFullName| Users
    UC03 -.->|«include» enrich AuthorFullName| Users
    UC04 -.->|«include» enrich AuthorFullName| Users
    UC12 -.->|«include» resolve AuthorUsername| Users

    UC05 -.->|«include»| UC08
    UC06 -.->|«extend» có thể| UC08
    UC06 -.->|«extend» có thể| UC09
    UC12 -.->|«include»| UC05
    UC12 -.->|«include»| UC06
```

> Mermaid không có kiểu `usecaseDiagram` chuẩn UML; sơ đồ trên dùng flowchart với stereotype «actor» / «system» / quan hệ `include` / `extend`.

### 10.2 Sơ đồ theo gói chức năng

```mermaid
flowchart LR
    Author(["Tác giả"])
    Admin(["Admin"])

    subgraph Browse["Gói: Tra cứu"]
        B1([Xem list / paged])
        B2([Xem theo Id])
        B3([Xem theo Slug])
        B4([Lọc category/status/featured])
        B5([Tìm kiếm q])
    end

    subgraph Authoring["Gói: Soạn thảo"]
        A1([Tạo bài])
        A2([Sửa bài])
        A3([Xóa bài])
        A4([Nháp / Xuất bản / Lưu trữ])
        A5([Slug tự sinh / unique])
    end

    subgraph AdminOps["Gói: Quản trị dữ liệu"]
        D1([Export])
        D2([Import template])
        D3([Import upsert])
        D4([Xem toàn bộ bài])
    end

    Author --> Browse
    Author --> Authoring
    Admin --> Browse
    Admin --> Authoring
    Admin --> AdminOps
```

### 10.3 Actors

| Actor | Loại | Mô tả |
|-------|------|--------|
| **Tác giả / Biên tập** | Primary | User đã JWT; quản lý bài theo `CanManageStaff(AuthorId)`; xem bài `Published` hoặc bài của mình |
| **Admin** | Primary | Role Admin; xem mọi bài; import/export |
| **UsersService** | Supporting | Xác thực `AuthorId` tồn tại; enrich `AuthorFullName`; resolve username khi import |
| **Gateway / Auth** *(ngầm)* | Supporting | JWT edge; không thuộc biên ArticlesService nhưng tiền điều kiện mọi UC (trừ health) |

### 10.4 Danh sách Use Case

| ID | Use Case | Actor chính | Include / Extend | API |
|----|----------|-------------|------------------|-----|
| UC-01 | Xem danh sách bài viết | Tác giả, Admin | include → enrich Users | `GET /api/articles` |
| UC-02 | Xem phân trang / tìm kiếm | Tác giả, Admin | include → enrich Users | `GET /api/articles/paged` |
| UC-03 | Xem chi tiết theo Id | Tác giả, Admin | include → enrich; visibility Published hoặc owner | `GET /api/articles/{id}` |
| UC-04 | Xem chi tiết theo Slug | Tác giả, Admin | include → enrich; cùng visibility | `GET /api/articles/slug/{slug}` |
| UC-05 | Tạo bài viết | Tác giả, Admin | include → validate Author; include → sinh/validate slug | `POST /api/articles` |
| UC-06 | Cập nhật bài viết | Tác giả, Admin | quyền Author cũ **và** mới; extend → đổi status/featured | `PUT /api/articles/{id}` |
| UC-07 | Xóa bài viết | Tác giả, Admin | ownership `CanManageStaff(AuthorId)` | `DELETE /api/articles/{id}` |
| UC-08 | Xuất bản / chuyển trạng thái | Tác giả, Admin | include trong Create/Update khi Status=1\|2\|3; Published → auto `PublishedAt` | qua Create/Update |
| UC-09 | Đánh dấu nổi bật | Tác giả, Admin | extend Update (`IsFeatured`) | qua Create/Update |
| UC-10 | Export CSV/XLSX | Admin | — | `GET /api/articles/export` |
| UC-11 | Tải template import | Admin | — | `GET /api/articles/import-template` |
| UC-12 | Import upsert | Admin | include Create hoặc Update theo Slug; include resolve username | `POST /api/articles/import` |
| UC-13 | Health check | Hệ thống / Ops | — | `GET /health` |

### 10.5 Quan hệ Include / Extend

| Quan hệ | Từ → Đến | Ý nghĩa |
|---------|----------|---------|
| «include» | UC-05, UC-06 → Validate Author (UsersService) | Không tạo/sửa nếu AuthorId không tồn tại |
| «include» | UC-01…UC-04 → Enrich AuthorFullName | DTO trả tên tác giả |
| «include» | UC-05 → Generate/Normalize Slug | Slug trống → sinh từ Title; kiểm unique |
| «include» | UC-12 → UC-05 hoặc UC-06 | Upsert theo slug đã normalize |
| «include» | UC-12 → Resolve AuthorUsername | Map username → Guid qua Users |
| «extend» | UC-08 ← UC-05/UC-06 | Chuyển Draft/Published/Archived khi ghi |
| «extend» | UC-09 ← UC-06 | Bật/tắt `IsFeatured` khi cập nhật |

### 10.6 Ràng buộc nghiệp vụ gắn Use Case

```text
«precondition» mọi UC CRUD/đọc (trừ health)
  └─ JWT hợp lệ (Authorize)

UC-05 Create
  ├─ CanManageStaff(dto.AuthorId)
  ├─ Title 1–250, Content 1–16000
  ├─ Category ∈ 1–5, Status ∈ 1–3
  └─ Slug unique (1–280, a-z0-9-)

UC-03 / UC-04 đọc non-Admin
  └─ Status == Published OR CanManageStaff(AuthorId)

UC-01 / UC-02 list non-Admin
  └─ lọc Status == Published OR AuthorId == me

UC-10 / UC-11 / UC-12
  └─ Role == Admin
```

---

## 11. User Story Mapping

**Persona:** Tác giả/biên tập viên, Admin nội dung, người dùng đã đăng nhập.

```text
EPIC: Quản lý bài viết / tin tức (ArticlesService)
│
├─ ACTIVITY: Soạn thảo nội dung
│   ├─ US-01  Tác giả tạo bài với tiêu đề, nội dung, loại.
│   ├─ US-02  Tự sinh slug từ tiêu đề nếu để trống.
│   ├─ US-03  Đảm bảo slug duy nhất để làm URL.
│   ├─ US-04  Gắn ảnh bìa, tóm tắt và tags.
│   └─ US-05  Đánh dấu bài nổi bật (IsFeatured).
│
├─ ACTIVITY: Quản lý vòng đời
│   ├─ US-06  Lưu bài ở Nháp.
│   ├─ US-07  Xuất bản (tự set PublishedAt).
│   ├─ US-08  Lưu trữ/khôi phục bài.
│   └─ US-09  Xóa bài.
│
├─ ACTIVITY: Tra cứu
│   ├─ US-10  Xem theo tác giả/loại/trạng thái/nổi bật.
│   ├─ US-11  Tìm kiếm title/slug/summary/tags.
│   ├─ US-12  Xem theo slug (URL thân thiện).
│   ├─ US-13  Xem tên tác giả được enrich.
│   └─ US-14  Non-Admin xem bài Published hoặc bài của mình.
│
└─ ACTIVITY: Quản trị dữ liệu
    ├─ US-15  Admin xem toàn bộ.
    ├─ US-16  Admin import upsert theo AuthorUsername + Slug.
    └─ US-17  Admin export/template CSV/XLSX.
```

### MoSCoW

| ID | Story | Priority | Cơ chế |
|----|-------|----------|--------|
| US-01 | Create article | Must | POST |
| US-02 | Auto slug | Should | GenerateSlug |
| US-03 | Unique slug | Must | validation + unique index |
| US-04 | Ảnh/tóm tắt/tags | Should | CoverImageUrl/Summary/Tags |
| US-05 | Featured | Could | IsFeatured |
| US-06 | Draft | Must | Status=1 |
| US-07 | Publish | Must | Status=2 + PublishedAt |
| US-08 | Archive | Should | Status=3 |
| US-09 | Delete | Must | hard delete |
| US-10 | Filter | Must | authorId/category/status/isFeatured |
| US-11 | Search | Should | Approximate |
| US-12 | By slug | Must | GetBySlug |
| US-13 | Enrich author | Must | UsersApiClient |
| US-14 | Ownership/visibility | Must | CanManageStaff + Published |
| US-15 | Admin view | Must | role bypass |
| US-16 | Import | Should | upsert key slug |
| US-17 | Export/template | Should | TabularIO |

---

## 12. Đánh giá thuộc tính chất lượng

| Thuộc tính | Hiện trạng | Đánh giá |
|------------|------------|----------|
| Modularity | Controller/App/Repo/Data/Integration tách rõ | Tốt |
| Data integrity | Unique slug index + app validation | Tốt trong service |
| Cross-service consistency | HTTP sync, không cascade/event | Trung bình |
| Availability | Đọc không phụ thuộc Users (chỉ enrich); ghi phụ thuộc Users | Khá |
| Performance | List enrich bằng một GetAll users; detail GetById | Chấp nhận được quy mô nhỏ |
| Pagination ownership | Lọc sau phân trang | Không chính xác |
| Security | Ownership dựa AuthorId lưu tại chỗ | Tốt (không fail-open) |
| Auditability | Có CreatedAt + UpdatedAt, thiếu actor | Trung bình |
| Scalability | Stateless app + SQL | Có thể scale ngang; Users calls tăng khi list |

### Khuyến nghị thiết kế

1. Lọc `authorId`/`status` xuống repository trước phân trang cho non-Admin để `TotalCount` đúng.
2. Cache name-map users (short TTL) để giảm `GetAll` mỗi lần list/export.
3. Thêm `CreatedBy`, `UpdatedBy` để audit đầy đủ.
4. Thêm event `UserDeleted` để xử lý bài mồ côi hoặc reassign tác giả.
5. Dùng typed `HttpClient` resilience: timeout, retry jitter, circuit breaker.
6. Cân nhắc invariant khi publish (ví dụ Summary/CoverImage bắt buộc) nếu nghiệp vụ yêu cầu.
7. Import nên resolve toàn bộ AuthorUsername một lần thành map thay vì `GetAll` cho từng row.
8. Thêm integration test cho slug trùng đồng thời, Users down khi create, pagination non-Admin.

---

## 13. Dữ liệu

| Trường | Mô tả |
|--------|--------|
| `AuthorId` | Tác giả (Users) |
| `Title` / `Slug` | Tiêu đề + slug duy nhất |
| `Summary` / `Content` | Tóm tắt + nội dung |
| `Category` | 1 Tin tức · 2 Thông báo · 3 Hướng dẫn · 4 Blog · 5 Khác |
| `Status` | 1 Nháp · 2 Đã xuất bản · 3 Lưu trữ |
| `CoverImageUrl` / `Tags` | Ảnh bìa · tags |
| `IsFeatured` / `PublishedAt` | Nổi bật · ngày xuất bản |

## 14. API

| Method | Path | Role |
|--------|------|------|
| GET | `/api/articles` | All |
| GET | `/api/articles/paged` | All |
| GET | `/api/articles/{id}` | All |
| GET | `/api/articles/slug/{slug}` | All |
| POST | `/api/articles` | All (CanManageStaff) |
| PUT/DELETE | `/api/articles/{id}` | All (CanManageStaff) |
| GET | `/api/articles/export` | Admin |
| GET/POST | import-template / import | Admin |
| GET | `/health` | — |

## 15. Enum

**`ArticleCategory`**

| Giá trị | Nhãn |
|---------|------|
| 1 | Tin tức |
| 2 | Thông báo |
| 3 | Hướng dẫn |
| 4 | Blog |
| 5 | Khác |

**`ArticleStatus`**

| Giá trị | Nhãn |
|---------|------|
| 1 | Nháp |
| 2 | Đã xuất bản |
| 3 | Lưu trữ |

## 16. Chạy riêng

```bash
dotnet run --project backend/ArticlesService
```
