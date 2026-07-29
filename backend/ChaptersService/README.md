# ChaptersService

Quản lý **chương học** thuộc khoá học. Port **5018** → **ChaptersDb**. Gateway: `/api/chapters`.

Phụ thuộc: `CoursesService` (`:5017`) — validate / enrich `CourseId`.

## 1. Tổng quan phân tích thiết kế hệ thống

### 1.1 Mục tiêu

`ChaptersService` quản lý vòng đời chương học thuộc một khóa học:

- Tạo, sửa, xóa và tra cứu chương.
- Đảm bảo `ChapterNumber` duy nhất trong từng khóa học.
- Sắp xếp chương bằng `SortOrder`, độc lập với số chương.
- Quản lý trạng thái Nháp / Đã xuất bản / Lưu trữ.
- Enrich tên khóa học và chủ sở hữu từ `CoursesService`.
- Phân quyền theo chủ khóa học (`StaffId`) hoặc Admin.
- Import/export CSV/XLSX cho quản trị viên.

### 1.2 Phạm vi và ranh giới service

```text
ChaptersService sở hữu
├── Chapter
├── ChapterStatus
├── quy tắc ChapterNumber unique theo CourseId
├── nội dung/tóm tắt/thời lượng/thứ tự chương
└── ChaptersDb

ChaptersService không sở hữu
├── Course / StaffId / CourseName       → CoursesService
├── User / JWT identity                 → Auth + Users
├── bài học chi tiết / tài nguyên học   → ngoài phạm vi hiện tại
└── tiến độ học viên                    → ngoài phạm vi hiện tại
```

`CourseId` là khóa ngoại **logic**, không có foreign key SQL giữa `ChaptersDb` và `CoursesDb`.

### 1.3 Kiến trúc phân lớp

```text
HTTP Request
    │
    ▼
ChaptersController
    ├── xác thực / phân quyền ownership
    └── ánh xạ HTTP status
    │
    ▼
IChapterAppService / ChapterAppService
    ├── validate nghiệp vụ
    ├── import/export
    ├── map DTO + enrich Course
    └── điều phối repository/client
    │
    ├──────────────► ICoursesApiClient ──HTTP/Internal Key──► CoursesService
    │
    ▼
IChapterRepository / ChapterRepository
    │
    ▼
ChaptersDbContext ──EF Core──► ChaptersDb
```

Kiểu kiến trúc: **Layered Architecture** trong một microservice, kết hợp **Database per Service** và synchronous service-to-service HTTP.

---

## 2. Phân tích Class Diagram

Ký hiệu visibility: `+` public · `-` private · `#` protected · `~` internal · «interface» / «record» / «enumeration» / «static».  
`$` = static · `*` = extension method.

### 2.0 Cấu trúc thư mục ↔ lớp

```text
ChaptersService/
├── Program.cs                         ← Composition root (DI + middleware + /health)
├── ChaptersService.csproj             ← net10.0, EF SQL Server, Shared
├── appsettings.json                   ← Logging / AllowedHosts
├── Controllers/
│   └── ChaptersController.cs          ← ChaptersController
├── Data/
│   ├── ChaptersDbContext.cs           ← ChaptersDbContext
│   └── DatabaseBootstrap.cs           ← DatabaseBootstrap «static»
├── Dto/
│   └── ChapterDtos.cs                 ← ChapterDto, CreateChapterDto, UpdateChapterDto, ChapterLabels
├── Entities/
│   └── Chapter.cs                     ← ChapterStatus «enum», Chapter
├── Messaging/
│   └── CoursesApiClient.cs            ← ExternalCourseDto, ICoursesApiClient, CoursesApiClient
├── Properties/
│   └── launchSettings.json            ← profile http :5018 (không phải class C#)
├── Repositories/
│   ├── IChapterRepository.cs          ← IChapterRepository «interface»
│   └── ChapterRepository.cs           ← ChapterRepository
└── Services/
    └── ChapterAppService.cs           ← IChapterAppService, ChapterAppService, ChapterFields
```

| Thư mục / File | Stereotype UML | Vai trò trong Class Diagram |
|----------------|----------------|-----------------------------|
| `Program.cs` | «composition root» | Không phải class domain; wiring DI, pipeline, health |
| `Controllers/` | Presentation | HTTP + authz + map status |
| `Services/` | Application | Nghiệp vụ, validate, import/export, map DTO |
| `Repositories/` | Persistence port/adapter | Truy vấn / ghi `Chapter` |
| `Data/` | Infrastructure EF | DbContext + bootstrap DB |
| `Entities/` | Domain model | Aggregate `Chapter` + enum status |
| `Dto/` | Data Transfer | Request/response + label helper |
| `Messaging/` | Anti-corruption / HTTP client | Sync sang CoursesService |
| `Properties/` | Runtime config | Port/profile launch |

### 2.1 Sơ đồ lớp tổng quan

```mermaid
classDiagram
    direction TB

    class Program {
        <<composition root>>
        +DI wiring
        +Middleware pipeline
        +/health endpoint
    }

    class ChaptersController {
        -IChapterAppService _chapters
        -ICoursesApiClient _courses
        +GetAll(Guid?, byte?) IActionResult
        +GetPaged(int, int, string?, Guid?, byte?) ActionResult
        +Export(string, string?, Guid?, byte?) IActionResult
        +ImportTemplate(string) IActionResult
        +Import(IFormFile, string?) ActionResult
        +GetById(Guid) IActionResult
        +Create(CreateChapterDto) IActionResult
        +Update(Guid, UpdateChapterDto) IActionResult
        +Delete(Guid) IActionResult
        -ResolveFormat(string, string?) TabularFormat$
    }

    class IChapterAppService {
        <<interface>>
        +GetAllAsync(Guid?, byte?)
        +GetPagedAsync(PagedQuery, Guid?, byte?)
        +ExportAsync(string?, TabularFormat, Guid?, byte?)
        +GetImportTemplateAsync(TabularFormat)
        +ImportAsync(Stream, TabularFormat)
        +GetByIdAsync(Guid)
        +CreateAsync(CreateChapterDto)
        +UpdateAsync(Guid, UpdateChapterDto)
        +DeleteAsync(Guid)
    }

    class ChapterAppService {
        +ImportHeaders string[]$
        -IChapterRepository _chapters
        -ICoursesApiClient _courses
        -ValidateAsync(...) ChapterFields
        -MapListAsync(List~Chapter~)
        -MapOneAsync(Chapter)
        -Trim(string?, int, bool) string?$
        -ToDto(Chapter, ExternalCourseDto?) ChapterDto$
        -ParseByte(string?, byte) byte$
        -ParseNullableInt(string?) int?$
        -ParseBool(string?, bool) bool$
    }

    class ChapterFields {
        <<record struct>>
        -int ChapterNumber
        -string Title
        -string? Summary
        -string? Content
        -int SortOrder
        -ChapterStatus Status
        -string? Note
    }

    class IChapterRepository {
        <<interface>>
        +GetPagedAsync(...)
        +SearchAllAsync(...)
        +GetAllAsync(Guid?, byte?)
        +GetByIdAsync(Guid)
        +GetByCourseAndNumberAsync(Guid, int)
        +NumberExistsAsync(Guid, int, Guid?)
        +AddAsync(Chapter)
        +UpdateAsync(Chapter)
        +DeleteAsync(Guid)
    }

    class ChapterRepository {
        -ChaptersDbContext _db
        -ApplyFilters(IQueryable, Guid?, byte?)$
        -ApplySearch(IQueryable, string?)$
    }

    class Chapter {
        +Guid Id
        +Guid CourseId
        +int ChapterNumber
        +string Title
        +string? Summary
        +string? Content
        +int? DurationMinutes
        +int SortOrder
        +ChapterStatus Status
        +bool IsRequired
        +string? Note
        +DateTime CreatedAt
    }

    class ChapterStatus {
        <<enumeration>>
        Draft = 1
        Published = 2
        Archived = 3
    }

    class ChapterLabels {
        <<static>>
        +StatusOf(ChapterStatus) string$
        +IsValidStatus(byte) bool$
    }

    class ChaptersDbContext {
        +DbSet~Chapter~ Chapters
        #OnModelCreating(ModelBuilder)
    }

    class DatabaseBootstrap {
        <<static>>
        +ServiceDatabase Database$
        +string DatabaseName$
        +AddChaptersDatabase()*
        +InitializeChaptersDatabaseAsync()*
    }

    class ICoursesApiClient {
        <<interface>>
        +GetByIdAsync(Guid)
        +GetByNameAsync(string)
        +GetAllAsync()
        +GetMapAsync()
    }

    class CoursesApiClient {
        -HttpClient _http
    }

    class ExternalCourseDto {
        <<record>>
        +Guid Id
        +Guid StaffId
        +string? StaffFullName
        +string CourseName
    }

    class ChapterDto {
        <<record>>
        +Guid Id
        +Guid CourseId
        +string? CourseName
        +Guid? StaffId
        +string? StaffFullName
        +int ChapterNumber
        +string Title
        +byte Status
        +string StatusLabel
        +bool IsRequired
    }

    class CreateChapterDto {
        <<record>>
        +Guid CourseId
        +int ChapterNumber
        +string Title
        +int? SortOrder
        +byte Status
        +bool IsRequired
    }

    class UpdateChapterDto {
        <<record>>
        +Guid CourseId
        +int ChapterNumber
        +string Title
        +int? SortOrder
        +byte Status
        +bool IsRequired
    }

    Program ..> ChaptersController : maps
    Program ..> DatabaseBootstrap : registers / initializes
    Program ..> IChapterRepository : DI
    Program ..> IChapterAppService : DI
    Program ..> ICoursesApiClient : HttpClient DI
    ChaptersController --> IChapterAppService : dependency
    ChaptersController --> ICoursesApiClient : ownership pre-check
    IChapterAppService <|.. ChapterAppService : realization
    ChapterAppService --> IChapterRepository : persists
    ChapterAppService --> ICoursesApiClient : validates / enriches
    ChapterAppService ..> ChapterFields : validated values
    ChapterAppService ..> Chapter : creates / updates
    ChapterAppService ..> ChapterDto : maps
    ChapterAppService ..> ChapterLabels : status label
    IChapterRepository <|.. ChapterRepository : realization
    ChapterRepository --> ChaptersDbContext : uses
    ChaptersDbContext "1" --> "*" Chapter : manages
    Chapter --> ChapterStatus : status
    DatabaseBootstrap ..> ChaptersDbContext : configures
    ICoursesApiClient <|.. CoursesApiClient : realization
    CoursesApiClient ..> ExternalCourseDto : deserializes
    ChaptersController ..> CreateChapterDto : receives
    ChaptersController ..> UpdateChapterDto : receives
```

### 2.2 Quan hệ tổng hợp (UML)

| Quan hệ (UML) | Từ → Đến | Ý nghĩa trong ChaptersService |
|---------------|----------|-------------------------------|
| **Dependency** | `Program` → các service/repo/client | Composition root đăng ký DI Scoped / HttpClient |
| **Dependency** | `ChaptersController` → `IChapterAppService` | Ủy thác CRUD + import/export |
| **Dependency** | `ChaptersController` → `ICoursesApiClient` | Pre-check ownership khi Create/Update |
| **Realization** | `ChapterAppService` → `IChapterAppService` | Application layer |
| **Realization** | `ChapterRepository` → `IChapterRepository` | Persistence adapter |
| **Realization** | `CoursesApiClient` → `ICoursesApiClient` | HTTP sang CoursesService |
| **Association (EF)** | `ChaptersDbContext` → `Chapter` | 1 context quản lý N `Chapters` |
| **Dependency** | `Chapter` → `ChapterStatus` | Enum lưu TINYINT |
| **Dependency** | `ChapterAppService` → `ChapterFields` | Giá trị đã validate trước khi gán entity |
| **Dependency** | `ChapterAppService` / `ChapterLabels` | Label + kiểm tra status hợp lệ |
| **Mapping** | `Chapter` + `ExternalCourseDto` → `ChapterDto` | Enrich CourseName / StaffId / StaffFullName |
| **Dependency logic** | `Chapter.CourseId` → `Course.Id` | Cross-service, không FK SQL |
| **Generalization** | `ChaptersController` → `ControllerBase` | ASP.NET Core MVC |
| **Generalization** | `ChaptersDbContext` → `DbContext` | EF Core |
| **Uses (Shared)** | Controller/Service → `PagedQuery`, `TabularIO`, `AppRoles`, `CanManageStaff` | Pagination, import/export, auth helpers |

---

### 2.3 `Program.cs` — Composition root

| Mục | Nội dung |
|-----|----------|
| **Tên** | `Program` (top-level statements, không khai báo class tường minh) |
| **Stereotype** | «composition root» / «bootstrap» |
| **File** | `Program.cs` |

**Trách nhiệm (không có Attributes/Operations kiểu OOP cổ điển)**

| Nhóm | Thành phần đăng ký / cấu hình | Visibility hiệu dụng |
|------|-------------------------------|----------------------|
| Config | `EnvLoader.Load()`, `WebApplication.CreateBuilder` | entry-point |
| HTTP | `AddControllers` + camelCase JSON, `AddOpenApi` | public API surface |
| Auth/CORS | `AddSharedJwtAuthentication`, `AddFrontendCors` | Shared |
| Data | `AddChaptersDatabase` → `ChaptersDbContext` | extension `*` |
| Messaging | `AddHttpClient<ICoursesApiClient, CoursesApiClient>` + `InternalServiceKeyHandler` | Typed client |
| App DI | `AddScoped<IChapterRepository, ChapterRepository>` | Scoped |
| App DI | `AddScoped<IChapterAppService, ChapterAppService>` | Scoped |
| Startup | `InitializeChaptersDatabaseAsync()` | ensure DB |
| Pipeline | CORS → Authentication → Authorization → `MapControllers` | middleware |
| Health | `GET /health` kiểm `ChaptersDbContext.Database.CanConnectAsync` | anonymous |

**Mối quan hệ**

- **Creates / Wires**: toàn bộ đồ thị phụ thuộc của Class Diagram.
- **Depends on**: `DatabaseBootstrap`, Shared Auth/Config, typed HttpClient Courses.
- **Không** chứa logic nghiệp vụ Chapter.

**Cấu hình liên quan (không phải class)**

| File | Nội dung liên quan Class Diagram |
|------|----------------------------------|
| `appsettings.json` | Logging; connection string/JWT lấy từ env (Shared) |
| `Properties/launchSettings.json` | Profile `http` → `http://localhost:5018` |
| `ChaptersService.csproj` | `net10.0`, EF SQL Server, reference `Shared` |

---

### 2.4 `Controllers/` — Presentation

#### `ChaptersController`

| Mục | Nội dung |
|-----|----------|
| **Tên lớp (Class Name)** | `ChaptersController` |
| **Namespace** | `ChaptersService.Controllers` |
| **File** | `Controllers/ChaptersController.cs` |
| **Kế thừa** | `ControllerBase` |
| **Attributes** | `[ApiController]`, `[Route("api/chapters")]`, `[Authorize]` |

**Thuộc tính (Attributes)**

| Visibility | Tên | Kiểu | Ghi chú |
|------------|-----|------|---------|
| `-` private readonly | `_chapters` | `IChapterAppService` | Inject constructor |
| `-` private readonly | `_courses` | `ICoursesApiClient` | Pre-check Course/Staff khi Create/Update |

**Phương thức (Operations)**

| Visibility | Signature | Route / Quyền | Vai trò |
|------------|-----------|---------------|---------|
| `+` | `GetAll(Guid? courseId, byte? status)` | `GET /` · `AppRoles.All` | Admin: full list; non-Admin: filter `StaffId == me` |
| `+` | `GetPaged(int page, int pageSize, string? q, Guid? courseId, byte? status)` | `GET /paged` · All | Phân trang; non-Admin lọc ownership **sau** page (TotalCount local) |
| `+` | `Export(string format, string? q, Guid? courseId, byte? status)` | `GET /export` · Admin | CSV/XLSX |
| `+` | `ImportTemplate(string format)` | `GET /import-template` · Admin | File mẫu |
| `+` | `Import(IFormFile file, string? format)` | `POST /import` · Admin · ≤10MB | Upsert theo CourseName+ChapterNumber |
| `+` | `GetById(Guid id)` | `GET /{id}` · All | 404 / Forbid nếu không `CanManageStaff` |
| `+` | `Create(CreateChapterDto dto)` | `POST /` · All | Kiểm Course tồn tại + ownership rồi gọi service |
| `+` | `Update(Guid id, UpdateChapterDto dto)` | `PUT /{id}` · All | Kiểm quyền course cũ **và** course mới |
| `+` | `Delete(Guid id)` | `DELETE /{id}` · All | Ownership rồi hard delete |
| `-` static | `ResolveFormat(string fileName, string? format)` | — | Query `format` hoặc đuôi `.csv`/`.xlsx` |

**Mối quan hệ**

- **Dependency** → `IChapterAppService` (Scoped DI).
- **Dependency** → `ICoursesApiClient` (chỉ Create/Update pre-check; Get/Delete dựa StaffId đã enrich).
- **Dependency** → DTO: `ChapterDto`, `CreateChapterDto`, `UpdateChapterDto`.
- **Uses (Shared)** → `AppRoles`, `User.GetUserId()`, `User.CanManageStaff()`, `PagedQuery`/`PagedResultDto`, `TabularFormatParser`, `TabularFileResult`.
- **Không** gọi `IChapterRepository` / `ChaptersDbContext` trực tiếp.

---

### 2.5 `Services/` — Application layer

#### `IChapterAppService` / `ChapterAppService`

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `IChapterAppService` «interface», `ChapterAppService` class |
| **Namespace** | `ChaptersService.Services` |
| **File** | `Services/ChapterAppService.cs` |

**Thuộc tính `ChapterAppService`**

| Visibility | Tên | Kiểu | Ghi chú |
|------------|-----|------|---------|
| `+` static readonly | `ImportHeaders` | `string[]` | 10 cột: CourseName … Note |
| `-` private readonly | `_chapters` | `IChapterRepository` | Persist |
| `-` private readonly | `_courses` | `ICoursesApiClient` | Validate/enrich Course |

**Phương thức public (`IChapterAppService` / impl)**

| Visibility | Signature | Kết quả |
|------------|-----------|---------|
| `+` | `GetAllAsync(Guid? courseId, byte? status)` | `List<ChapterDto>` đã enrich |
| `+` | `GetPagedAsync(PagedQuery, Guid?, byte?)` | `PagedResultDto<ChapterDto>` |
| `+` | `ExportAsync(string? q, TabularFormat, Guid?, byte?)` | `byte[]` tabular |
| `+` | `GetImportTemplateAsync(TabularFormat)` | `byte[]` template |
| `+` | `ImportAsync(Stream, TabularFormat)` | `ImportResult` (created/updated/skipped/errors) |
| `+` | `GetByIdAsync(Guid)` | `(ChapterDto?, string? Error)` |
| `+` | `CreateAsync(CreateChapterDto)` | `(ChapterDto?, string?)` |
| `+` | `UpdateAsync(Guid, UpdateChapterDto)` | `(ChapterDto?, string?)` |
| `+` | `DeleteAsync(Guid)` | `(bool Success, string? Error)` |

**Phương thức private**

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `-` | `ValidateAsync(... , Guid? excludeId)` | Invariant nghiệp vụ + trả `ChapterFields` + `ExternalCourseDto?` |
| `-` | `MapListAsync(List<Chapter>)` | `GetMapAsync` rồi `ToDto` từng phần tử |
| `-` | `MapOneAsync(Chapter)` | `GetByIdAsync` Course rồi `ToDto` |
| `-` static | `Trim(string?, int, out bool)` | Chuẩn hóa độ dài field text |
| `-` static | `ToDto(Chapter, ExternalCourseDto?)` | Map + `ChapterLabels.StatusOf` |
| `-` static | `ParseByte` / `ParseNullableInt` / `ParseBool` | Parse cột import |

**Nested type**

| Mục | Nội dung |
|-----|----------|
| **Tên** | `ChapterFields` «record struct» private |
| **Visibility** | `-` (nested trong `ChapterAppService`) |
| **Fields** | `ChapterNumber`, `Title`, `Summary`, `Content`, `SortOrder`, `Status`, `Note` |
| **Vai trò** | Value object tạm sau validate, trước khi gán `Chapter` |

**Quy tắc `ValidateAsync` (invariants)**

| Rule | Điều kiện |
|------|-----------|
| CourseId | ≠ `Guid.Empty` và tồn tại qua Courses API |
| ChapterNumber | `[1, 9999]` và unique theo CourseId (`NumberExistsAsync`) |
| Title | trim, dài `1–200` |
| Status | `ChapterLabels.IsValidStatus` → `1–3` |
| DurationMinutes | nếu có: `[0, 100000]` |
| SortOrder | mặc định = ChapterNumber; `[0, 999999]` |
| Summary / Content / Note | max `500` / `4000` / `500` |

**Mối quan hệ**

- **Realization**: `ChapterAppService` implements `IChapterAppService`.
- **Uses**: `IChapterRepository`, `ICoursesApiClient`.
- **Creates / Updates**: `Chapter`.
- **Maps to**: `ChapterDto`; **Uses**: `CreateChapterDto`, `UpdateChapterDto`, `ChapterLabels`, `ExternalCourseDto`.
- **Uses (Shared)**: `TabularIO`, `ImportResult`, `PagedQuery` / `PagedResultDto`.
- **Được dùng bởi**: `ChaptersController`.

---

### 2.6 `Repositories/` — Persistence

#### `IChapterRepository`

| Mục | Nội dung |
|-----|----------|
| **Tên** | `IChapterRepository` «interface» |
| **Namespace** | `ChaptersService.Repositories` |
| **File** | `Repositories/IChapterRepository.cs` |

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `+` | `GetPagedAsync(page, pageSize, q, courseId?, status?)` | Page + TotalCount |
| `+` | `SearchAllAsync(q, courseId?, status?)` | Toàn bộ khớp filter (export) |
| `+` | `GetAllAsync(courseId?, status?)` | List không search text |
| `+` | `GetByIdAsync(Guid)` | `Chapter?` (tracked khi cần update) |
| `+` | `GetByCourseAndNumberAsync(Guid, int)` | Khóa natural cho import upsert |
| `+` | `NumberExistsAsync(Guid, int, Guid? excludeId)` | Guard unique |
| `+` | `AddAsync(Chapter)` | Insert + SaveChanges |
| `+` | `UpdateAsync(Chapter)` | Update + SaveChanges |
| `+` | `DeleteAsync(Guid)` | Hard delete; `false` nếu không thấy |

#### `ChapterRepository`

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `ChapterRepository` |
| **Namespace** | `ChaptersService.Repositories` |
| **File** | `Repositories/ChapterRepository.cs` |
| **Implements** | `IChapterRepository` |

**Thuộc tính**

| Visibility | Tên | Kiểu |
|------------|-----|------|
| `-` private readonly | `_db` | `ChaptersDbContext` |

**Phương thức private**

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `-` static | `ApplyFilters(IQueryable<Chapter>, Guid?, byte?)` | Filter CourseId / Status |
| `-` static | `ApplySearch(IQueryable<Chapter>, string? q)` | `WhereApproximate` trên Title, Summary, Note |

**Thiết kế truy vấn**

| Hành vi | Chi tiết |
|---------|----------|
| Sort mặc định | `CourseId` → `SortOrder` → `ChapterNumber` |
| List/page/search | `AsNoTracking()` |
| GetById / GetByCourseAndNumber | tracking (phục vụ Update) |
| Delete | `FindAsync` → `Remove` → SaveChanges |

**Mối quan hệ**

- **Realization** → `IChapterRepository`.
- **Dependency** → `ChaptersDbContext`.
- **Uses (Shared)** → `WhereApproximate` (`Shared.Search`).
- **Được dùng bởi**: `ChapterAppService`.

---

### 2.7 `Data/` — EF Core infrastructure

#### `ChaptersDbContext`

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `ChaptersDbContext` |
| **Namespace** | `ChaptersService.Data` |
| **File** | `Data/ChaptersDbContext.cs` |
| **Kế thừa** | `DbContext` |

**Thuộc tính**

| Visibility | Tên | Kiểu |
|------------|-----|------|
| `+` | `Chapters` | `DbSet<Chapter>` |

**Phương thức**

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `+` ctor | `ChaptersDbContext(DbContextOptions<ChaptersDbContext>)` | DI options |
| `#` | `OnModelCreating(ModelBuilder)` | Table/index/maxlength/conversion |

**Mapping trong `OnModelCreating`**

| Cấu hình | Giá trị |
|----------|---------|
| Table | `Chapters` |
| PK | `Id` |
| Indexes | `CourseId`; `Status`; unique `(CourseId, ChapterNumber)`; `(CourseId, SortOrder)` |
| MaxLength | Title 200, Summary 500, Content 4000, Note 500 |
| Conversion | `Status` → `byte` |
| Column type | `CreatedAt` → `datetime2(7)` |

**Mối quan hệ**

- **Association** `1` → `*` `Chapter`.
- **Được dùng bởi**: `ChapterRepository`, endpoint `/health` trong `Program`.

#### `DatabaseBootstrap`

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `DatabaseBootstrap` «static» |
| **Namespace** | `ChaptersService.Data` |
| **File** | `Data/DatabaseBootstrap.cs` |

| Visibility | Thành viên | Kiểu / Signature | Vai trò |
|------------|------------|------------------|---------|
| `+` static | `Database` | `ServiceDatabase` | `ServiceDatabase.Chapters` |
| `+` static | `DatabaseName` | `string` | Default DB name |
| `+` static `*` | `AddChaptersDatabase(IServiceCollection, IConfiguration)` | extension | Đăng ký EF |
| `+` static `*` | `InitializeChaptersDatabaseAsync(IHost)` | extension | Ensure/create DB lúc startup |

**Mối quan hệ**

- **Dependency** → `ChaptersDbContext`, Shared `AddServiceDatabase` / `InitializeServiceDatabaseAsync`.
- **Được gọi bởi**: `Program.cs`.

---

### 2.8 `Entities/` — Domain model

#### `ChapterStatus` «enumeration»

| Mục | Nội dung |
|-----|----------|
| **Tên** | `ChapterStatus` : `byte` |
| **File** | `Entities/Chapter.cs` |

| Literal | Value | Ý nghĩa |
|---------|-------|---------|
| `Draft` | 1 | Nháp |
| `Published` | 2 | Đã xuất bản |
| `Archived` | 3 | Lưu trữ |

#### `Chapter`

| Mục | Nội dung |
|-----|----------|
| **Tên lớp (Class Name)** | `Chapter` |
| **Namespace** | `ChaptersService.Entities` |
| **File** | `Entities/Chapter.cs` |
| **Stereotype** | Entity / Aggregate root (trong biên giới Chapters) |

**Thuộc tính (Attributes)**

| Visibility | Tên | Kiểu | Ràng buộc / ghi chú |
|------------|-----|------|---------------------|
| `+` | `Id` | `Guid` | PK |
| `+` | `CourseId` | `Guid` | FK logic → CoursesService |
| `+` | `ChapterNumber` | `int` | Unique theo CourseId |
| `+` | `Title` | `string` | Required, ≤ 200 |
| `+` | `Summary` | `string?` | ≤ 500 |
| `+` | `Content` | `string?` | ≤ 4000 |
| `+` | `DurationMinutes` | `int?` | Ước tính phút |
| `+` | `SortOrder` | `int` | Thứ tự hiển thị (khác ChapterNumber được) |
| `+` | `Status` | `ChapterStatus` | Default `Draft` |
| `+` | `IsRequired` | `bool` | Default `true` |
| `+` | `Note` | `string?` | ≤ 500 |
| `+` | `CreatedAt` | `DateTime` | UTC; **không** có `UpdatedAt` |

**Phương thức**: không (anemic entity; hành vi nằm ở AppService).

**Mối quan hệ**

- **Dependency** → `ChapterStatus`.
- **Managed by** → `ChaptersDbContext`.
- **Không** có navigation property tới Course (ownership lấy từ API).

---

### 2.9 `Dto/` — Data Transfer Objects

File: `Dto/ChapterDtos.cs` · Namespace: `ChaptersService.Dto`

#### `ChapterDto` «record»

| Visibility | Thuộc tính | Kiểu | Nguồn |
|------------|------------|------|-------|
| `+` | `Id`, `CourseId`, `ChapterNumber`, `Title`, … | từ `Chapter` | persist |
| `+` | `CourseName`, `StaffId`, `StaffFullName` | `string?` / `Guid?` | enrich từ `ExternalCourseDto` |
| `+` | `Status` | `byte` | cast enum |
| `+` | `StatusLabel` | `string` | `ChapterLabels.StatusOf` |
| `+` | `IsRequired`, `Note`, `CreatedAt`, `DurationMinutes`, `SortOrder`, `Summary`, `Content` | — | entity |

#### `CreateChapterDto` / `UpdateChapterDto` «record»

| Visibility | Thuộc tính chung | Ghi chú |
|------------|------------------|---------|
| `+` | `CourseId`, `ChapterNumber`, `Title` | bắt buộc nghiệp vụ |
| `+` | `Summary`, `Content`, `DurationMinutes`, `Note` | optional |
| `+` | `SortOrder` | `int?` — null → dùng ChapterNumber |
| `+` | `Status` | `byte` |
| `+` | `IsRequired` | `bool` |

Hai record cùng shape; tách Create/Update để rõ semantics API.

#### `ChapterLabels` «static»

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `+` static | `StatusOf(ChapterStatus)` | `"Nháp"` / `"Đã xuất bản"` / `"Lưu trữ"` |
| `+` static | `IsValidStatus(byte)` | `Enum.IsDefined(typeof(ChapterStatus), value)` |

**Mối quan hệ DTO**

- Controller **nhận** Create/Update; **trả** ChapterDto.
- AppService **map** Entity (+ ExternalCourse) → ChapterDto.
- `ChapterLabels` **dùng bởi** AppService khi validate/map.

---

### 2.10 `Messaging/` — HTTP client tới CoursesService

File: `Messaging/CoursesApiClient.cs` · Namespace: `ChaptersService.Messaging`

#### `ExternalCourseDto` «record»

| Visibility | Tên | Kiểu | Vai trò |
|------------|-----|------|---------|
| `+` | `Id` | `Guid` | Courses.Id |
| `+` | `StaffId` | `Guid` | Chủ khóa học → ownership Chapter |
| `+` | `StaffFullName` | `string?` | Hiển thị |
| `+` | `CourseName` | `string` | Enrich + import theo tên |

#### `ICoursesApiClient` «interface»

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `+` | `GetByIdAsync(Guid)` | Validate CourseId / enrich 1 bản ghi |
| `+` | `GetByNameAsync(string)` | Import theo `CourseName` (case-insensitive) |
| `+` | `GetAllAsync()` | List courses |
| `+` | `GetMapAsync()` | `Dictionary<Guid, ExternalCourseDto>` cho map hàng loạt |

#### `CoursesApiClient`

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `CoursesApiClient` |
| **Implements** | `ICoursesApiClient` |

**Thuộc tính**

| Visibility | Tên | Kiểu |
|------------|-----|------|
| `-` private readonly | `_http` | `HttpClient` |

**Phương thức**

| Visibility | Signature | Hành vi lỗi |
|------------|-----------|-------------|
| `+` | `GetByIdAsync` | `GET api/courses/{id}` — catch → `null` |
| `+` | `GetByNameAsync` | `GetAll` rồi FirstOrDefault theo tên |
| `+` | `GetAllAsync` | `GET api/courses` — catch → `[]` |
| `+` | `GetMapAsync` | `ToDictionary(c => c.Id)` |

**Mối quan hệ**

- **Realization** → `ICoursesApiClient`.
- **Deserializes** → `ExternalCourseDto`.
- **Được inject** vào `ChaptersController` + `ChapterAppService`.
- **HTTP base**: `COURSES_SERVICE_URL` / `CoursesService:BaseUrl` / default `http://localhost:5017/`.
- **Auth nội bộ**: `InternalServiceKeyHandler` (Shared) gắn trong `Program`.

> Lưu ý thiết kế: fail-soft (`null`/`[]`) có thể làm `StaffId` null trên DTO → GetById/Delete có nguy cơ **fail-open** nếu enrich Course thất bại (xem mục rủi ro).

---

### 2.11 `Properties/` — Launch profile (không phải class)

| Mục | Nội dung |
|-----|----------|
| **File** | `Properties/launchSettings.json` |
| **Stereotype** | «configuration» |
| **Profile** | `http` |
| **applicationUrl** | `http://localhost:5018` |
| **ASPNETCORE_ENVIRONMENT** | `Development` |

Không xuất hiện trên Class Diagram C#; quyết định **deployment address** khi `dotnet run`.

---

### 2.12 Ma trận lớp × thư mục (tóm tắt nhanh)

| Class / Type | Thư mục | Visibility chính | Quan hệ then chốt |
|--------------|---------|------------------|-------------------|
| `Program` | root | entry | wires tất cả |
| `ChaptersController` | Controllers | `+` actions, `-` fields | → AppService, CoursesClient |
| `IChapterAppService` / `ChapterAppService` | Services | `+` API, `-` helpers | → Repository, CoursesClient |
| `ChapterFields` | Services (nested) | `-` | value sau validate |
| `IChapterRepository` / `ChapterRepository` | Repositories | `+` CRUD | → DbContext |
| `ChaptersDbContext` | Data | `+` DbSet, `#` OnModelCreating | → Chapter |
| `DatabaseBootstrap` | Data | `+` static `*` | → DbContext |
| `Chapter` / `ChapterStatus` | Entities | `+` props / literals | domain |
| `ChapterDto` / Create / Update / `ChapterLabels` | Dto | `+` | boundary API |
| `ExternalCourseDto` / `ICoursesApiClient` / `CoursesApiClient` | Messaging | `+` / `-` HttpClient | ACL Courses |
| `launchSettings.json` | Properties | n/a | port 5018 |

---

## 3. Phân tích thiết kế dữ liệu

### 3.1 Lược đồ quan hệ

```mermaid
erDiagram
    CHAPTERS {
        uniqueidentifier Id PK
        uniqueidentifier CourseId
        int ChapterNumber
        nvarchar_200 Title
        nvarchar_500 Summary
        nvarchar_4000 Content
        int DurationMinutes
        int SortOrder
        tinyint Status
        bit IsRequired
        nvarchar_500 Note
        datetime2 CreatedAt
    }

    COURSES_LOGICAL {
        uniqueidentifier Id PK
        uniqueidentifier StaffId
        string CourseName
    }

    COURSES_LOGICAL ||--o{ CHAPTERS : "CourseId logic"
```

### 3.2 Index

| Index | Mục đích |
|-------|----------|
| `CourseId` | List chương theo khóa |
| `Status` | Lọc trạng thái |
| Unique `(CourseId, ChapterNumber)` | Invariant số chương |
| `(CourseId, SortOrder)` | Tối ưu thứ tự hiển thị |

### 3.3 Nhất quán cross-service

- Xóa Course không tự cascade Chapters vì không có FK/message consumer.
- Đổi tên/chủ Course được phản ánh khi đọc vì DTO enrich thời gian thực.
- CoursesService tạm lỗi làm validation/enrichment thất bại.
- Chapter vẫn tồn tại nếu Course đã bị xóa, trở thành bản ghi mồ côi logic.

Khuyến nghị: CoursesService phát `CourseDeletedEvent`; ChaptersService consume để archive/xóa chương hoặc dùng workflow kiểm tra tham chiếu trước xóa Course.

---

## 4. Phân tích bảo mật và phân quyền

### 4.1 Ma trận quyền

| Hành động | Admin | Chủ khóa học | User khác |
|-----------|-------|--------------|-----------|
| List/paged | Tất cả | Chương của khóa mình | Không nên thấy |
| Detail | Có | Có | Không |
| Create | Có | Có | Không |
| Update | Có | Course cũ và mới đều thuộc mình | Không |
| Delete | Có | Có | Không |
| Import/export | Có | Không | Không |

### 4.2 Cách xác định ownership

`Chapter` không lưu `StaffId`. Quyền được suy ra:

```text
Chapter.CourseId
      │
      ▼
CoursesService.GetById
      │
      ▼
ExternalCourseDto.StaffId
      │
      ▼
User.CanManageStaff(StaffId)
```

### 4.3 Rủi ro hiện tại

1. **Fail-open ở detail/delete khi enrich thất bại**  
   `GetById` trả DTO có `StaffId = null` nếu CoursesService lỗi. Controller chỉ kiểm quyền khi `StaffId is Guid`, nên request có thể vượt ownership check. `Delete` có cùng mẫu.

2. **Phân trang non-Admin không chính xác**  
   Service phân trang toàn bộ dữ liệu trước, Controller mới lọc StaffId trên page hiện tại rồi đặt `TotalCount = filtered.Count`. User có thể nhận page rỗng dù còn chương của mình ở page khác.

3. **Double call CoursesService khi create/update**  
   Controller kiểm Course, sau đó AppService `ValidateAsync` gọi lại. Tăng latency và có khoảng thời gian TOCTOU.

4. **Fail-closed không nhất quán**  
   Create/update fail khi Course không lấy được; detail/delete có thể fail-open.

Khuyến nghị ưu tiên:

- Bắt buộc `StaffId` có giá trị; nếu không enrich được Course thì trả `503`/`424`, không bỏ qua check.
- Truyền `staffId` xuống repository/query hoặc lọc theo danh sách CourseId sở hữu **trước** phân trang.
- Gom ownership + validation vào application service/policy duy nhất.
- Thêm timeout, retry có giới hạn và circuit breaker cho Courses HTTP.

---

## 5. Các sơ đồ Trình tự — Sequence Diagram

### 5.1 Tạo chương

```mermaid
sequenceDiagram
    autonumber
    actor Staff as Giảng viên / Admin
    participant GW as Gateway
    participant C as ChaptersController
    participant S as ChapterAppService
    participant CA as CoursesApiClient
    participant CS as CoursesService
    participant R as ChapterRepository
    participant DB as ChaptersDb

    Staff->>GW: POST /api/chapters + JWT + DTO
    GW->>C: forward
    C->>CA: GetByIdAsync(CourseId)
    CA->>CS: GET /api/courses/{id} + Internal Key
    alt Course không có
        C-->>Staff: 400
    else Course có
        C->>C: CanManageStaff(course.StaffId)
        alt Không có quyền
            C-->>Staff: 403
        else Có quyền
            C->>S: CreateAsync(dto)
            S->>CA: GetByIdAsync lần 2 (validate)
            S->>R: NumberExistsAsync(courseId, number)
            alt Trùng/validate lỗi
                S-->>Staff: 400
            else Hợp lệ
                S->>R: AddAsync(Chapter)
                R->>DB: INSERT
                S-->>Staff: 201 ChapterDto
            end
        end
    end
```

### 5.2 Cập nhật và chuyển chapter sang khóa khác

```mermaid
sequenceDiagram
    autonumber
    actor Staff
    participant C as ChaptersController
    participant S as ChapterAppService
    participant CA as CoursesApiClient
    participant R as ChapterRepository

    Staff->>C: PUT /api/chapters/{id}
    C->>S: GetByIdAsync(id)
    S->>R: GetByIdAsync
    S->>CA: GetByIdAsync(course cũ)
    C->>C: quyền trên StaffId cũ
    C->>CA: GetByIdAsync(dto.CourseId)
    C->>C: quyền trên StaffId mới
    C->>S: UpdateAsync(id, dto)
    S->>CA: validate course mới
    S->>R: NumberExistsAsync(exclude id)
    S->>R: UpdateAsync
    S-->>Staff: 200 ChapterDto
```

### 5.3 Import upsert

```mermaid
sequenceDiagram
    autonumber
    actor Admin
    participant C as ChaptersController
    participant S as ChapterAppService
    participant CA as CoursesApiClient
    participant R as ChapterRepository

    Admin->>C: POST /import CSV/XLSX
    C->>S: ImportAsync(stream, format)
    loop từng dòng
        S->>S: require CourseName/Title/ChapterNumber
        S->>CA: GetByNameAsync(CourseName)
        Note over CA: GetAll courses rồi lọc ignore-case
        alt Không tìm thấy Course
            S->>S: ImportRowError
        else Tìm thấy
            S->>R: GetByCourseAndNumberAsync
            alt Chưa có
                S->>S: CreateAsync
            else Đã có
                S->>S: UpdateAsync
            end
        end
    end
    S-->>Admin: ImportResult
```

### 5.4 Đọc danh sách non-Admin hiện tại

```mermaid
sequenceDiagram
    autonumber
    actor Staff
    participant C as ChaptersController
    participant S as ChapterAppService
    participant R as ChapterRepository
    participant CA as CoursesApiClient

    Staff->>C: GET /paged?page=2
    C->>S: GetPagedAsync (chưa truyền staffId)
    S->>R: Query page 2 của toàn hệ thống
    S->>CA: GetMapAsync tất cả courses
    S-->>C: PagedResult toàn hệ thống đã enrich
    C->>C: lọc Items StaffId == me
    C-->>Staff: totalCount = số item còn lại trên page
    Note over C: Có thể sai totalPages và bỏ sót chapter ở page khác
```

---

## 6. Sơ đồ Hoạt động — Activity Diagram

### 6.1 Create / Update

```mermaid
flowchart TD
    A([Create / Update]) --> B{JWT hợp lệ?}
    B -->|Không| Z0([401])
    B -->|Có| C{Course tồn tại?}
    C -->|Không| Z1([400])
    C -->|Có| D{Admin hoặc StaffId == me?}
    D -->|Không| Z2([403])
    D -->|Có| E[Validate Chapter]
    E --> F{Number unique?<br/>Title/status/duration/order/text hợp lệ?}
    F -->|Không| Z1
    F -->|Có| G{Create hay Update?}
    G -->|Create| H[New Guid + CreatedAt + INSERT]
    G -->|Update| I[Gán toàn bộ field + UPDATE]
    H --> J[Map CourseName/Staff + StatusLabel]
    I --> J
    J --> K([201 / 200])
```

### 6.2 Import

```mermaid
flowchart TD
    A([Admin import]) --> B{File có dữ liệu ≤ 10MB?}
    B -->|Không| Z0([400])
    B -->|Có| C[Read rows]
    C --> D{Required fields hợp lệ?}
    D -->|Không| E[Thêm row error]
    D -->|Có| F[Resolve CourseName]
    F --> G{Course tìm thấy?}
    G -->|Không| E
    G -->|Có| H{CourseId + ChapterNumber tồn tại?}
    H -->|Không| I[Create]
    H -->|Có| J[Update]
    I --> K{Còn dòng?}
    J --> K
    E --> K
    K -->|Có| C
    K -->|Không| L([ImportResult])
```

---

## 7. Sơ đồ Trạng thái — State Machine Diagram

```mermaid
stateDiagram-v2
    [*] --> Draft: Create Status=1

    Draft --> Published: xuất bản
    Draft --> Archived: lưu trữ bản nháp
    Draft --> Deleted: hard delete

    Published --> Draft: thu hồi về nháp
    Published --> Archived: ngừng sử dụng
    Published --> Deleted: hard delete

    Archived --> Draft: khôi phục để sửa
    Archived --> Published: xuất bản lại
    Archived --> Deleted: hard delete

    Deleted --> [*]

    note right of Published
      Code hiện không áp đặt điều kiện:
      Content bắt buộc, Course published,
      hay Duration > 0 trước khi publish.
    end note
```

`ChapterStatus` hiện là trạng thái dữ liệu đơn giản; mọi chuyển đổi 1↔2↔3 đều được phép qua Update.

---

## 8. Sơ đồ Triển khai — Deployment Diagram

```mermaid
flowchart TB
    subgraph Client["Client node"]
        FE[Web / SPA]
    end
    subgraph Edge["Edge node"]
        GW["Gateway YARP :5000<br/>/api/chapters/**"]
    end
    subgraph Services["Application nodes"]
        CH["ChaptersService :5018"]
        CO["CoursesService :5017"]
        Auth["Auth / Users"]
    end
    subgraph Data["Data nodes"]
        CDB[("ChaptersDb<br/>SQL Server")]
        CODB[("CoursesDb")]
    end

    FE -->|JWT| GW --> CH
    CH -->|"HTTP + X-Internal-Service-Key"| CO
    CH -->|EF Core| CDB
    CO --> CODB
    GW -.-> Auth
```

| Node | Trách nhiệm |
|------|-------------|
| Gateway | Route và edge authentication |
| ChaptersService `:5018` | Chapter API/business |
| CoursesService `:5017` | Course existence/ownership/enrichment |
| ChaptersDb | Chapter data |

Không Redis, RabbitMQ hoặc background worker.

---

## 9. Sơ đồ Thành phần — Component Diagram

```mermaid
flowchart TB
    subgraph ChaptersService["«component» ChaptersService"]
        API["API<br/>ChaptersController"]
        APP["Application<br/>ChapterAppService"]
        DAL["Persistence<br/>ChapterRepository"]
        EF["Data<br/>ChaptersDbContext"]
        INT["Integration<br/>CoursesApiClient"]
        DOM["Domain<br/>Chapter + ChapterStatus"]
        DTO["Contracts<br/>ChapterDtos + Labels"]
    end

    Shared["Shared<br/>Auth / Pagination / Search / ImportExport"]
    Courses[CoursesService]
    DB[(ChaptersDb)]

    API --> APP
    API --> INT
    API -.-> Shared
    APP --> DAL --> EF --> DB
    APP --> INT --> Courses
    APP --> DOM
    APP --> DTO
    DAL --> DOM
```

---

## 10. Sơ đồ Đối tượng — Object Diagram

```mermaid
classDiagram
    direction LR

    class course1 {
        <<object : ExternalCourseDto>>
        Id = c1...
        CourseName = "Lập trình C#"
        StaffId = u1...
        StaffFullName = "Nguyễn Văn A"
    }

    class chapter1 {
        <<object : Chapter>>
        Id = ch1...
        CourseId = c1...
        ChapterNumber = 1
        Title = "C# cơ bản"
        DurationMinutes = 90
        SortOrder = 10
        Status = Published
        IsRequired = true
    }

    class dto1 {
        <<object : ChapterDto>>
        CourseName = "Lập trình C#"
        StaffId = u1...
        StaffFullName = "Nguyễn Văn A"
        StatusLabel = "Đã xuất bản"
    }

    course1 ..> chapter1 : CourseId logic
    chapter1 --> dto1 : entity fields
    course1 --> dto1 : enrich ownership/course
```

---

## 11. Sơ đồ Use Case — Use Case Diagram

**Hệ thống:** ChaptersService (quản lý chương học thuộc khóa) — Port **5018**, DB **ChaptersDb**, Gateway `/api/chapters`.  
**Actors chính:** Giảng viên (chủ khóa / course owner), Admin.  
**Actor phụ (supporting):** CoursesService — validate/enrich `CourseId` + `StaffId`.

### 11.1 Sơ đồ tổng quan

```mermaid
flowchart TB
    subgraph Actors["Actors"]
        Teacher(["«actor»<br/>Giảng viên<br/>(course owner)"])
        Admin(["«actor»<br/>Admin"])
        Courses(["«actor»<br/>CoursesService"])
    end

    subgraph System["«system» ChaptersService"]
        UC01(["UC-01 Xem danh sách chương"])
        UC02(["UC-02 Xem danh sách phân trang / tìm kiếm"])
        UC03(["UC-03 Xem chi tiết theo Id"])
        UC04(["UC-04 Tạo chương"])
        UC05(["UC-05 Cập nhật chương"])
        UC06(["UC-06 Xóa chương"])
        UC07(["UC-07 Export CSV/XLSX"])
        UC08(["UC-08 Tải template import"])
        UC09(["UC-09 Import upsert chương"])
        UC10(["UC-10 Kiểm tra sức khỏe dịch vụ"])
    end

    Teacher --> UC01
    Teacher --> UC02
    Teacher --> UC03
    Teacher --> UC04
    Teacher --> UC05
    Teacher --> UC06

    Admin --> UC01
    Admin --> UC02
    Admin --> UC03
    Admin --> UC04
    Admin --> UC05
    Admin --> UC06
    Admin --> UC07
    Admin --> UC08
    Admin --> UC09

    UC01 -.->|«include» enrich Course + StaffId| Courses
    UC02 -.->|«include» enrich Course + StaffId| Courses
    UC03 -.->|«include» enrich Course + StaffId| Courses
    UC04 -.->|«include» validate Course + CanManageStaff| Courses
    UC05 -.->|«include» validate Course đích + ownership| Courses
    UC06 -.->|«include» enrich StaffId ownership| Courses
    UC09 -.->|«include» resolve CourseName| Courses
    UC09 -.->|«include»| UC04
    UC09 -.->|«include»| UC05
```

> Mermaid không có kiểu `usecaseDiagram` chuẩn UML; sơ đồ trên dùng flowchart với stereotype «actor» / «system» / quan hệ `include` / `extend`.

### 11.2 Sơ đồ theo gói chức năng

```mermaid
flowchart LR
    Teacher(["Giảng viên"])
    Admin(["Admin"])

    subgraph Browse["Gói: Tra cứu"]
        B1([List / paged])
        B2([Chi tiết theo Id])
        B3([Lọc courseId / status])
        B4([Tìm kiếm q])
        B5([Non-Admin: StaffId == me])
    end

    subgraph Authoring["Gói: Soạn thảo chương"]
        A1([Tạo chương])
        A2([Sửa / chuyển khóa đích])
        A3([Xóa chương])
        A4([Draft / Published / Archived])
        A5([Unique CourseId + ChapterNumber])
    end

    subgraph AdminOps["Gói: Quản trị dữ liệu"]
        D1([Export])
        D2([Import template])
        D3([Import upsert CourseName+ChapterNumber])
        D4([Xem toàn bộ chương])
    end

    Teacher --> Browse
    Teacher --> Authoring
    Admin --> Browse
    Admin --> Authoring
    Admin --> AdminOps
```

### 11.3 Actors

| Actor | Loại | Mô tả |
|-------|------|--------|
| **Giảng viên (course owner)** | Primary | JWT đã login; thao tác chương thuộc khóa mình quản lý (`CanManageStaff(course.StaffId)`); list non-Admin lọc `StaffId == me` sau enrich |
| **Admin** | Primary | Role Admin; xem mọi chương; import/export (Admin IO) |
| **CoursesService** | Supporting | Validate `CourseId` tồn tại; enrich `CourseName` / `StaffId` / `StaffFullName`; resolve `CourseName` khi import |
| **Gateway / Auth** *(ngầm)* | Supporting | JWT edge; tiền điều kiện mọi UC API (trừ `/health`) |

### 11.4 Danh sách Use Case

| ID | Use Case | Actor chính | Include / Extend | API |
|----|----------|-------------|------------------|-----|
| UC-01 | Xem danh sách chương | Giảng viên, Admin | include → enrich Courses; Non-Admin lọc `StaffId==me` | `GET /api/chapters` |
| UC-02 | Xem phân trang / tìm kiếm | Giảng viên, Admin | filter `courseId`/`status`/`q`; cùng ownership | `GET /api/chapters/paged` |
| UC-03 | Xem chi tiết theo Id | Giảng viên, Admin | include enrich; `CanManageStaff(StaffId)` | `GET /api/chapters/{id}` |
| UC-04 | Tạo chương | Giảng viên, Admin | validate course + `CanManageStaff(course.StaffId)` | `POST /api/chapters` |
| UC-05 | Cập nhật chương | Giảng viên, Admin | ownership chương cũ **và** khóa đích | `PUT /api/chapters/{id}` |
| UC-06 | Xóa chương | Giảng viên, Admin | ownership `CanManageStaff(StaffId)` | `DELETE /api/chapters/{id}` |
| UC-07 | Export CSV/XLSX | Admin | — | `GET /api/chapters/export` |
| UC-08 | Tải template import | Admin | — | `GET /api/chapters/import-template` |
| UC-09 | Import upsert | Admin | upsert theo `CourseName` + `ChapterNumber`; include Create/Update | `POST /api/chapters/import` |
| UC-10 | Health check | Hệ thống / Ops | kiểm tra `ChaptersDb` | `GET /health` |

### 11.5 Quan hệ Include / Extend

| Quan hệ | Từ → Đến | Ý nghĩa |
|---------|----------|---------|
| «include» | UC-01…UC-03 → Enrich Courses | Map `CourseId` → `CourseName`, `StaffId`, `StaffFullName` |
| «include» | UC-04 → Validate Course | Course phải tồn tại; `CanManageStaff(course.StaffId)` |
| «include» | UC-05 → Ownership kép | Quyền trên StaffId hiện tại **và** StaffId khóa đích khi đổi `CourseId` |
| «include» | UC-06 → Enrich StaffId | Lấy StaffId từ course gắn chapter trước khi kiểm ownership |
| «include» | UC-09 → Resolve CourseName | Courses GetAll/map tên → `CourseId` |
| «include» | UC-09 → UC-04 hoặc UC-05 | Upsert theo cặp `(CourseId, ChapterNumber)` |
| «extend» | UC-04/UC-05 ← Status | Chuyển Draft(1) / Published(2) / Archived(3) khi ghi |

### 11.6 Ràng buộc nghiệp vụ gắn Use Case

```text
«precondition» mọi UC CRUD/đọc (trừ health)
  └─ JWT hợp lệ (Authorize)

UC-01 / UC-02 Non-Admin
  └─ sau enrich: chỉ giữ bản ghi StaffId == claim sub (me)

UC-03 / UC-05 / UC-06 Ownership
  └─ CanManageStaff(StaffId)  (Admin hoặc chủ khóa)

UC-04 Create
  ├─ CourseId hợp lệ (CoursesService)
  ├─ CanManageStaff(course.StaffId)
  ├─ Unique (CourseId, ChapterNumber)
  └─ Status ∈ Draft / Published / Archived (1–3)

UC-05 Update
  ├─ quyền trên chương hiện tại
  ├─ nếu đổi CourseId → validate khóa đích + CanManageStaff(target.StaffId)
  └─ Unique (CourseId, ChapterNumber) trên bản ghi sau cập nhật

UC-09 Import
  ├─ Role == Admin
  ├─ resolve CourseName → CourseId
  └─ upsert theo CourseName + ChapterNumber

UC-07 / UC-08 / UC-09
  └─ Role == Admin (Admin IO)
```

---

## 12. User Story Mapping

**Persona:** Giảng viên/chủ khóa học, Admin đào tạo, người dùng đã đăng nhập.

```text
EPIC: Quản lý chương học trong khóa (ChaptersService)
│
├─ ACTIVITY: Xây dựng cấu trúc khóa học
│   ├─ US-01  Chủ khóa tạo chương cho khóa của mình.
│   ├─ US-02  Đặt số chương duy nhất trong từng khóa.
│   ├─ US-03  Điều chỉnh SortOrder độc lập ChapterNumber.
│   ├─ US-04  Đánh dấu chương bắt buộc/tùy chọn.
│   └─ US-05  Nhập thời lượng, tóm tắt và nội dung.
│
├─ ACTIVITY: Quản lý vòng đời nội dung
│   ├─ US-06  Lưu chương ở trạng thái Nháp.
│   ├─ US-07  Xuất bản chương.
│   ├─ US-08  Lưu trữ/khôi phục chương.
│   └─ US-09  Xóa chương.
│
├─ ACTIVITY: Tra cứu
│   ├─ US-10  Xem chương theo khóa/trạng thái.
│   ├─ US-11  Tìm kiếm title/summary/note.
│   ├─ US-12  Xem tên khóa và giảng viên được enrich.
│   └─ US-13  Non-Admin chỉ xem dữ liệu thuộc khóa mình quản lý.
│
└─ ACTIVITY: Quản trị dữ liệu
    ├─ US-14  Admin xem toàn bộ.
    ├─ US-15  Admin import upsert theo CourseName + ChapterNumber.
    └─ US-16  Admin export/template CSV/XLSX.
```

### MoSCoW

| ID | Story | Priority | Cơ chế |
|----|-------|----------|--------|
| US-01 | Create chapter | Must | POST |
| US-02 | Unique chapter number | Must | validation + unique index |
| US-03 | Sort order | Should | SortOrder |
| US-04 | Required flag | Should | IsRequired |
| US-05 | Nội dung | Must | Summary/Content/Duration |
| US-06 | Draft | Must | Status=1 |
| US-07 | Publish | Must | Status=2 |
| US-08 | Archive | Should | Status=3 |
| US-09 | Delete | Must | hard delete |
| US-10 | Filter | Must | courseId/status |
| US-11 | Search | Should | Approximate |
| US-12 | Enrich | Must | CoursesApiClient |
| US-13 | Ownership | Must | CanManageStaff |
| US-14 | Admin view | Must | role bypass |
| US-15 | Import | Should | upsert key |
| US-16 | Export/template | Should | TabularIO |

---

## 13. Đánh giá thuộc tính chất lượng

| Thuộc tính | Hiện trạng | Đánh giá |
|------------|------------|----------|
| Modularity | Controller/App/Repo/Data/Integration tách rõ | Tốt |
| Data integrity | Unique DB index + app validation | Tốt trong service |
| Cross-service consistency | HTTP sync, không cascade/event | Trung bình |
| Availability | Phụ thuộc trực tiếp CoursesService | Cần cải thiện |
| Performance | List enrich bằng một GetAll; detail GetById | Chấp nhận được quy mô nhỏ |
| Pagination ownership | Lọc sau phân trang | Không chính xác |
| Security | Ownership dựa external StaffId | Có rủi ro fail-open |
| Auditability | Chỉ CreatedAt, không UpdatedAt/actor | Thiếu |
| Scalability | Stateless app + SQL | Có thể scale ngang, nhưng Courses calls tăng |

### Khuyến nghị thiết kế

1. Thêm `StaffId` snapshot vào Chapter hoặc hỗ trợ Courses API trả danh sách CourseId theo owner để lọc trước phân trang.
2. Quyền phải **fail-closed** khi CoursesService không khả dụng.
3. Thêm `UpdatedAt`, `CreatedBy`, `UpdatedBy`, soft delete nếu cần audit.
4. Thêm event `CourseDeleted/OwnerChanged` để xử lý chapter mồ côi.
5. Dùng typed `HttpClient` resilience: timeout, retry jitter, circuit breaker.
6. Tránh double-call Course bằng một authorization/application policy dùng cùng snapshot.
7. Với published chapter, cân nhắc invariant Content không rỗng và Course phải published.
8. Import nên resolve toàn bộ CourseName một lần thành map thay vì tải list cho từng row.
9. Nếu `CourseName` không unique, import nên dùng `CourseCode` hoặc `CourseId`.
10. Thêm integration test cho ownership, Courses down, concurrent duplicate number và pagination.

## API

| Method | Path | Role | Mô tả |
|--------|------|------|-------|
| GET | `/api/chapters` | All | Danh sách (lọc `courseId`, `status`) |
| GET | `/api/chapters/paged` | All | Phân trang + tìm kiếm `q` |
| GET | `/api/chapters/{id}` | All | Chi tiết |
| POST | `/api/chapters` | All | Tạo mới |
| PUT | `/api/chapters/{id}` | All | Cập nhật |
| DELETE | `/api/chapters/{id}` | All | Xoá |
| GET | `/api/chapters/export` | Admin | Xuất file |
| GET | `/api/chapters/import-template` | Admin | Template |
| POST | `/api/chapters/import` | Admin | Import |
| GET | `/health` | — | Healthcheck |

## Enum `ChapterStatus`

| Giá trị | Nhãn |
|---------|------|
| 1 | Nháp |
| 2 | Đã xuất bản |
| 3 | Lưu trữ |

## Chạy riêng

```bash
dotnet run --project backend/ChaptersService
```
