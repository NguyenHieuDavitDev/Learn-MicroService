# CoursesService

Quản lý **khoá học / bồi dưỡng** gắn nhân sự. Port **5017** → **CoursesDb**. Gateway: `/api/courses`.

## Cấu trúc thư mục

```
CoursesService/
├── CoursesService.csproj
├── Program.cs
├── appsettings.json
├── README.md
├── Controllers/
│   └── CoursesController.cs        ← api/courses (+ import/export)
├── Dto/
│   └── CourseDtos.cs               ← CourseDto, Create/Update, CourseLabels
├── Entities/
│   └── Course.cs                   ← Entity + CourseType/CourseStatus enum
├── Data/
│   ├── CoursesDbContext.cs
│   └── DatabaseBootstrap.cs        ← CoursesDb, EnsureCreated
├── Repositories/
│   ├── ICourseRepository.cs
│   └── CourseRepository.cs         ← filter, search, paging
├── Services/
│   └── CourseAppService.cs         ← validate, CRUD, import/export, map DTO
├── Messaging/
│   └── UsersApiClient.cs           ← HTTP → UsersService :5005
└── Properties/
    └── launchSettings.json         ← Port 5017
```

## Luồng tổng

`Controller` → `CourseAppService` → `CourseRepository` → `CoursesDb`
Validate / enrich nhân sự: `UsersApiClient` → UsersService (`:5005`).

---

## Phân tích Class Diagram

Ký hiệu visibility: `+` public · `-` private · `#` protected · «interface» / «record» / «static» / «enum». `$` = static, `*` = extension method.

### Sơ đồ tổng quan

```mermaid
classDiagram
    direction TB

    class CoursesController {
        -ICourseAppService _courses
        +GetAll(Guid?, byte?, byte?) IActionResult
        +GetPaged(int, int, string?, Guid?, byte?, byte?) ActionResult
        +Export(string, string?, Guid?, byte?, byte?) IActionResult
        +ImportTemplate(string) IActionResult
        +Import(IFormFile, string?) ActionResult
        +GetById(Guid) IActionResult
        +Create(CreateCourseDto) IActionResult
        +Update(Guid, UpdateCourseDto) IActionResult
        +Delete(Guid) IActionResult
        -ResolveFormat(string, string?) TabularFormat$
    }

    class ICourseAppService {
        <<interface>>
        +GetAllAsync(Guid?, byte?, byte?)
        +GetPagedAsync(PagedQuery, Guid?, byte?, byte?)
        +ExportAsync(string?, TabularFormat, Guid?, byte?, byte?)
        +GetImportTemplateAsync(TabularFormat)
        +ImportAsync(Stream, TabularFormat)
        +GetByIdAsync(Guid)
        +CreateAsync(CreateCourseDto)
        +UpdateAsync(Guid, UpdateCourseDto)
        +DeleteAsync(Guid)
    }

    class CourseAppService {
        +ImportHeaders string[]$
        -ICourseRepository _courses
        -IUsersApiClient _users
        -ValidateAsync(...) CourseFields
        -MapListAsync(List~Course~) List~CourseDto~
        -MapOneAsync(Course) CourseDto
        -ToDto(Course, string?) CourseDto$
        -Trim(string?, int, out bool) string?$
    }

    class ICourseRepository {
        <<interface>>
        +GetPagedAsync(...)
        +SearchAllAsync(...)
        +GetAllAsync(Guid?, byte?, byte?)
        +GetByIdAsync(Guid)
        +AddAsync(Course)
        +UpdateAsync(Course)
        +DeleteAsync(Guid)
    }

    class CourseRepository {
        -CoursesDbContext _db
        -ApplyFilters(IQueryable, Guid?, byte?, byte?)$
        -ApplySearch(IQueryable, string?)$
    }

    class Course {
        +Guid Id
        +Guid StaffId
        +string CourseName
        +CourseType CourseType
        +string TrainingProvider
        +DateOnly StartDate
        +DateOnly? EndDate
        +int? DurationHours
        +string? Location
        +decimal? Cost
        +string? FundingSource
        +string? Result
        +CourseStatus Status
        +bool CertificateIssued
        +string? Note
        +DateTime CreatedAt
    }

    class CourseType {
        <<enumeration>>
        Professional = 1
        Management = 2
        Language = 3
        It = 4
        SoftSkill = 5
        PoliticalTheory = 6
        Other = 7
    }

    class CourseStatus {
        <<enumeration>>
        Registered = 1
        InProgress = 2
        Completed = 3
        Cancelled = 4
    }

    class CoursesDbContext {
        +DbSet~Course~ Courses
        #OnModelCreating(ModelBuilder)
    }

    class DatabaseBootstrap {
        <<static>>
        +ServiceDatabase Database$
        +string DatabaseName$
        +AddCoursesDatabase()*
        +InitializeCoursesDatabaseAsync()*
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
        +GetByIdAsync(Guid)
        +GetByUsernameAsync(string)
        +GetAllAsync()
        +GetNameMapAsync()
    }

    class ExternalUserDto {
        <<record>>
        +Guid Id
        +string Username
        +string FullName
        +string? Email
    }

    class CourseDto {
        <<record>>
        +Guid Id
        +Guid StaffId
        +string? StaffFullName
        +string CourseName
        +byte CourseType
        +string CourseTypeLabel
        +string TrainingProvider
        +DateOnly StartDate
        +DateOnly? EndDate
        +int? DurationHours
        +string? Location
        +decimal? Cost
        +string? FundingSource
        +string? Result
        +byte Status
        +string StatusLabel
        +bool CertificateIssued
        +string? Note
        +bool IsOngoing
        +DateTime CreatedAt
    }

    class CreateCourseDto {
        <<record>>
        +Guid StaffId
        +string CourseName
        +byte CourseType
        +string? TrainingProvider
        +DateOnly StartDate
        +DateOnly? EndDate
        +int? DurationHours
        +string? Location
        +decimal? Cost
        +string? FundingSource
        +string? Result
        +byte Status
        +bool CertificateIssued
        +string? Note
    }

    class UpdateCourseDto {
        <<record>>
        +Guid StaffId
        +string CourseName
        +byte CourseType
        +string? TrainingProvider
        +DateOnly StartDate
        +DateOnly? EndDate
        +int? DurationHours
        +string? Location
        +decimal? Cost
        +string? FundingSource
        +string? Result
        +byte Status
        +bool CertificateIssued
        +string? Note
    }

    class CourseLabels {
        <<static>>
        +TypeOf(CourseType) string$
        +StatusOf(CourseStatus) string$
        +IsValidType(byte) bool$
        +IsValidStatus(byte) bool$
    }

    CoursesController --> ICourseAppService : dependency
    ICourseAppService <|.. CourseAppService : realization
    CourseAppService --> ICourseRepository : uses
    CourseAppService --> IUsersApiClient : validate / enrich
    CourseAppService ..> Course : creates
    CourseAppService ..> CourseDto : maps
    CourseAppService ..> CourseLabels : labels
    CourseAppService ..> CreateCourseDto : uses
    CourseAppService ..> UpdateCourseDto : uses
    ICourseRepository <|.. CourseRepository : realization
    CourseRepository --> CoursesDbContext : uses
    CoursesDbContext "1" --> "*" Course : manages
    Course --> CourseType : typed by
    Course --> CourseStatus : status
    DatabaseBootstrap ..> CoursesDbContext : registers
    IUsersApiClient <|.. UsersApiClient : realization
    UsersApiClient ..> ExternalUserDto : deserializes
```

### Quan hệ tổng hợp

| Quan hệ UML | Từ → Đến | Ý nghĩa |
|-------------|----------|---------|
| **Dependency** | `CoursesController` → `ICourseAppService` | Presentation gọi Application |
| **Realization** | `CourseAppService` → `ICourseAppService` | Nghiệp vụ CRUD + import/export |
| **Realization** | `CourseRepository` → `ICourseRepository` | Persistence EF Core |
| **Realization** | `UsersApiClient` → `IUsersApiClient` | HTTP sang UsersService `:5005` |
| **Association** | `CourseAppService` → `IUsersApiClient` | Validate StaffId / enrich FullName / resolve Username |
| **Composition (logic)** | `CoursesDbContext` → `Course` | `DbSet<Course>` |
| **Dependency** | `Course` → `CourseType` / `CourseStatus` | Enum lưu `tinyint` |
| **Dependency** | `CourseAppService` → `CourseLabels` | Nhãn + `IsValidType` / `IsValidStatus` |
| **Extension** | `DatabaseBootstrap` | `AddCoursesDatabase` / `InitializeCoursesDatabaseAsync` |

### 1. `CoursesController` — Presentation

| Thành viên | Vai trò |
|------------|---------|
| `- _courses` | `ICourseAppService` |
| `GetAll` / `GetPaged` | Non-Admin ép `staffId = me` |
| `GetById` / `Create` / `Update` / `Delete` | `CanManageStaff(StaffId)` — Update check cả StaffId cũ & mới |
| `Export` / `ImportTemplate` / `Import` | Role Admin; import ≤ 10 MB |
| `ResolveFormat$` | `.csv` / `.xlsx` từ tên file hoặc query |

### 2. `ICourseAppService` / `CourseAppService` — Application

| Thành viên | Vai trò |
|------------|---------|
| `ImportHeaders$` | Cột tabular import/export |
| `_courses` / `_users` | Repository + Users HTTP |
| `ValidateAsync` | Staff tồn tại; Type 1–7; Status 1–4; EndDate ≥ StartDate; độ dài field |
| `ToDto$` | Map entity + labels + **IsOngoing** (computed) |
| `ImportAsync` | **Create-only** — không upsert; `updated = 0` |
| `ExportAsync` | Map StaffId → Username qua `GetAllAsync` |

### 3. `Course` / `CourseType` / `CourseStatus` — Domain

| Thành viên | Vai trò |
|------------|---------|
| `StaffId` | Logic FK → Users (không FK SQL) |
| `CourseType` | Enum 1–7 |
| `Status` | Enum 1–4; mặc định `Registered` |
| `CertificateIssued` | Cờ cấp chứng chỉ khi hoàn thành |
| `Cost` | `decimal(18,2)` |

### 4. `ICourseRepository` / `CourseRepository`

| Thành viên | Vai trò |
|------------|---------|
| `ApplyFilters$` | `staffId` / `courseType` / `status` |
| `ApplySearch$` | `WhereApproximate` trên CourseName, TrainingProvider, Location, Result |
| `GetPagedAsync` | Skip/Take + TotalCount |
| CRUD | `Add` / `Update` / hard `Delete` |

### 5. `CoursesDbContext` / `DatabaseBootstrap`

| Thành viên | Vai trò |
|------------|---------|
| `Courses` | `DbSet<Course>` → bảng `Courses` |
| Index | `StaffId`, `CourseType`, `Status`, `(StaffId, StartDate)` |
| `AddCoursesDatabase*` | Đăng ký EF → `CoursesDb` |
| `InitializeCoursesDatabaseAsync*` | `EnsureCreated` có retry |

### 6. Messaging — `IUsersApiClient` / `UsersApiClient`

| Thành viên | Vai trò |
|------------|---------|
| `GetByIdAsync` | Validate / enrich 1 user |
| `GetByUsernameAsync` | Import: tải list rồi lọc Username CI |
| `GetAllAsync` / `GetNameMapAsync` | Export + map FullName khi list |

### 7. DTO layer

| Loại | Vai trò |
|------|---------|
| `CourseDto` | Response + `StaffFullName`, labels, `IsOngoing` |
| `CreateCourseDto` / `UpdateCourseDto` | Body ghi (cùng shape field) |
| `CourseLabels` | Static helper nhãn & validate enum |
| `ExternalUserDto` | Anti-corruption từ UsersService |

### Ma trận phụ thuộc

```text
CoursesController
      └─ ICourseAppService
            ├─ ICourseRepository → CoursesDbContext → Course
            └─ IUsersApiClient → UsersService :5005
                  └─ ExternalUserDto

Course ──typed──▶ CourseType / CourseStatus
CourseAppService ──labels──▶ CourseLabels
DatabaseBootstrap ──registers──▶ CoursesDbContext
```

---

## Mô hình dữ liệu (`Courses`)

| Cột | Kiểu | Ghi chú |
|-----|------|---------|
| `Id` | `uniqueidentifier` | Khoá chính |
| `StaffId` | `uniqueidentifier` | UserId nhân viên (UserProfiles.UserId) |
| `CourseName` | `nvarchar(200)` | Tên khoá học (bắt buộc) |
| `CourseType` | `tinyint` | 1–7, xem enum bên dưới |
| `TrainingProvider` | `nvarchar(200)` | Đơn vị tổ chức / đào tạo |
| `StartDate` | `date` | Ngày bắt đầu (bắt buộc) |
| `EndDate` | `date?` | Ngày kết thúc (≥ StartDate) |
| `DurationHours` | `int?` | Thời lượng (giờ) |
| `Location` | `nvarchar(200)?` | Địa điểm |
| `Cost` | `decimal(18,2)?` | Chi phí (VND) |
| `FundingSource` | `nvarchar(150)?` | Nguồn kinh phí |
| `Result` | `nvarchar(100)?` | Kết quả (Giỏi / Khá / Đạt...) |
| `Status` | `tinyint` | 1–4, xem enum bên dưới |
| `CertificateIssued` | `bit` | Có cấp chứng chỉ khi hoàn thành |
| `Note` | `nvarchar(500)?` | Ghi chú |
| `CreatedAt` | `datetime2(7)` | Thời điểm tạo (UTC) |

### `CourseType` (byte)

| Giá trị | Nhãn |
|---------|------|
| 1 | Chuyên môn / nghiệp vụ |
| 2 | Quản lý / lãnh đạo |
| 3 | Ngoại ngữ |
| 4 | Tin học |
| 5 | Kỹ năng mềm |
| 6 | Lý luận chính trị |
| 7 | Khác |

### `CourseStatus` (byte)

| Giá trị | Nhãn |
|---------|------|
| 1 | Đã đăng ký |
| 2 | Đang học |
| 3 | Hoàn thành |
| 4 | Đã huỷ |

## API

Tất cả endpoint yêu cầu JWT (`[Authorize]`). Người dùng thường chỉ thao tác trên khoá học của chính mình; `Admin` quản lý mọi nhân viên (`CanManageStaff`).

| Method | Path | Role | Mô tả |
|--------|------|------|-------|
| GET | `/api/courses` | All | Danh sách (lọc `staffId`, `courseType`, `status`) |
| GET | `/api/courses/paged` | All | Phân trang + tìm kiếm `q` |
| GET | `/api/courses/{id}` | All | Chi tiết |
| POST | `/api/courses` | All | Tạo mới |
| PUT | `/api/courses/{id}` | All | Cập nhật |
| DELETE | `/api/courses/{id}` | All | Xoá |
| GET | `/api/courses/export?format=xlsx\|csv` | Admin | Xuất file |
| GET | `/api/courses/import-template?format=xlsx\|csv` | Admin | Tải template |
| POST | `/api/courses/import` | Admin | Nhập từ file (`file`) |
| GET | `/health` | — | Kiểm tra kết nối DB |

> Với người dùng không phải Admin, `staffId` ở `GET`/`GET paged` luôn bị ép về chính họ.

### Ví dụ tạo mới

```http
POST /api/courses
Authorization: Bearer <token>
Content-Type: application/json

{
  "staffId": "6f9619ff-8b86-d011-b42d-00cf4fc964ff",
  "courseName": "Bồi dưỡng nghiệp vụ sư phạm",
  "courseType": 1,
  "trainingProvider": "Trường ĐH Sư phạm Hà Nội",
  "startDate": "2026-03-01",
  "endDate": "2026-05-30",
  "durationHours": 120,
  "location": "Hà Nội",
  "cost": 5000000,
  "fundingSource": "Cơ quan",
  "result": "Giỏi",
  "status": 3,
  "certificateIssued": true,
  "note": null
}
```

## Import / Export

Cột file (thứ tự): `StaffUsername`, `CourseName`, `CourseType`, `TrainingProvider`, `StartDate`, `EndDate`, `DurationHours`, `Location`, `Cost`, `FundingSource`, `Result`, `Status`, `CertificateIssued`, `Note`.

- `StaffUsername`, `CourseName`, `StartDate` bắt buộc.
- Ngày định dạng `yyyy-MM-dd`; `Cost` dùng dấu chấm thập phân.
- `CertificateIssued`: `1/true/yes/x/có` = true.
- Import chỉ **tạo mới** (không cập nhật theo dòng).

---

## Sơ đồ Trình tự — Sequence Diagram

### 1. CRUD khoá học (`POST`, `PUT`, `DELETE /api/courses`)

```mermaid
sequenceDiagram
    autonumber
    actor User as Nhân viên / Admin
    participant GW as Gateway :5080
    participant C as CoursesController
    participant S as CourseAppService
    participant U as UsersApiClient
    participant R as CourseRepository
    participant DB as CoursesDb
    participant US as UsersService :5005

    User->>GW: POST/PUT/DELETE /api/courses... + JWT
    GW->>C: forward
    alt POST Create
        C->>C: CanManageStaff(dto.StaffId)?
        alt Forbid
            C-->>User: 403
        else OK
            C->>S: CreateAsync(dto)
            S->>U: GetByIdAsync(StaffId)
            U->>US: GET api/users/{id} (+ Internal Key)
            US-->>U: ExternalUserDto | null
            U-->>S: user
            alt StaffId không tồn tại / validate fail
                S-->>C: (null, error)
                C-->>User: 400 BadRequest
            else OK
                S->>S: Trim fields + CourseType 1–7 + Status 1–4
                S->>S: EndDate ≥ StartDate?
                S->>R: AddAsync(Course)
                R->>DB: INSERT
                S->>U: GetByIdAsync(StaffId) — enrich tên
                S-->>C: CourseDto (StaffFullName, labels, IsOngoing)
                C-->>User: 201 Created
            end
        end
    else PUT Update
        C->>S: GetByIdAsync(id)
        alt Không tìm thấy
            C-->>User: 404
        else Có
            C->>C: CanManageStaff(existing.StaffId) AND CanManageStaff(dto.StaffId)?
            alt Forbid
                C-->>User: 403
            else OK
                C->>S: UpdateAsync(id, dto)
                S->>U: GetByIdAsync(dto.StaffId) — validate
                alt Validate fail
                    S-->>C: (null, error)
                    C-->>User: 400 BadRequest
                else OK
                    S->>R: UpdateAsync(entity)
                    R->>DB: UPDATE
                    S-->>C: CourseDto
                    C-->>User: 200 OK
                end
            end
        end
    else DELETE Delete
        C->>S: GetByIdAsync(id)
        alt Không tìm thấy
            C-->>User: 404
        else Có
            C->>C: CanManageStaff(existing.StaffId)?
            alt Forbid
                C-->>User: 403
            else OK
                C->>S: DeleteAsync(id)
                S->>R: DeleteAsync(id)
                R->>DB: DELETE
                S-->>C: success
                C-->>User: 204 NoContent
            end
        end
    end
```

### 2. Danh sách / phân trang (`GET /api/courses`, `GET /paged`)

```mermaid
sequenceDiagram
    autonumber
    actor User as Nhân viên / Admin
    participant C as CoursesController
    participant S as CourseAppService
    participant R as CourseRepository
    participant U as UsersApiClient
    participant DB as CoursesDb
    participant US as UsersService

    User->>C: GET /api/courses?staffId&courseType&status (+ JWT)
    alt Non-Admin
        C->>C: staffId = claim sub (ép me)
    else Admin
        C->>C: giữ query staffId (null = tất cả)
    end
    C->>S: GetAllAsync(staffId, courseType, status)
    S->>R: GetAllAsync(...)
    R->>DB: SELECT + filter
    DB-->>R: List Course
    S->>U: GetNameMapAsync()
    U->>US: GET api/users
    US-->>U: users[]
    U-->>S: Dictionary StaffId→FullName
    S->>S: ToDto từng dòng (TypeLabel, StatusLabel, IsOngoing)
    S-->>C: List CourseDto
    C-->>User: 200 OK
```

### 3. Chi tiết theo Id (`GET /api/courses/{id}`)

```mermaid
sequenceDiagram
    autonumber
    actor User as Nhân viên / Admin
    participant C as CoursesController
    participant S as CourseAppService
    participant R as CourseRepository
    participant U as UsersApiClient

    User->>C: GET /api/courses/{id} + JWT
    C->>S: GetByIdAsync(id)
    S->>R: GetByIdAsync(id)
    alt Không tìm thấy
        S-->>C: (null, error)
        C-->>User: 404
    else Có
        S->>U: GetByIdAsync(StaffId)
        S-->>C: CourseDto
        C->>C: CanManageStaff(result.StaffId)?
        alt Forbid
            C-->>User: 403
        else OK
            C-->>User: 200 CourseDto
        end
    end
```

### 4. Import tạo mới — Admin (`POST /api/courses/import`)

```mermaid
sequenceDiagram
    autonumber
    actor Admin
    participant C as CoursesController
    participant S as CourseAppService
    participant U as UsersApiClient
    participant R as CourseRepository
    participant US as UsersService

    Admin->>C: POST /import multipart file (+ JWT Admin)
    Note over C: RequestSizeLimit 10 MB
    C->>S: ImportAsync(stream, format)
    loop Mỗi dòng (row ≥ 2)
        S->>S: Parse StaffUsername, CourseName, StartDate (bắt buộc)
        alt Thiếu / ngày sai
            S->>S: errors.Add(ImportRowError)
        else OK
            S->>U: GetByUsernameAsync(StaffUsername)
            U->>US: GET api/users → lọc Username
            alt User null
                S->>S: errors.Add không tìm thấy NV
            else OK
                S->>S: CreateAsync(...) — create-only
                Note over S: Không lookup Course cũ / không Update
                alt Create error
                    S->>S: errors.Add
                else OK
                    S->>S: created++
                end
            end
        end
    end
    S-->>C: ImportResult(created, updated=0, skipped, errors)
    C-->>Admin: 200 OK
```

### 5. Export — Admin (`GET /api/courses/export`)

```mermaid
sequenceDiagram
    autonumber
    actor Admin
    participant C as CoursesController
    participant S as CourseAppService
    participant R as CourseRepository
    participant U as UsersApiClient

    Admin->>C: GET /export?format=xlsx&q&staffId&courseType&status
    C->>S: ExportAsync(...)
    S->>R: SearchAllAsync(...)
    S->>U: GetAllAsync()
    S->>S: Map StaffId → Username + tabular rows
    S-->>C: byte[]
    C-->>Admin: File download (courses.xlsx|csv)
```

### Ghi chú trình tự

| Điểm | Chi tiết |
|------|----------|
| Auth | Gateway forward JWT; Controller `[Authorize]`; ownership `CanManageStaff` |
| Users | Mọi validate/enrich qua `UsersApiClient` + `X-Internal-Service-Key` |
| Import | **Create-only** — `ImportResult.updated` luôn 0 |
| IsOngoing | Tính lúc map DTO (không lưu DB): InProgress hoặc đang trong khoảng ngày |
| Chapters | ChaptersService gọi Courses riêng (ngoài sơ đồ này) khi tạo/sửa chương |

---

## Sơ đồ Use Case — Use Case Diagram

**Hệ thống:** CoursesService (khoá học / bồi dưỡng gắn nhân sự)  
**Actors chính:** Nhân viên (self), Admin.  
**Actors phụ (supporting):** UsersService.  
**Port:** 5017 → **CoursesDb** · Gateway `/api/courses`.

### 1. Sơ đồ tổng quan

```mermaid
flowchart TB
    subgraph Actors["Actors"]
        Staff(["«actor»<br/>Nhân viên"])
        Admin(["«actor»<br/>Admin"])
        Users(["«actor»<br/>UsersService"])
    end

    subgraph System["«system» CoursesService"]
        UC01(["UC-01 Xem danh sách khoá học"])
        UC02(["UC-02 Xem phân trang / lọc / tìm kiếm"])
        UC03(["UC-03 Xem chi tiết theo Id"])
        UC04(["UC-04 Tạo khoá học"])
        UC05(["UC-05 Cập nhật khoá học"])
        UC06(["UC-06 Xóa khoá học"])
        UC07(["UC-07 Export CSV/XLSX"])
        UC08(["UC-08 Tải template import"])
        UC09(["UC-09 Import tạo mới khoá học"])
        UC10(["UC-10 Kiểm tra sức khỏe dịch vụ"])
    end

    Staff --> UC01
    Staff --> UC02
    Staff --> UC03
    Staff --> UC04
    Staff --> UC05
    Staff --> UC06

    Admin --> UC01
    Admin --> UC02
    Admin --> UC03
    Admin --> UC04
    Admin --> UC05
    Admin --> UC06
    Admin --> UC07
    Admin --> UC08
    Admin --> UC09

    UC01 -.->|«include» enrich StaffFullName| Users
    UC02 -.->|«include» enrich StaffFullName| Users
    UC03 -.->|«include» enrich StaffFullName| Users
    UC04 -.->|«include» validate StaffId| Users
    UC05 -.->|«include» validate StaffId| Users
    UC07 -.->|«include» map StaffId→Username| Users
    UC09 -.->|«include» resolve StaffUsername| Users
    UC09 -.->|«include»| UC04
```

> Mermaid không có kiểu `usecaseDiagram` chuẩn UML; sơ đồ trên dùng flowchart với stereotype «actor» / «system» / quan hệ `include` / `extend`.

### 2. Sơ đồ theo gói chức năng

```mermaid
flowchart LR
    Staff(["Nhân viên"])
    Admin(["Admin"])

    subgraph SelfPkg["Gói: Self / khoá học của tôi"]
        S1([List / paged ép staffId=me])
        S2([Chi tiết CanManageStaff])
        S3([Tạo / sửa / xóa của tôi])
    end

    subgraph AdminPkg["Gói: Quản trị"]
        A1([Xem / lọc mọi nhân viên])
        A2([CRUD hộ])
        A3([Import create-only / Export])
    end

    subgraph Domain["Gói: Nghiệp vụ"]
        D1([CourseType 1–7])
        D2([Status 1–4])
        D3([IsOngoing computed])
        D4([CertificateIssued])
    end

    Staff --> SelfPkg
    Admin --> SelfPkg
    Admin --> AdminPkg
    SelfPkg --> Domain
    AdminPkg --> Domain
```

### 3. Actors

| Actor | Loại | Mô tả |
|-------|------|--------|
| **Nhân viên** | Primary | JWT đã login; chỉ thao tác khoá học `StaffId == sub` (`CanManageStaff`); list/paged ép `staffId=me` |
| **Admin** | Primary | Role `Admin`; xem mọi khoá học; CRUD hộ; import/export |
| **UsersService** | Supporting | Validate `StaffId`; enrich tên; resolve `StaffUsername` khi import |
| **Gateway / Auth** *(ngầm)* | Supporting | JWT edge; tiền điều kiện mọi UC API (trừ `/health`) |

> **ChaptersService** đọc Courses khi quản lý chương — consumer nằm ngoài biên CoursesService (gọi HTTP tới `:5017`).

### 4. Danh sách Use Case

| ID | Use Case | Actor chính | Include / Extend | API |
|----|----------|-------------|------------------|-----|
| UC-01 | Xem danh sách khoá học | Nhân viên, Admin | Non-Admin ép `staffId=me`; filter type/status; enrich tên | `GET /api/courses` |
| UC-02 | Xem phân trang / lọc / tìm | Nhân viên, Admin | `q` + type/status; Non-Admin ép `staffId=me` | `GET /api/courses/paged` |
| UC-03 | Xem chi tiết theo Id | Chủ / Admin | `CanManageStaff(StaffId)` | `GET /api/courses/{id}` |
| UC-04 | Tạo khoá học | Nhân viên, Admin | validate Users + Type/Status/dates | `POST /api/courses` |
| UC-05 | Cập nhật khoá học | Chủ / Admin | `CanManageStaff` StaffId cũ & mới | `PUT /api/courses/{id}` |
| UC-06 | Xóa khoá học | Chủ / Admin | hard delete | `DELETE /api/courses/{id}` |
| UC-07 | Export CSV/XLSX | Admin | map StaffId → Username | `GET /api/courses/export` |
| UC-08 | Tải template import | Admin | headers `ImportHeaders` | `GET /api/courses/import-template` |
| UC-09 | Import tạo mới | Admin | **create-only** (không upsert); resolve StaffUsername | `POST /api/courses/import` |
| UC-10 | Health check | Hệ thống / Ops | kiểm tra `CoursesDb` | `GET /health` |

### 5. Quan hệ Include / Extend

| Quan hệ | Từ → Đến | Ý nghĩa |
|---------|----------|---------|
| «include» | UC-01…UC-03 → Enrich StaffFullName | Users `GetNameMap` / `GetById` |
| «include» | UC-04, UC-05 → Validate StaffId | Users phải tồn tại |
| «include» | UC-04, UC-05 → Validate domain | CourseType 1–7; Status 1–4; EndDate ≥ StartDate |
| «include» | UC-09 → UC-04 | Mỗi dòng import gọi CreateAsync |
| «include» | UC-09 → Resolve StaffUsername | Users GetByUsername → StaffId |
| «extend» | UC-01/UC-02 ← filter type/status | Query optional `courseType`, `status` |

### 6. Ràng buộc nghiệp vụ gắn Use Case

```text
«precondition» mọi UC API (trừ /health)
  └─ JWT hợp lệ HOẶC X-Internal-Service-Key (→ role Admin)

UC-01 / UC-02 Non-Admin
  └─ ép staffId = claim sub

UC-03 / UC-04 / UC-05 / UC-06 Ownership
  └─ CanManageStaff(StaffId)  (Admin hoặc self)
     UC-05: check cả StaffId cũ và mới

UC-04 / UC-05 Create-Update
  ├─ CourseName 1–200; TrainingProvider ≤ 200
  ├─ CourseType ∈ 1..7; Status ∈ 1..4
  ├─ EndDate (nếu có) ≥ StartDate
  ├─ DurationHours ∈ [0, 100000]; Cost ≥ 0
  ├─ Location ≤ 200; FundingSource ≤ 150; Result ≤ 100; Note ≤ 500
  └─ StaffId tồn tại trên UsersService

DTO computed
  └─ IsOngoing = InProgress HOẶC (không Cancelled/Completed
       và StartDate ≤ today và EndDate null hoặc ≥ today)

UC-07 / UC-08 / UC-09
  └─ Role Admin; import max 10 MB; .csv / .xlsx
     Import: StaffUsername + CourseName + StartDate bắt buộc
     Import: chỉ tạo mới (updated = 0) — không upsert
```

### 7. User Story Mapping (tóm tắt)

**Persona:** Nhân viên, Admin HR, Frontend hồ sơ đào tạo.

```text
EPIC: Khoá học / bồi dưỡng nhân sự (CoursesService)
│
├─ ACTIVITY: Self-service
│   ├─ US-01  Xem list/paged khoá học của tôi.
│   ├─ US-02  Tạo / sửa / xóa khoá học gắn StaffId = tôi.
│   └─ US-03  Theo dõi trạng thái Registered → InProgress → Completed.
│
├─ ACTIVITY: Quản trị
│   ├─ US-04  Admin xem/lọc mọi nhân viên (type/status).
│   ├─ US-05  Admin CRUD hộ + export.
│   └─ US-06  Admin import create-only theo StaffUsername.
│
└─ ACTIVITY: Toàn vẹn
    ├─ US-07  StaffId phải tồn tại; Type/Status hợp lệ.
    └─ US-08  Non-owner → 403 Forbid.
```

| ID | Story | Priority | Endpoint |
|----|-------|----------|----------|
| US-01 | List/paged self | Must | `GET /`, `GET /paged` |
| US-02 | CRUD self | Must | `POST/PUT/DELETE` |
| US-03 | Status lifecycle | Should | Status 1–4 + IsOngoing |
| US-04 | Admin filter | Must | Admin `staffId` query |
| US-05 | Export | Should | `GET /export` |
| US-06 | Import create-only | Should | `POST /import` |
| US-07 | Validate | Must | `ValidateAsync` |
| US-08 | Ownership | Must | `CanManageStaff` |

---

## Biến môi trường

| Key | Mặc định |
|-----|----------|
| `COURSES_DATABASE` | `CoursesDb` |
| `COURSES_SERVICE_URL` | `http://localhost:5017/` |
| `USERS_SERVICE_URL` | `http://localhost:5005/` |
| `INTERNAL_SERVICE_KEY` | dùng khi gọi nội bộ UsersService |

## Chạy riêng

```bash
dotnet run --project backend/CoursesService
```
