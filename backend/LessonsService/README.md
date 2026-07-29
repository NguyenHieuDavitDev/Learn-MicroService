# LessonsService

Quản lý **bài học** thuộc chương học. Port **5019** → **LessonsDb**. Gateway: `/api/lessons`.

Phụ thuộc: `ChaptersService` (`:5018`) — validate / enrich `ChapterId` (kèm `CourseId`, `StaffId`).

## Luồng tổng

`LessonsController` → `ILessonAppService` / `LessonAppService` → `ILessonRepository` / `LessonRepository` → `LessonsDbContext` → `LessonsDb`.  
Validate / enrich chương: `IChaptersApiClient` → ChaptersService.  
Ownership: `ExternalChapterDto.StaffId` → `User.CanManageStaff`.

---

## 1. Phân tích Class Diagram

Ký hiệu visibility: `+` public · `-` private · `#` protected · `~` internal · «interface» / «record» / «enumeration» / «static».  
`$` = static · `*` = extension method.

### 1.0 Cấu trúc thư mục ↔ lớp

```text
LessonsService/
├── Program.cs                         ← Composition root (DI + middleware + /health)
├── LessonsService.csproj              ← net10.0, EF SQL Server, Shared
├── appsettings.json                   ← Logging / AllowedHosts
├── Controllers/
│   └── LessonsController.cs           ← LessonsController
├── Data/
│   ├── LessonsDbContext.cs            ← LessonsDbContext
│   └── DatabaseBootstrap.cs           ← DatabaseBootstrap «static»
├── Dto/
│   └── LessonDtos.cs                  ← LessonDto, CreateLessonDto, UpdateLessonDto, LessonLabels
├── Entities/
│   └── Lesson.cs                      ← LessonStatus «enum», Lesson
├── Messaging/
│   └── ChaptersApiClient.cs           ← ExternalChapterDto, IChaptersApiClient, ChaptersApiClient
├── Properties/
│   └── launchSettings.json            ← profile http :5019 (không phải class C#)
├── Repositories/
│   ├── ILessonRepository.cs           ← ILessonRepository «interface»
│   └── LessonRepository.cs            ← LessonRepository
└── Services/
    └── LessonAppService.cs            ← ILessonAppService, LessonAppService, LessonFields
```

| Thư mục / File | Stereotype UML | Vai trò trong Class Diagram |
|----------------|----------------|-----------------------------|
| `Program.cs` | «composition root» | Wiring DI, pipeline, health |
| `Controllers/` | Presentation | HTTP + authz + map status |
| `Services/` | Application | Nghiệp vụ, validate, import/export, map DTO |
| `Repositories/` | Persistence port/adapter | Truy vấn / ghi `Lesson` |
| `Data/` | Infrastructure EF | DbContext + bootstrap DB |
| `Entities/` | Domain model | Aggregate `Lesson` + enum status |
| `Dto/` | Data Transfer | Request/response + label helper |
| `Messaging/` | Anti-corruption / HTTP client | Sync sang ChaptersService |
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

    class LessonsController {
        -ILessonAppService lessons
        -IChaptersApiClient chapters
        +GetAll(Guid?, byte?) IActionResult
        +GetPaged(int, int, string?, Guid?, byte?) IActionResult
        +GetById(Guid) IActionResult
        +Create(CreateLessonDto) IActionResult
        +Update(Guid, UpdateLessonDto) IActionResult
        +Delete(Guid) IActionResult
        +Export(string, string?, Guid?, byte?) IActionResult
        +ImportTemplate(string) IActionResult
        +Import(IFormFile, string?) IActionResult
    }

    class ILessonAppService {
        <<interface>>
        +GetAllAsync(Guid?, byte?)
        +GetPagedAsync(PagedQuery, Guid?, byte?)
        +ExportAsync(string?, TabularFormat, Guid?, byte?)
        +GetImportTemplateAsync(TabularFormat)
        +ImportAsync(Stream, TabularFormat)
        +GetByIdAsync(Guid)
        +CreateAsync(CreateLessonDto)
        +UpdateAsync(Guid, UpdateLessonDto)
        +DeleteAsync(Guid)
    }

    class LessonAppService {
        +ImportHeaders string[]$
        -ILessonRepository lessons
        -IChaptersApiClient chapters
        -ValidateAsync(...) LessonFields
        -MapListAsync(List~Lesson~)
        -ToDto(Lesson, ExternalChapterDto?) LessonDto$
        -Trim(string?, int, bool) string?$
        -ParseByte(string?, byte) byte$
        -ParseNullableInt(string?) int?$
        -ParseBool(string?, bool) bool$
    }

    class LessonFields {
        <<record struct>>
        -string Title
        -string? Summary
        -string? Content
        -string? VideoUrl
        -string? MaterialUrl
        -int SortOrder
        -LessonStatus Status
        -string? Note
    }

    class ILessonRepository {
        <<interface>>
        +GetPagedAsync(...)
        +SearchAllAsync(...)
        +GetAllAsync(Guid?, byte?)
        +GetByIdAsync(Guid)
        +GetByChapterAndNumberAsync(Guid, int)
        +NumberExistsAsync(Guid, int, Guid?)
        +AddAsync(Lesson)
        +UpdateAsync(Lesson)
        +DeleteAsync(Guid)
    }

    class LessonRepository {
        -LessonsDbContext db
        -ApplyFilters(IQueryable, Guid?, byte?)$
        -ApplySearch(IQueryable, string?)$
    }

    class Lesson {
        +Guid Id
        +Guid ChapterId
        +int LessonNumber
        +string Title
        +string? Summary
        +string? Content
        +string? VideoUrl
        +string? MaterialUrl
        +int? DurationMinutes
        +int SortOrder
        +LessonStatus Status
        +bool IsPreview
        +bool IsRequired
        +string? Note
        +DateTime CreatedAt
    }

    class LessonStatus {
        <<enumeration>>
        Draft = 1
        Published = 2
        Archived = 3
    }

    class LessonLabels {
        <<static>>
        +StatusOf(LessonStatus) string$
        +IsValidStatus(byte) bool$
    }

    class LessonsDbContext {
        +DbSet~Lesson~ Lessons
        #OnModelCreating(ModelBuilder)
    }

    class DatabaseBootstrap {
        <<static>>
        +ServiceDatabase Database$
        +string DatabaseName$
        +AddLessonsDatabase()*
        +InitializeLessonsDatabaseAsync()*
    }

    class IChaptersApiClient {
        <<interface>>
        +GetByIdAsync(Guid)
        +GetAllAsync()
        +GetMapAsync()
    }

    class ChaptersApiClient {
        -HttpClient http
    }

    class ExternalChapterDto {
        <<record>>
        +Guid Id
        +Guid CourseId
        +string? CourseName
        +Guid? StaffId
        +string? StaffFullName
        +int ChapterNumber
        +string Title
    }

    class LessonDto {
        <<record>>
        +Guid Id
        +Guid ChapterId
        +string? ChapterTitle
        +Guid? CourseId
        +string? CourseName
        +Guid? StaffId
        +string? StaffFullName
        +int LessonNumber
        +string Title
        +byte Status
        +string StatusLabel
        +bool IsPreview
        +bool IsRequired
    }

    class CreateLessonDto {
        <<record>>
        +Guid ChapterId
        +int LessonNumber
        +string Title
        +int? SortOrder
        +byte Status
        +bool IsPreview
        +bool IsRequired
    }

    class UpdateLessonDto {
        <<record>>
        +Guid ChapterId
        +int LessonNumber
        +string Title
        +int? SortOrder
        +byte Status
        +bool IsPreview
        +bool IsRequired
    }

    Program ..> LessonsController : maps
    Program ..> DatabaseBootstrap : registers / initializes
    Program ..> ILessonRepository : DI
    Program ..> ILessonAppService : DI
    Program ..> IChaptersApiClient : HttpClient DI
    LessonsController --> ILessonAppService : dependency
    LessonsController --> IChaptersApiClient : ownership pre-check
    ILessonAppService <|.. LessonAppService : realization
    LessonAppService --> ILessonRepository : persists
    LessonAppService --> IChaptersApiClient : validates / enriches
    LessonAppService ..> LessonFields : validated values
    LessonAppService ..> Lesson : creates / updates
    LessonAppService ..> LessonDto : maps
    LessonAppService ..> LessonLabels : status label
    ILessonRepository <|.. LessonRepository : realization
    LessonRepository --> LessonsDbContext : uses
    LessonsDbContext "1" --> "*" Lesson : manages
    Lesson --> LessonStatus : status
    DatabaseBootstrap ..> LessonsDbContext : configures
    IChaptersApiClient <|.. ChaptersApiClient : realization
    ChaptersApiClient ..> ExternalChapterDto : deserializes
    LessonsController ..> CreateLessonDto : receives
    LessonsController ..> UpdateLessonDto : receives
```

### 1.2 Quan hệ tổng hợp (UML)

| Quan hệ (UML) | Từ → Đến | Ý nghĩa trong LessonsService |
|---------------|----------|------------------------------|
| **Dependency** | `Program` → service/repo/client | Composition root đăng ký DI |
| **Dependency** | `LessonsController` → `ILessonAppService` | Ủy thác CRUD + import/export |
| **Dependency** | `LessonsController` → `IChaptersApiClient` | Pre-check ownership Create/Update |
| **Realization** | `LessonAppService` → `ILessonAppService` | Application layer |
| **Realization** | `LessonRepository` → `ILessonRepository` | Persistence adapter |
| **Realization** | `ChaptersApiClient` → `IChaptersApiClient` | HTTP sang ChaptersService |
| **Association (EF)** | `LessonsDbContext` → `Lesson` | 1 context quản lý N `Lessons` |
| **Dependency** | `Lesson` → `LessonStatus` | Enum lưu TINYINT |
| **Dependency** | `LessonAppService` → `LessonFields` | Value đã validate trước khi gán entity |
| **Mapping** | `Lesson` + `ExternalChapterDto` → `LessonDto` | Enrich Chapter/Course/Staff |
| **Dependency logic** | `Lesson.ChapterId` → `Chapter.Id` | Cross-service, không FK SQL |
| **Generalization** | `LessonsController` → `ControllerBase` | ASP.NET Core MVC |
| **Generalization** | `LessonsDbContext` → `DbContext` | EF Core |
| **Uses (Shared)** | Controller/Service → `PagedQuery`, `TabularIO`, `AppRoles`, `CanManageStaff` | Pagination, import/export, auth |

> Giống ChaptersService: `Lesson` **không lưu `StaffId`**. Ownership suy ra từ Chapter → StaffId. Có rủi ro **fail-open** khi enrich thất bại (`StaffId` null).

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
| Data | `AddLessonsDatabase` → `LessonsDbContext` |
| Messaging | `AddHttpClient<IChaptersApiClient, ChaptersApiClient>` + `InternalServiceKeyHandler` |
| App DI | `AddScoped<ILessonRepository, LessonRepository>` |
| App DI | `AddScoped<ILessonAppService, LessonAppService>` |
| Startup | `InitializeLessonsDatabaseAsync()` |
| Pipeline | CORS → Authentication → Authorization → `MapControllers` |
| Health | `GET /health` kiểm `LessonsDbContext.Database.CanConnectAsync` |

**Cấu hình liên quan**

| File | Nội dung |
|------|----------|
| `appsettings.json` | Logging; connection/JWT từ env (Shared) |
| `Properties/launchSettings.json` | Profile `http` → `http://localhost:5019` |
| `LessonsService.csproj` | `net10.0`, EF SQL Server, reference `Shared` |

---

### 1.4 `Controllers/` — Presentation

#### `LessonsController`

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `LessonsController` |
| **Namespace** | `LessonsService.Controllers` |
| **File** | `Controllers/LessonsController.cs` |
| **Kế thừa** | `ControllerBase` |
| **Attributes** | `[ApiController]`, `[Route("api/lessons")]`, `[Authorize]` |
| **DI** | Primary constructor `(ILessonAppService lessons, IChaptersApiClient chapters)` |

**Thuộc tính**

| Visibility | Tên | Kiểu | Ghi chú |
|------------|-----|------|---------|
| `-` private (primary ctor) | `lessons` | `ILessonAppService` | Nghiệp vụ |
| `-` private (primary ctor) | `chapters` | `IChaptersApiClient` | Pre-check Chapter/Staff khi Create/Update |

**Phương thức**

| Visibility | Signature | Route / Quyền | Vai trò |
|------------|-----------|---------------|---------|
| `+` | `GetAll(Guid? chapterId, byte? status)` | `GET /` · All | Admin: full; non-Admin: `StaffId == me` |
| `+` | `GetPaged(...)` | `GET /paged` · All | Phân trang; non-Admin lọc **sau** page |
| `+` | `GetById(Guid id)` | `GET /{id}` · All | 404 / Forbid nếu không `CanManageStaff` |
| `+` | `Create(CreateLessonDto dto)` | `POST /` · All | Chapter tồn tại + ownership rồi tạo |
| `+` | `Update(Guid id, UpdateLessonDto dto)` | `PUT /{id}` · All | Kiểm quyền chapter cũ **và** chapter mới |
| `+` | `Delete(Guid id)` | `DELETE /{id}` · All | Ownership rồi hard delete |
| `+` | `Export(...)` | `GET /export` · Admin | CSV/XLSX |
| `+` | `ImportTemplate(string format)` | `GET /import-template` · Admin | File mẫu |
| `+` | `Import(IFormFile, string?)` | `POST /import` · Admin · ≤10MB | Upsert theo ChapterId+LessonNumber |

**Mối quan hệ**

- **Dependency** → `ILessonAppService`, `IChaptersApiClient`.
- **Dependency** → DTO: `LessonDto`, `CreateLessonDto`, `UpdateLessonDto`.
- **Uses (Shared)** → `AppRoles`, `GetUserId`, `CanManageStaff`, `PagedQuery`/`PagedResultDto`, `TabularIO`.
- **Không** gọi Repository / DbContext trực tiếp.

---

### 1.5 `Services/` — Application layer

#### `ILessonAppService` / `LessonAppService`

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `ILessonAppService` «interface», `LessonAppService` class |
| **Namespace** | `LessonsService.Services` |
| **File** | `Services/LessonAppService.cs` |
| **DI** | Primary constructor `(ILessonRepository lessons, IChaptersApiClient chapters)` |

**Thuộc tính**

| Visibility | Tên | Kiểu | Ghi chú |
|------------|-----|------|---------|
| `+` static readonly | `ImportHeaders` | `string[]` | 13 cột: ChapterId … Note |
| `-` private (primary ctor) | `lessons` | `ILessonRepository` | Persist |
| `-` private (primary ctor) | `chapters` | `IChaptersApiClient` | Validate/enrich chương |

**Phương thức public**

| Visibility | Signature | Kết quả |
|------------|-----------|---------|
| `+` | `GetAllAsync(Guid? chapterId, byte? status)` | `List<LessonDto>` đã enrich |
| `+` | `GetPagedAsync(PagedQuery, Guid?, byte?)` | `PagedResultDto<LessonDto>` |
| `+` | `ExportAsync(string? q, TabularFormat, Guid?, byte?)` | `byte[]` tabular |
| `+` | `GetImportTemplateAsync(TabularFormat)` | `byte[]` template |
| `+` | `ImportAsync(Stream, TabularFormat)` | `ImportResult` |
| `+` | `GetByIdAsync(Guid)` | `(LessonDto?, string? Error)` |
| `+` | `CreateAsync(CreateLessonDto)` | `(LessonDto?, string?)` |
| `+` | `UpdateAsync(Guid, UpdateLessonDto)` | `(LessonDto?, string?)` |
| `+` | `DeleteAsync(Guid)` | `(bool Success, string? Error)` |

**Phương thức private**

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `-` | `ValidateAsync(... , Guid? excludeId)` | Invariant + trả `LessonFields` + `ExternalChapterDto?` |
| `-` | `MapListAsync(List<Lesson>)` | `GetMapAsync` rồi `ToDto` |
| `-` static | `ToDto(Lesson, ExternalChapterDto?)` | Map + `LessonLabels.StatusOf` |
| `-` static | `Trim` / `ParseByte` / `ParseNullableInt` / `ParseBool` | Helpers |

**Nested type**

| Mục | Nội dung |
|-----|----------|
| **Tên** | `LessonFields` «record struct» private |
| **Fields** | `Title`, `Summary`, `Content`, `VideoUrl`, `MaterialUrl`, `SortOrder`, `Status`, `Note` |

**Quy tắc `ValidateAsync`**

| Rule | Điều kiện |
|------|-----------|
| ChapterId | ≠ `Guid.Empty` và tồn tại qua Chapters API |
| LessonNumber | `[1, 9999]` và unique theo ChapterId |
| Title | trim, dài `1–200` |
| Status | `IsValidStatus` → `1–3` |
| DurationMinutes | nếu có: `[0, 100000]` |
| SortOrder | mặc định = LessonNumber; `[0, 999999]` |
| Summary / Content / Note | max `500` / `8000` / `500` |
| VideoUrl / MaterialUrl | max `500` mỗi URL |

**Mối quan hệ**

- **Realization** → `ILessonAppService`.
- **Uses** → `ILessonRepository`, `IChaptersApiClient`.
- **Creates / Updates** → `Lesson` (**không** set `UpdatedAt` — entity không có field này).
- **Được dùng bởi** → `LessonsController`.

---

### 1.6 `Repositories/` — Persistence

#### `ILessonRepository`

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `+` | `GetPagedAsync(page, pageSize, q, chapterId?, status?)` | Page + TotalCount |
| `+` | `SearchAllAsync(q, chapterId?, status?)` | Export |
| `+` | `GetAllAsync(chapterId?, status?)` | List không search |
| `+` | `GetByIdAsync(Guid)` | `Lesson?` |
| `+` | `GetByChapterAndNumberAsync(Guid, int)` | Khóa natural import upsert |
| `+` | `NumberExistsAsync(Guid, int, Guid? excludeId)` | Guard unique |
| `+` | `AddAsync` / `UpdateAsync` / `DeleteAsync` | Persist |

#### `LessonRepository`

| Mục | Nội dung |
|-----|----------|
| **File** | `Repositories/LessonRepository.cs` |
| **DI** | Primary constructor `(LessonsDbContext db)` |

| Visibility | Thành viên | Vai trò |
|------------|------------|---------|
| `-` | `db` | `LessonsDbContext` |
| `-` static | `ApplyFilters` | Filter ChapterId / Status |
| `-` static | `ApplySearch` | `WhereApproximate` trên Title, Summary, Content, Note |

**Thiết kế truy vấn**

| Hành vi | Chi tiết |
|---------|----------|
| Sort | `ChapterId` → `SortOrder` → `LessonNumber` |
| List/page/search | `AsNoTracking()` |
| Delete | Hard delete |

---

### 1.7 `Data/` — EF Core infrastructure

#### `LessonsDbContext`

| Visibility | Thành viên | Kiểu |
|------------|------------|------|
| `+` | `Lessons` | `DbSet<Lesson>` |
| `#` | `OnModelCreating` | Mapping |

**Mapping**

| Cấu hình | Giá trị |
|----------|---------|
| Table | `Lessons` |
| PK | `Id` |
| Indexes | `ChapterId`; `Status`; unique `(ChapterId, LessonNumber)`; `(ChapterId, SortOrder)` |
| MaxLength | Title 200, Summary 500, Content 8000, VideoUrl/MaterialUrl 500 (non-unicode), Note 500 |
| Conversion | `Status` → `byte` |
| Column type | `CreatedAt` → `datetime2(7)` |

#### `DatabaseBootstrap`

| Visibility | Thành viên | Vai trò |
|------------|------------|---------|
| `+` static | `Database` | `ServiceDatabase.Lessons` |
| `+` static | `DatabaseName` | Default DB name |
| `+` static `*` | `AddLessonsDatabase` | Đăng ký EF |
| `+` static `*` | `InitializeLessonsDatabaseAsync` | Ensure DB lúc startup |

---

### 1.8 `Entities/` — Domain model

#### `LessonStatus` «enumeration»

| Literal | Value | Ý nghĩa |
|---------|-------|---------|
| `Draft` | 1 | Nháp |
| `Published` | 2 | Đã xuất bản |
| `Archived` | 3 | Lưu trữ |

#### `Lesson`

| Visibility | Tên | Kiểu | Ràng buộc / ghi chú |
|------------|-----|------|---------------------|
| `+` | `Id` | `Guid` | PK |
| `+` | `ChapterId` | `Guid` | FK logic → ChaptersService |
| `+` | `LessonNumber` | `int` | Unique theo ChapterId |
| `+` | `Title` | `string` | Required, ≤ 200 |
| `+` | `Summary` | `string?` | ≤ 500 |
| `+` | `Content` | `string?` | ≤ 8000 |
| `+` | `VideoUrl` | `string?` | ≤ 500, non-unicode |
| `+` | `MaterialUrl` | `string?` | ≤ 500, non-unicode |
| `+` | `DurationMinutes` | `int?` | Thời lượng ước tính |
| `+` | `SortOrder` | `int` | Thứ tự hiển thị |
| `+` | `Status` | `LessonStatus` | Default `Draft` |
| `+` | `IsPreview` | `bool` | Cho xem thử |
| `+` | `IsRequired` | `bool` | Default `true` |
| `+` | `Note` | `string?` | ≤ 500 |
| `+` | `CreatedAt` | `DateTime` | UTC; **không** có `UpdatedAt` |

---

### 1.9 `Dto/` — Data Transfer Objects

File: `Dto/LessonDtos.cs`

#### `LessonDto` «record»

| Nhóm | Thuộc tính | Nguồn |
|------|------------|-------|
| Entity | `Id`, `ChapterId`, `LessonNumber`, `Title`, `Summary`, `Content`, `VideoUrl`, `MaterialUrl`, `DurationMinutes`, `SortOrder`, `IsPreview`, `IsRequired`, `Note`, `CreatedAt` | `Lesson` |
| Enrich | `ChapterTitle`, `CourseId`, `CourseName`, `StaffId`, `StaffFullName` | `ExternalChapterDto` |
| Label | `Status` (`byte`), `StatusLabel` | enum + `LessonLabels` |

#### `CreateLessonDto` / `UpdateLessonDto` «record»

Cùng shape: `ChapterId`, `LessonNumber`, `Title`, `Summary`, `Content`, `VideoUrl`, `MaterialUrl`, `DurationMinutes`, `SortOrder?`, `Status`, `IsPreview`, `IsRequired`, `Note`.

#### `LessonLabels` «static»

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `+` static | `StatusOf(LessonStatus)` | `"Nháp"` / `"Đã xuất bản"` / `"Lưu trữ"` |
| `+` static | `IsValidStatus(byte)` | `Enum.IsDefined` |

---

### 1.10 `Messaging/` — HTTP client tới ChaptersService

File: `Messaging/ChaptersApiClient.cs`

#### `ExternalChapterDto` «record»

| Visibility | Tên | Kiểu | Vai trò |
|------------|-----|------|---------|
| `+` | `Id` | `Guid` | Chapters.Id |
| `+` | `CourseId` | `Guid` | Khóa học cha |
| `+` | `CourseName` | `string?` | Enrich |
| `+` | `StaffId` | `Guid?` | Ownership Lesson |
| `+` | `StaffFullName` | `string?` | Hiển thị |
| `+` | `ChapterNumber` | `int` | Số chương |
| `+` | `Title` | `string` | Tên chương |

#### `IChaptersApiClient` / `ChaptersApiClient`

| Visibility | Signature | Hành vi lỗi |
|------------|-----------|-------------|
| `+` | `GetByIdAsync(Guid)` | `GET api/chapters/{id}` — catch → `null` |
| `+` | `GetAllAsync()` | `GET api/chapters` — catch → `[]` |
| `+` | `GetMapAsync()` | `ToDictionary(x => x.Id)` |

**HTTP base**: `CHAPTERS_SERVICE_URL` / `ChaptersService:BaseUrl` / default `http://localhost:5018/`.  
**Auth nội bộ**: `InternalServiceKeyHandler`.

> Fail-soft: nếu Chapters lỗi lúc enrich, `StaffId` có thể null → GetById/Delete có nguy cơ **fail-open** (Controller chỉ Forbid khi `StaffId is Guid`).

---

### 1.11 `Properties/` — Launch profile

| Mục | Nội dung |
|-----|----------|
| **File** | `Properties/launchSettings.json` |
| **applicationUrl** | `http://localhost:5019` |
| **ASPNETCORE_ENVIRONMENT** | `Development` |

---

### 1.12 Ma trận lớp × thư mục

| Class / Type | Thư mục | Quan hệ then chốt |
|--------------|---------|-------------------|
| `Program` | root | wires tất cả |
| `LessonsController` | Controllers | → AppService, ChaptersClient |
| `ILessonAppService` / `LessonAppService` | Services | → Repository, ChaptersClient |
| `LessonFields` | Services (nested) | value sau validate |
| `ILessonRepository` / `LessonRepository` | Repositories | → DbContext |
| `LessonsDbContext` / `DatabaseBootstrap` | Data | → Lesson |
| `Lesson` / `LessonStatus` | Entities | domain |
| DTO / `LessonLabels` | Dto | boundary API |
| `ExternalChapterDto` / Chapters client | Messaging | ACL Chapters |
| `launchSettings.json` | Properties | port 5019 |

---

## 2. Phân tích thiết kế dữ liệu

### 2.1 Lược đồ quan hệ

```mermaid
erDiagram
    LESSONS {
        uniqueidentifier Id PK
        uniqueidentifier ChapterId
        int LessonNumber
        nvarchar_200 Title
        nvarchar_500 Summary
        nvarchar_8000 Content
        varchar_500 VideoUrl
        varchar_500 MaterialUrl
        int DurationMinutes
        int SortOrder
        tinyint Status
        bit IsPreview
        bit IsRequired
        nvarchar_500 Note
        datetime2 CreatedAt
    }

    CHAPTERS_LOGICAL {
        uniqueidentifier Id PK
        uniqueidentifier CourseId
        Guid_nullable StaffId
        string Title
        string CourseName
    }

    CHAPTERS_LOGICAL ||--o{ LESSONS : "ChapterId logic"
```

### 2.2 Index

| Index | Mục đích |
|-------|----------|
| `ChapterId` | List bài theo chương |
| `Status` | Lọc trạng thái |
| Unique `(ChapterId, LessonNumber)` | Invariant số bài trong chương |
| `(ChapterId, SortOrder)` | Tối ưu thứ tự hiển thị |

### 2.3 Nhất quán cross-service

- Xóa Chapter không tự cascade Lessons (không FK/message consumer).
- Đổi tên chương/khóa/chủ khóa phản ánh khi đọc nhờ enrich thời gian thực.
- ChaptersService tạm lỗi → validation create/update thất bại; enrich detail có thể để `StaffId` null.
- Lesson vẫn tồn tại nếu Chapter đã bị xóa → bản ghi mồ côi logic.

Khuyến nghị: ChaptersService phát `ChapterDeletedEvent`; LessonsService consume để archive/xóa bài, hoặc kiểm tra tham chiếu trước khi xóa Chapter.

---

## 3. Phân tích bảo mật và phân quyền

### 3.1 Ma trận quyền

| Hành động | Admin | Chủ khóa (Staff của Chapter) | User khác |
|-----------|-------|------------------------------|-----------|
| List/paged | Tất cả | Bài thuộc chương mình quản lý | Không nên thấy |
| Detail | Có | Có | Không |
| Create | Có | Có | Không |
| Update | Có | Chapter cũ và mới đều thuộc mình | Không |
| Delete | Có | Có | Không |
| Import/export | Có | Không | Không |

### 3.2 Cách xác định ownership

`Lesson` không lưu `StaffId`. Quyền suy ra:

```text
Lesson.ChapterId
      │
      ▼
ChaptersService.GetById
      │
      ▼
ExternalChapterDto.StaffId
      │
      ▼
User.CanManageStaff(StaffId)
```

### 3.3 Rủi ro hiện tại

1. **Fail-open ở detail/delete khi enrich thất bại**  
   Nếu ChaptersService lỗi → DTO `StaffId = null` → Controller chỉ check khi `StaffId is Guid` → có thể vượt ownership.

2. **Phân trang non-Admin không chính xác**  
   Lọc `StaffId == me` **sau** phân trang; `TotalCount = filtered.Count` trên page hiện tại.

3. **Double call ChaptersService khi create/update**  
   Controller pre-check + AppService `ValidateAsync` gọi lại.

4. **Create: `StaffId` null trên Chapter**  
   Điều kiện `chapter.StaffId is Guid staffId && !CanManageStaff` — nếu StaffId null thì **không Forbid** (fail-open ở create).

Khuyến nghị:

- Fail-closed: không enrich được Chapter → `503`/`424`, không bỏ qua check.
- Lọc theo danh sách ChapterId sở hữu **trước** phân trang.
- Gom ownership + validation vào application policy duy nhất.
- Timeout / retry / circuit breaker cho Chapters HTTP.

---

## 4. Các sơ đồ Trình tự — Sequence Diagram

### 4.1 Tạo bài học

```mermaid
sequenceDiagram
    autonumber
    actor Staff as Giảng viên / Admin
    participant GW as Gateway
    participant C as LessonsController
    participant S as LessonAppService
    participant CA as ChaptersApiClient
    participant CH as ChaptersService
    participant R as LessonRepository
    participant DB as LessonsDb

    Staff->>GW: POST /api/lessons + JWT + DTO
    GW->>C: forward
    C->>CA: GetByIdAsync(ChapterId)
    CA->>CH: GET /api/chapters/{id} + Internal Key
    alt Chapter không có
        C-->>Staff: 400
    else Chapter có
        C->>C: CanManageStaff(chapter.StaffId)
        alt Không có quyền
            C-->>Staff: 403
        else Có quyền
            C->>S: CreateAsync(dto)
            S->>CA: GetByIdAsync lần 2 (validate)
            S->>R: NumberExistsAsync(chapterId, number)
            alt Trùng/validate lỗi
                S-->>Staff: 400
            else Hợp lệ
                S->>R: AddAsync(Lesson)
                R->>DB: INSERT
                S-->>Staff: 201 LessonDto
            end
        end
    end
```

### 4.2 Cập nhật (chuyển sang chương khác)

```mermaid
sequenceDiagram
    autonumber
    actor Staff
    participant C as LessonsController
    participant S as LessonAppService
    participant CA as ChaptersApiClient
    participant R as LessonRepository

    Staff->>C: PUT /api/lessons/{id}
    C->>S: GetByIdAsync(id)
    S->>R: GetByIdAsync
    S->>CA: GetByIdAsync(chapter cũ)
    C->>C: quyền trên StaffId cũ
    C->>CA: GetByIdAsync(dto.ChapterId)
    C->>C: quyền trên StaffId mới
    C->>S: UpdateAsync(id, dto)
    S->>CA: validate chapter mới
    S->>R: NumberExistsAsync(exclude id)
    S->>R: UpdateAsync
    S-->>Staff: 200 LessonDto
```

### 4.3 Import upsert

```mermaid
sequenceDiagram
    autonumber
    actor Admin
    participant C as LessonsController
    participant S as LessonAppService
    participant R as LessonRepository

    Admin->>C: POST /import CSV/XLSX
    C->>S: ImportAsync(stream, format)
    loop từng dòng
        S->>S: require ChapterId/LessonNumber/Title
        S->>R: GetByChapterAndNumberAsync
        alt Chưa có
            S->>S: CreateAsync
        else Đã có
            S->>S: UpdateAsync
        end
    end
    S-->>Admin: ImportResult
```

### 4.4 Đọc danh sách non-Admin

```mermaid
sequenceDiagram
    autonumber
    actor Staff
    participant C as LessonsController
    participant S as LessonAppService
    participant R as LessonRepository
    participant CA as ChaptersApiClient

    Staff->>C: GET /paged?page=2
    C->>S: GetPagedAsync (chưa truyền staffId)
    S->>R: Query page 2 toàn hệ thống
    S->>CA: GetMapAsync tất cả chapters
    S-->>C: PagedResult đã enrich
    C->>C: lọc Items StaffId == me
    C-->>Staff: totalCount = số item còn lại trên page
    Note over C: Có thể sai totalPages và bỏ sót lesson ở page khác
```

---

## 5. Sơ đồ Hoạt động — Activity Diagram

### 5.1 Create / Update

```mermaid
flowchart TD
    A([Create / Update]) --> B{JWT hợp lệ?}
    B -->|Không| Z0([401])
    B -->|Có| C{Chapter tồn tại?}
    C -->|Không| Z1([400])
    C -->|Có| D{Admin hoặc CanManageStaff StaffId?}
    D -->|Không| Z2([403])
    D -->|Có| E[Validate Lesson]
    E --> F{Number unique?<br/>Title/status/duration/order/URL/text hợp lệ?}
    F -->|Không| Z1
    F -->|Có| G{Create hay Update?}
    G -->|Create| H[New Guid + CreatedAt + INSERT]
    G -->|Update| I[Gán toàn bộ field + UPDATE]
    H --> J[Map Chapter/Course/Staff + StatusLabel]
    I --> J
    J --> K([201 / 200])
```

### 5.2 Import

```mermaid
flowchart TD
    A([Admin import]) --> B{File có dữ liệu ≤ 10MB?}
    B -->|Không| Z0([400])
    B -->|Có| C[Read rows]
    C --> D{ChapterId/LessonNumber/Title hợp lệ?}
    D -->|Không| E[Thêm row error]
    D -->|Có| H{ChapterId + LessonNumber tồn tại?}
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
      Code không áp đặt:
      Content/Video bắt buộc,
      hay Chapter phải Published
      trước khi publish Lesson.
    end note
```

`LessonStatus` là trạng thái dữ liệu; mọi chuyển đổi 1↔2↔3 đều được phép qua Update.

---

## 7. Sơ đồ Triển khai — Deployment Diagram

```mermaid
flowchart TB
    subgraph Client["Client node"]
        FE[Web / SPA]
    end
    subgraph Edge["Edge node"]
        GW["Gateway YARP :5000<br/>/api/lessons/**"]
    end
    subgraph Services["Application nodes"]
        LS["LessonsService :5019"]
        CH["ChaptersService :5018"]
        CO["CoursesService :5017"]
        Auth["Auth / Users"]
    end
    subgraph Data["Data nodes"]
        LDB[("LessonsDb<br/>SQL Server")]
        CDB[("ChaptersDb")]
    end

    FE -->|JWT| GW --> LS
    LS -->|"HTTP + X-Internal-Service-Key"| CH
    CH -.->|enrich Course/Staff| CO
    LS -->|EF Core| LDB
    CH --> CDB
    GW -.-> Auth
```

| Node | Trách nhiệm |
|------|-------------|
| Gateway | Route và edge authentication |
| LessonsService `:5019` | Lesson API/business |
| ChaptersService `:5018` | Chapter existence/ownership/enrichment |
| LessonsDb | Lesson data |

Không Redis, RabbitMQ hoặc background worker.

---

## 8. Sơ đồ Thành phần — Component Diagram

```mermaid
flowchart TB
    subgraph LessonsService["«component» LessonsService"]
        API["API<br/>LessonsController"]
        APP["Application<br/>LessonAppService"]
        DAL["Persistence<br/>LessonRepository"]
        EF["Data<br/>LessonsDbContext"]
        INT["Integration<br/>ChaptersApiClient"]
        DOM["Domain<br/>Lesson + LessonStatus"]
        DTO["Contracts<br/>LessonDtos + Labels"]
    end

    Shared["Shared<br/>Auth / Pagination / Search / ImportExport"]
    Chapters[ChaptersService]
    DB[(LessonsDb)]

    API --> APP
    API --> INT
    API -.-> Shared
    APP --> DAL --> EF --> DB
    APP --> INT --> Chapters
    APP --> DOM
    APP --> DTO
    DAL --> DOM
```

---

## 9. Sơ đồ Đối tượng — Object Diagram

```mermaid
classDiagram
    direction LR

    class chapter1 {
        <<object : ExternalChapterDto>>
        Id = ch1...
        Title = "C# cơ bản"
        CourseId = c1...
        CourseName = "Lập trình C#"
        StaffId = u1...
        StaffFullName = "Nguyễn Văn A"
        ChapterNumber = 1
    }

    class lesson1 {
        <<object : Lesson>>
        Id = l1...
        ChapterId = ch1...
        LessonNumber = 1
        Title = "Biến và kiểu dữ liệu"
        DurationMinutes = 45
        SortOrder = 10
        Status = Published
        IsPreview = true
        IsRequired = true
    }

    class dto1 {
        <<object : LessonDto>>
        ChapterTitle = "C# cơ bản"
        CourseName = "Lập trình C#"
        StaffId = u1...
        StaffFullName = "Nguyễn Văn A"
        StatusLabel = "Đã xuất bản"
    }

    chapter1 ..> lesson1 : ChapterId logic
    lesson1 --> dto1 : entity fields
    chapter1 --> dto1 : enrich chapter/course/staff
```

---

## 10. Sơ đồ Use Case — Use Case Diagram

**Hệ thống:** LessonsService (quản lý bài học thuộc chương) — Port **5019**, DB **LessonsDb**, Gateway `/api/lessons`.  
**Actors chính:** Giảng viên (chủ khóa qua chương), Admin.  
**Actor phụ (supporting):** ChaptersService — validate/enrich `ChapterId` (+ `CourseId`, `StaffId`, `ChapterTitle`, `CourseName`).

### 10.1 Sơ đồ tổng quan

```mermaid
flowchart TB
    subgraph Actors["Actors"]
        Teacher(["«actor»<br/>Giảng viên"])
        Admin(["«actor»<br/>Admin"])
        Chapters(["«actor»<br/>ChaptersService"])
    end

    subgraph System["«system» LessonsService"]
        UC01(["UC-01 Xem danh sách bài học"])
        UC02(["UC-02 Xem danh sách phân trang / tìm kiếm"])
        UC03(["UC-03 Xem chi tiết theo Id"])
        UC04(["UC-04 Tạo bài học"])
        UC05(["UC-05 Cập nhật bài học"])
        UC06(["UC-06 Xóa bài học"])
        UC07(["UC-07 Export CSV/XLSX"])
        UC08(["UC-08 Tải template import"])
        UC09(["UC-09 Import upsert bài học"])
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

    UC01 -.->|«include» enrich Chapter/Course/Staff| Chapters
    UC02 -.->|«include» enrich Chapter/Course/Staff| Chapters
    UC03 -.->|«include» enrich Chapter/Course/Staff| Chapters
    UC04 -.->|«include» validate Chapter + CanManageStaff| Chapters
    UC05 -.->|«include» validate Chapter đích + ownership| Chapters
    UC06 -.->|«include» enrich StaffId ownership| Chapters
    UC09 -.->|«include» resolve ChapterId| Chapters
    UC09 -.->|«include»| UC04
    UC09 -.->|«include»| UC05
```

> Mermaid không có kiểu `usecaseDiagram` chuẩn UML; sơ đồ trên dùng flowchart với stereotype «actor» / «system» / quan hệ `include` / `extend`.

### 10.2 Sơ đồ theo gói chức năng

```mermaid
flowchart LR
    Teacher(["Giảng viên"])
    Admin(["Admin"])

    subgraph Browse["Gói: Tra cứu"]
        B1([List / paged])
        B2([Chi tiết theo Id])
        B3([Lọc chapterId / status])
        B4([Tìm kiếm q])
        B5([Enrich ChapterTitle / CourseId / CourseName])
        B6([Non-Admin: StaffId == me])
    end

    subgraph Authoring["Gói: Soạn thảo bài học"]
        A1([Tạo bài])
        A2([Sửa / chuyển chương đích])
        A3([Xóa bài])
        A4([IsPreview / IsRequired])
        A5([Unique ChapterId + LessonNumber])
        A6([Status 1–3])
    end

    subgraph AdminOps["Gói: Quản trị dữ liệu"]
        D1([Export])
        D2([Import template])
        D3([Import upsert ChapterId+LessonNumber])
        D4([Xem toàn bộ bài])
    end

    Teacher --> Browse
    Teacher --> Authoring
    Admin --> Browse
    Admin --> Authoring
    Admin --> AdminOps
```

### 10.3 Actors

| Actor | Loại | Mô tả |
|-------|------|--------|
| **Giảng viên** | Primary | JWT đã login; thao tác bài thuộc chương khóa mình quản lý (`CanManageStaff(chapter.StaffId)`); list non-Admin lọc `StaffId == me` sau enrich |
| **Admin** | Primary | Role Admin; xem mọi bài học; import/export |
| **ChaptersService** | Supporting | Validate `ChapterId`; enrich `ChapterTitle`, `CourseId`, `CourseName`, `StaffId`; dùng khi import |
| **Gateway / Auth** *(ngầm)* | Supporting | JWT edge; tiền điều kiện mọi UC API (trừ `/health`) |

### 10.4 Danh sách Use Case

| ID | Use Case | Actor chính | Include / Extend | API |
|----|----------|-------------|------------------|-----|
| UC-01 | Xem danh sách bài học | Giảng viên, Admin | include → enrich Chapters; Non-Admin `StaffId==me` | `GET /api/lessons` |
| UC-02 | Xem phân trang / tìm kiếm | Giảng viên, Admin | filter `chapterId`/`status`/`q`; cùng ownership | `GET /api/lessons/paged` |
| UC-03 | Xem chi tiết theo Id | Giảng viên, Admin | include enrich; `CanManageStaff(StaffId)` | `GET /api/lessons/{id}` |
| UC-04 | Tạo bài học | Giảng viên, Admin | validate chapter + `CanManageStaff(StaffId)` | `POST /api/lessons` |
| UC-05 | Cập nhật bài học | Giảng viên, Admin | ownership bài cũ **và** chương đích | `PUT /api/lessons/{id}` |
| UC-06 | Xóa bài học | Giảng viên, Admin | ownership `CanManageStaff(StaffId)` | `DELETE /api/lessons/{id}` |
| UC-07 | Export CSV/XLSX | Admin | — | `GET /api/lessons/export` |
| UC-08 | Tải template import | Admin | — | `GET /api/lessons/import-template` |
| UC-09 | Import upsert | Admin | upsert theo `ChapterId` + `LessonNumber`; include Create/Update | `POST /api/lessons/import` |
| UC-10 | Health check | Hệ thống / Ops | kiểm tra `LessonsDb` | `GET /health` |

### 10.5 Quan hệ Include / Extend

| Quan hệ | Từ → Đến | Ý nghĩa |
|---------|----------|---------|
| «include» | UC-01…UC-03 → Enrich Chapters | Map `ChapterId` → `ChapterTitle`, `CourseId`, `CourseName`, `StaffId` |
| «include» | UC-04 → Validate Chapter | Chapter phải tồn tại; `CanManageStaff(chapter.StaffId)` |
| «include» | UC-05 → Ownership kép | Quyền trên StaffId hiện tại **và** StaffId chương đích khi đổi `ChapterId` |
| «include» | UC-06 → Enrich StaffId | Lấy StaffId từ chapter gắn lesson trước khi kiểm ownership |
| «include» | UC-09 → Resolve/validate ChapterId | Chapters GetById / map khi import |
| «include» | UC-09 → UC-04 hoặc UC-05 | Upsert theo cặp `(ChapterId, LessonNumber)` |
| «extend» | UC-04/UC-05 ← IsPreview / Status | Bật xem thử; chuyển Status 1–3 khi ghi |

### 10.6 Ràng buộc nghiệp vụ gắn Use Case

```text
«precondition» mọi UC CRUD/đọc (trừ health)
  └─ JWT hợp lệ (Authorize)

UC-01 / UC-02 Non-Admin
  └─ sau enrich: chỉ giữ bản ghi StaffId == claim sub (me)

UC-03 / UC-05 / UC-06 Ownership
  └─ CanManageStaff(StaffId)  (Admin hoặc chủ khóa qua chapter)

UC-04 Create
  ├─ ChapterId hợp lệ (ChaptersService)
  ├─ CanManageStaff(chapter.StaffId)
  ├─ Unique (ChapterId, LessonNumber)
  ├─ Status ∈ 1–3 (Nháp / Đã xuất bản / Lưu trữ)
  └─ IsPreview / IsRequired tùy chọn

UC-05 Update
  ├─ quyền trên bài hiện tại
  ├─ nếu đổi ChapterId → validate chương đích + CanManageStaff(target.StaffId)
  └─ Unique (ChapterId, LessonNumber) trên bản ghi sau cập nhật

UC-09 Import
  ├─ Role == Admin
  └─ upsert theo ChapterId + LessonNumber

UC-07 / UC-08 / UC-09
  └─ Role == Admin
```

---

## 11. User Story Mapping

**Persona:** Giảng viên/chủ khóa học, Admin đào tạo, người dùng đã đăng nhập.

```text
EPIC: Quản lý bài học trong chương (LessonsService)
│
├─ ACTIVITY: Xây dựng nội dung chương
│   ├─ US-01  Chủ khóa tạo bài học cho chương mình quản lý.
│   ├─ US-02  Đảm bảo LessonNumber duy nhất trong từng chương.
│   ├─ US-03  Điều chỉnh SortOrder độc lập LessonNumber.
│   ├─ US-04  Gắn URL video / tài liệu / thời lượng.
│   ├─ US-05  Đánh dấu xem thử (IsPreview) và bắt buộc (IsRequired).
│   └─ US-06  Nhập tóm tắt, nội dung, ghi chú.
│
├─ ACTIVITY: Quản lý vòng đời
│   ├─ US-07  Lưu bài ở Nháp.
│   ├─ US-08  Xuất bản bài học.
│   ├─ US-09  Lưu trữ/khôi phục bài.
│   └─ US-10  Xóa bài học.
│
├─ ACTIVITY: Tra cứu
│   ├─ US-11  Xem theo chương/trạng thái.
│   ├─ US-12  Tìm kiếm title/summary/content/note.
│   ├─ US-13  Xem tên chương, khóa học, giảng viên (enrich).
│   └─ US-14  Non-Admin chỉ xem bài thuộc chương mình quản lý.
│
└─ ACTIVITY: Quản trị dữ liệu
    ├─ US-15  Admin xem toàn bộ.
    ├─ US-16  Admin import upsert theo ChapterId + LessonNumber.
    └─ US-17  Admin export/template CSV/XLSX.
```

### MoSCoW

| ID | Story | Priority | Cơ chế |
|----|-------|----------|--------|
| US-01 | Create lesson | Must | POST |
| US-02 | Unique lesson number | Must | validation + unique index |
| US-03 | Sort order | Should | SortOrder |
| US-04 | Media URLs / duration | Should | VideoUrl/MaterialUrl/Duration |
| US-05 | Preview / required | Should | IsPreview / IsRequired |
| US-06 | Nội dung | Must | Summary/Content/Note |
| US-07 | Draft | Must | Status=1 |
| US-08 | Publish | Must | Status=2 |
| US-09 | Archive | Should | Status=3 |
| US-10 | Delete | Must | hard delete |
| US-11 | Filter | Must | chapterId/status |
| US-12 | Search | Should | Approximate |
| US-13 | Enrich | Must | ChaptersApiClient |
| US-14 | Ownership | Must | CanManageStaff(StaffId) |
| US-15 | Admin view | Must | role bypass |
| US-16 | Import | Should | upsert key |
| US-17 | Export/template | Should | TabularIO |

---

## 12. Đánh giá thuộc tính chất lượng

| Thuộc tính | Hiện trạng | Đánh giá |
|------------|------------|----------|
| Modularity | Controller/App/Repo/Data/Integration tách rõ | Tốt |
| Data integrity | Unique `(ChapterId, LessonNumber)` + app validation | Tốt trong service |
| Cross-service consistency | HTTP sync, không cascade/event | Trung bình |
| Availability | Phụ thuộc trực tiếp ChaptersService | Cần cải thiện |
| Performance | List enrich bằng một GetAll chapters | Chấp nhận được quy mô nhỏ |
| Pagination ownership | Lọc sau phân trang | Không chính xác |
| Security | Ownership dựa external StaffId | Có rủi ro fail-open |
| Auditability | Chỉ CreatedAt, không UpdatedAt/actor | Thiếu |
| Scalability | Stateless app + SQL | Có thể scale ngang; Chapters calls tăng |

### Khuyến nghị thiết kế

1. Snapshot `StaffId`/`CourseId` vào Lesson hoặc API Chapters trả danh sách ChapterId theo owner để lọc trước phân trang.
2. Quyền phải **fail-closed** khi ChaptersService không khả dụng.
3. Thêm `UpdatedAt`, `CreatedBy`, `UpdatedBy`, soft delete nếu cần audit.
4. Thêm event `ChapterDeleted/OwnerChanged` để xử lý lesson mồ côi.
5. Typed HttpClient resilience: timeout, retry jitter, circuit breaker.
6. Tránh double-call Chapter bằng một authorization/application policy dùng cùng snapshot.
7. Với published lesson, cân nhắc invariant Content/Video không rỗng và Chapter phải published.
8. Import nên cache chapter map thay vì gọi validate lặp lại không cần thiết.
9. Thêm integration test cho ownership, Chapters down, concurrent duplicate number và pagination.

---

## 13. Dữ liệu

| Trường | Mô tả |
|--------|--------|
| `ChapterId` | Chương học (Chapters) |
| `LessonNumber` | Số bài trong chương (unique theo ChapterId) |
| `Title` / `Summary` / `Content` | Tiêu đề · tóm tắt · nội dung |
| `VideoUrl` / `MaterialUrl` | URL video · tài liệu |
| `DurationMinutes` / `SortOrder` | Thời lượng · thứ tự hiển thị |
| `Status` | 1 Nháp · 2 Đã xuất bản · 3 Lưu trữ |
| `IsPreview` / `IsRequired` | Xem thử · bắt buộc |
| `Note` / `CreatedAt` | Ghi chú · ngày tạo |

## 14. API

| Method | Path | Role |
|--------|------|------|
| GET | `/api/lessons` | All |
| GET | `/api/lessons/paged` | All |
| GET | `/api/lessons/{id}` | All |
| POST | `/api/lessons` | All (CanManageStaff qua Chapter) |
| PUT/DELETE | `/api/lessons/{id}` | All (CanManageStaff) |
| GET | `/api/lessons/export` | Admin |
| GET/POST | import-template / import | Admin |
| GET | `/health` | — |

## 15. Enum `LessonStatus`

| Giá trị | Nhãn |
|---------|------|
| 1 | Nháp |
| 2 | Đã xuất bản |
| 3 | Lưu trữ |

## 16. Chạy riêng

```bash
dotnet run --project backend/LessonsService
```
