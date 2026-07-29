# UserProfilesService

Hồ sơ nhân sự + CV JSON + avatar. Port **5007** → **UserProfilesDb**. Gateway: `/api/userprofiles`, static `/uploads/avatars`.

## Cấu trúc thư mục

```
UserProfilesService/
├── UserProfilesService.csproj
├── Program.cs
├── appsettings.json
├── README.md
├── Controllers/
│   └── UserProfilesController.cs   ← api/userprofiles (+ me, avatar, cv, ensure)
├── Dto/
│   └── UserProfileDtos.cs          ← ProfileDto, Upsert, CV, Ensure/SyncBasic
├── Entities/
│   └── UserProfile.cs              ← hồ sơ + Gender/MaritalStatus + CV JSON
├── Data/
│   ├── UserProfilesDbContext.cs
│   └── DatabaseBootstrap.cs        ← UserProfilesDb + patch CV columns
├── Repositories/
│   └── UserProfileRepository.cs    ← by UserId, unique CCCD, search
├── Services/
│   ├── UserProfileAppService.cs    ← upsert, CV, avatar, ensure/sync
│   └── AvatarStorageService.cs     ← lưu file ≤ 2 MB
├── Messaging/
│   └── UsersApiClient.cs           ← HTTP → UsersService :5005
├── wwwroot/uploads/avatars/        ← runtime (hoặc AVATAR_STORAGE_PATH)
└── Properties/
    └── launchSettings.json         ← Port 5007
```

## Luồng tổng

`Controller` → `UserProfileAppService` / `AvatarStorageService` → Repository → DB + filesystem  
UsersService gọi `ensure` / `sync-basic` khi tạo/sửa tài khoản; upsert hồ sơ gọi ngược `PATCH …/display`.

---

## Phân tích Class Diagram

Ký hiệu visibility: `+` public · `-` private · `#` protected · «interface» / «record» / «static». `$` = static, `*` = extension method.

### Sơ đồ tổng quan

```mermaid
classDiagram
    direction TB

    class UserProfilesController {
        -IUserProfileAppService _profiles
        +GetAll() IActionResult
        +GetPaged(int, int, string?) ActionResult
        +Export(string, string?) IActionResult
        +ImportTemplate(string) IActionResult
        +Import(IFormFile, string?) ActionResult
        +GetById(Guid) IActionResult
        +GetByUserId(Guid) IActionResult
        +GetMine() IActionResult
        +UpsertByUserId(Guid, UpsertUserProfileDto) IActionResult
        +UpsertMine(UpsertUserProfileDto) IActionResult
        +UploadMyAvatar(IFormFile) IActionResult
        +UploadAvatar(Guid, IFormFile) IActionResult
        +RemoveMyAvatar() IActionResult
        +RemoveAvatar(Guid) IActionResult
        +UpdateCv(Guid, UpdateCvDto) IActionResult
        +Ensure(EnsureProfileDto) IActionResult
        +SyncBasic(SyncBasicProfileDto) IActionResult
        -UploadAvatarInternalAsync(Guid?, IFormFile?, bool)
        -RemoveAvatarInternalAsync(Guid?)
        -GetUserId() Guid?
        -ResolveFormat(string, string?) TabularFormat$
    }

    class IUserProfileAppService {
        <<interface>>
        +GetAllAsync()
        +GetPagedAsync(PagedQuery)
        +ExportAsync(string?, TabularFormat)
        +GetImportTemplateAsync(TabularFormat)
        +ImportAsync(Stream, TabularFormat)
        +GetByIdAsync(Guid)
        +GetByUserIdAsync(Guid)
        +UpsertByUserIdAsync(Guid, UpsertUserProfileDto)
        +UpdateCvAsync(Guid, string?, string?)
        +UploadAvatarAsync(Guid, IFormFile)
        +RemoveAvatarAsync(Guid)
        +EnsureProfileAsync(Guid, string, string?)
        +SyncBasicAsync(Guid, string, string?)
    }

    class UserProfileAppService {
        +ImportHeaders string[]$
        -IUserProfileRepository _profiles
        -IUsersApiClient _users
        -IAvatarStorageService _avatars
        -Apply(UserProfile, UpsertUserProfileDto, ...)$
        -NormalizeOptional(string?, int) string?$
        -MapAsync(UserProfile, string?)
        -GenderLabel(byte) string$
        -ParseGender(string?) byte?$
        -MaritalStatusLabel(byte) string$
        -ParseMaritalStatus(string?) byte?$
    }

    class IUserProfileRepository {
        <<interface>>
        +GetPagedAsync(int, int, string?)
        +SearchAllAsync(string?)
        +GetAllAsync()
        +GetByIdAsync(Guid)
        +GetByUserIdAsync(Guid)
        +IdentityNumberExistsAsync(string, Guid?)
        +AddAsync(UserProfile)
        +UpdateAsync(UserProfile)
    }

    class UserProfileRepository {
        -UserProfilesDbContext _db
        -ApplySearch(IQueryable, string?)$
    }

    class IAvatarStorageService {
        <<interface>>
        +string AvatarsDirectory
        +SaveAsync(Guid, IFormFile, CancellationToken)
        +TryDeleteByUrl(string?)
    }

    class AvatarStorageService {
        +MaxBytes long$
        +PublicPrefix string$
        -AllowedContentTypes HashSet~string~$
        -ExtByContentType Dictionary~string,string~$
        +string AvatarsDirectory
        +SaveAsync(Guid, IFormFile, CancellationToken)
        +TryDeleteByUrl(string?)
    }

    class IUsersApiClient {
        <<interface>>
        +GetByIdAsync(Guid)
        +GetByUsernameAsync(string)
        +GetAllAsync()
        +SyncDisplayAsync(Guid, string, string?)
    }

    class UsersApiClient {
        -HttpClient _http
    }

    class ExternalUserDto {
        <<record>>
        +Guid Id
        +string Username
        +string Email
        +string FullName
    }

    class SyncUserDisplayDto {
        <<record>>
        +string? FullName
        +string? Email
    }

    class UserProfile {
        +Guid Id
        +Guid UserId
        +string FullName
        +DateOnly? DateOfBirth
        +byte Gender
        +string? IdentityNumber
        +DateOnly? IdentityIssuedDate
        +string? IdentityIssuedPlace
        +string? PhoneNumber
        +string? Email
        +string? Address
        +string? ProvinceCode
        +string? WardCode
        +string? Nationality
        +string? Ethnicity
        +string? Religion
        +byte MaritalStatus
        +string? AvatarUrl
        +string? CvLayoutJson
        +string? CvContentJson
        +DateTime CreatedAt
        +DateTime? UpdatedAt
    }

    class Genders {
        <<static>>
        +Unknown byte$
        +Male byte$
        +Female byte$
        +Other byte$
    }

    class MaritalStatuses {
        <<static>>
        +Unknown byte$
        +Single byte$
        +Married byte$
        +Divorced byte$
        +Widowed byte$
    }

    class UserProfilesDbContext {
        +DbSet~UserProfile~ UserProfiles
        #OnModelCreating(ModelBuilder)
    }

    class DatabaseBootstrap {
        <<static>>
        +ServiceDatabase Database$
        +string DatabaseName$
        +AddUserProfilesDatabase()* 
        +InitializeUserProfilesDatabaseAsync()*
    }

    class UserProfileDto {
        <<record>>
        +Guid Id
        +Guid UserId
        +string? Username
        +string FullName
        +string? AvatarUrl
        +string? CvLayoutJson
        +string? CvContentJson
    }

    class UpsertUserProfileDto {
        <<record>>
        +string FullName
        +byte? Gender
        +string? IdentityNumber
        +byte? MaritalStatus
        +string? AvatarUrl
        +string? CvLayoutJson
        +string? CvContentJson
    }

    class UpdateCvDto {
        <<record>>
        +string? CvLayoutJson
        +string? CvContentJson
    }

    class EnsureProfileDto {
        <<record>>
        +Guid UserId
        +string FullName
        +string? Email
    }

    class SyncBasicProfileDto {
        <<record>>
        +Guid UserId
        +string FullName
        +string? Email
    }

    UserProfilesController --> IUserProfileAppService : dependency
    IUserProfileAppService <|.. UserProfileAppService : realization
    UserProfileAppService --> IUserProfileRepository : persists
    UserProfileAppService --> IUsersApiClient : validates / syncs
    UserProfileAppService --> IAvatarStorageService : stores files
    UserProfileAppService ..> UserProfile : creates / updates
    UserProfileAppService ..> UserProfileDto : maps
    IUserProfileRepository <|.. UserProfileRepository : realization
    UserProfileRepository --> UserProfilesDbContext : uses
    UserProfilesDbContext "1" --> "*" UserProfile : manages
    IAvatarStorageService <|.. AvatarStorageService : realization
    IUsersApiClient <|.. UsersApiClient : realization
    UsersApiClient ..> ExternalUserDto : deserializes
    UsersApiClient ..> SyncUserDisplayDto : sends
    UserProfile ..> Genders : value constants
    UserProfile ..> MaritalStatuses : value constants
    DatabaseBootstrap ..> UserProfilesDbContext : configures / patches
    UserProfilesController ..> UpsertUserProfileDto : receives
    UserProfilesController ..> UpdateCvDto : receives
```

### Quan hệ tổng hợp

| Quan hệ | Từ → Đến | Ý nghĩa |
|---------|----------|---------|
| **Dependency** | `UserProfilesController` → `IUserProfileAppService` | Điều phối route Admin, self, avatar, CV và internal sync |
| **Realization** | `UserProfileAppService` → `IUserProfileAppService` | Nghiệp vụ hồ sơ |
| **Realization** | `UserProfileRepository` → `IUserProfileRepository` | SQL persistence |
| **Realization** | `AvatarStorageService` → `IAvatarStorageService` | Lưu/xóa ảnh trên filesystem |
| **Realization** | `UsersApiClient` → `IUsersApiClient` | HTTP nội bộ tới UsersService |
| **Association (EF)** | `UserProfilesDbContext` → `UserProfile` | Một context quản lý bảng hồ sơ |
| **Dependency logic** | `UserProfile.UserId` → UsersService | Unique logic, không FK SQL |
| **Dependency hai chiều** | Users → `ensure/sync-basic`; Profiles → `PATCH display` | Đồng bộ thông tin cơ bản có kiểm soát để tránh vòng lặp |
| **Dependency file** | `UserProfile.AvatarUrl` → file avatar | DB giữ URL; nội dung nằm ngoài transaction SQL |
| **Uses (Shared)** | Controller → `AppRoles` | Admin, self hoặc Internal Key tùy route |
| **Uses (Shared)** | AppService/Repository → ImportExport, Pagination, Search | Import, export, phân trang, tìm kiếm |

---

### 1. `UserProfilesController` — Presentation

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `UserProfilesController` |
| **Namespace** | `UserProfilesService.Controllers` |
| **Kế thừa / stereotype** | `ControllerBase`; `[ApiController]`, `[Route("api/userprofiles")]`, `[Authorize]` |

**Thuộc tính**

| Visibility | Tên | Kiểu |
|------------|-----|------|
| `-` private readonly | `_profiles` | `IUserProfileAppService` |

**Nhóm phương thức**

| Visibility | Nhóm | Quyền / vai trò |
|------------|------|-----------------|
| `+` | `GetAll`, `GetPaged`, `GetById`, import/export | Admin |
| `+` | `GetMine`, `UpsertMine`, avatar `me` | Chủ JWT |
| `+` | `GetByUserId`, `UpsertByUserId`, avatar/CV by-user | Admin hoặc self |
| `+` | `Ensure`, `SyncBasic` | Admin; UsersService gọi bằng Internal Key |
| `-` | `UploadAvatarInternalAsync`, `RemoveAvatarInternalAsync` | Gom kiểm tra self/Admin và validate file |
| `-` | `GetUserId()` | Đọc `NameIdentifier` hoặc `sub` |
| `-` static | `ResolveFormat` | CSV/XLSX |

---

### 2. `IUserProfileAppService` / `UserProfileAppService` — Application

**Thuộc tính**

| Visibility | Tên | Kiểu | Vai trò |
|------------|-----|------|---------|
| `+` static readonly | `ImportHeaders` | `string[]` | 12 cột hồ sơ |
| `-` | `_profiles` | `IUserProfileRepository` | SQL |
| `-` | `_users` | `IUsersApiClient` | Validate/enrich/sync display |
| `-` | `_avatars` | `IAvatarStorageService` | Filesystem |

**Phương thức public**

| Signature | Vai trò |
|-----------|---------|
| `GetAllAsync` / `GetPagedAsync` | Đọc SQL rồi enrich Username |
| `GetByUserIdAsync` | Nếu thiếu profile nhưng user tồn tại thì tự `EnsureProfileAsync` |
| `UpsertByUserIdAsync` | Validate user, FullName, CCCD unique; insert/update; sync display sang Users |
| `UpdateCvAsync` | Partial update JSON; giới hạn 500/4000 |
| `UploadAvatarAsync` / `RemoveAvatarAsync` | Đồng bộ file và `AvatarUrl` |
| `EnsureProfileAsync` | Tạo tối thiểu, idempotent |
| `SyncBasicAsync` | Cập nhật FullName/Email, không gọi ngược Users |
| `ImportAsync` / `ExportAsync` | Resolve Username và upsert theo UserId |

**Phương thức private**

| Signature | Vai trò |
|-----------|---------|
| `Apply(...)` | Gán toàn bộ field hồ sơ |
| `NormalizeOptional(value, maxLen)` | Trim; field quá dài bị **cắt** tới max, không trả lỗi |
| `MapAsync` | Enrich Username |
| `ParseGender` / `ParseMaritalStatus` | Nhận nhãn Việt/Anh hoặc số |
| `GenderLabel` / `MaritalStatusLabel` | Xuất nhãn tiếng Anh |

Lưu ý: `UpdateCvAsync` từ chối JSON quá dài, nhưng CV đi qua `UpsertByUserIdAsync` dùng `NormalizeOptional` nên bị cắt chuỗi.

---

### 3. `UserProfile`, `Genders`, `MaritalStatuses` — Domain

`UserProfile` là aggregate phẳng, không có navigation SQL sang Users.

| Nhóm thuộc tính | Trường |
|-----------------|--------|
| Định danh | `Id`, `UserId` (unique logic) |
| Cá nhân | `FullName`, `DateOfBirth`, `Gender`, `MaritalStatus` |
| Giấy tờ | `IdentityNumber` (unique filtered), `IdentityIssuedDate`, `IdentityIssuedPlace` |
| Liên hệ | `PhoneNumber`, `Email`, `Address`, `ProvinceCode`, `WardCode` |
| Nền tảng | `Nationality`, `Ethnicity`, `Religion` |
| Media/CV | `AvatarUrl`, `CvLayoutJson`, `CvContentJson` |
| Audit | `CreatedAt`, `UpdatedAt` |

| Static class | Giá trị |
|--------------|---------|
| `Genders` | Unknown=0, Male=1, Female=2, Other=3 |
| `MaritalStatuses` | Unknown=0, Single=1, Married=2, Divorced=3, Widowed=4 |

Hai nhóm giá trị là constant class, không phải C# enum; code hiện không chặn byte ngoài miền khi upsert trực tiếp.

---

### 4. `IUserProfileRepository` / `UserProfileRepository`

| Visibility | Thành viên | Cơ chế |
|------------|------------|--------|
| `-` | `_db : UserProfilesDbContext` | EF Core |
| `+` | `GetAll`, `GetPaged`, `SearchAll` | `OrderBy FullName`; Approximate FullName/Email/Phone/CCCD/Address |
| `+` | `GetById`, `GetByUserId` | Lookup profile hoặc user logic |
| `+` | `IdentityNumberExistsAsync` | Unique CCCD, exclude profile hiện tại |
| `+` | `AddAsync`, `UpdateAsync` | Insert/update; repository đặt `UpdatedAt` |
| `-` static | `ApplySearch` | Shared approximate search |

Không có Delete profile endpoint/repository.

---

### 5. `IAvatarStorageService` / `AvatarStorageService`

| Visibility | Thành viên | Vai trò |
|------------|------------|---------|
| `+` const | `MaxBytes` | 2 MB |
| `+` const | `PublicPrefix` | `/uploads/avatars` |
| `-` static readonly | `AllowedContentTypes` | JPEG/JPG/PNG/WebP/GIF |
| `-` static readonly | `ExtByContentType` | MIME → extension |
| `+` | `AvatarsDirectory` | Env override hoặc `wwwroot/uploads/avatars` |
| `+` | `SaveAsync` | Xóa file cũ cùng user prefix, ghi file mới, thêm query version |
| `+` | `TryDeleteByUrl` | Chỉ xóa URL đúng prefix; chặn tên chứa `..` |

Tên file cố định `{userId:N}.{ext}`. File và DB không dùng transaction chung: lỗi DB sau khi lưu file hoặc lỗi xóa file có thể để trạng thái lệch.

---

### 6. `IUsersApiClient` / `UsersApiClient`

| Method | HTTP / vai trò |
|--------|----------------|
| `GetByIdAsync` | `GET api/users/{id}` |
| `GetAllAsync` | `GET api/users`; lỗi → `[]` |
| `GetByUsernameAsync` | Tải list rồi lọc ignore-case |
| `SyncDisplayAsync` | `PATCH api/users/{id}/display` với FullName/Email |

`ExternalUserDto` dùng để validate và enrich; `SyncUserDisplayDto` là payload đồng bộ ngược.

---

### 7. `UserProfilesDbContext` / `DatabaseBootstrap`

| Class | Members / cấu hình |
|-------|--------------------|
| `UserProfilesDbContext` | Unique `UserId`; unique filtered `IdentityNumber`; index Email; max length theo field |
| `DatabaseBootstrap` | `ServiceDatabase.UserProfiles`; EnsureCreated; patch `CvLayoutJson` và `CvContentJson` cho DB legacy |

---

### 8. DTO layer

| DTO | Vai trò |
|-----|---------|
| `UserProfileDto` | Entity đầy đủ + Username enrich |
| `UpsertUserProfileDto` | Full profile; CV field null = không đổi |
| `UpdateCvDto` | Partial riêng cho hai JSON CV |
| `EnsureProfileDto` | UserId, FullName, Email từ Users create/seed |
| `SyncBasicProfileDto` | UserId, FullName, Email từ Users update |

---

### Ma trận phụ thuộc

```text
UserProfilesController
        │
        ▼
IUserProfileAppService ◁·· UserProfileAppService
                              │
        ┌─────────────────────┼──────────────────────┐
        ▼                     ▼                      ▼
IUserProfileRepository  IUsersApiClient      IAvatarStorageService
        │                     │                      │
        ▼                     ▼                      ▼
UserProfileRepository   UsersApiClient       AvatarStorageService
        │                → Users :5005        → filesystem/static files
        ▼
UserProfilesDbContext ──▶ UserProfile
        ▲
DatabaseBootstrap

UsersService ──ensure/sync-basic──▶ Profiles
Profiles ──PATCH display──────────▶ UsersService
```

---

## Các sơ đồ phân tích (UML & User Story)

### 1. Sơ đồ Trình tự — Sequence Diagram

#### 1.1 Self upsert hồ sơ và đồng bộ Users

```mermaid
sequenceDiagram
    autonumber
    actor User
    participant GW as Gateway :5000
    participant C as UserProfilesController
    participant S as UserProfileAppService
    participant U as UsersApiClient
    participant US as UsersService :5005
    participant R as UserProfileRepository
    participant DB as UserProfilesDb

    User->>GW: PUT /api/userprofiles/me + JWT + DTO
    GW->>C: forward
    C->>C: GetUserId()
    C->>S: UpsertByUserIdAsync(sub, dto)
    S->>U: GetByIdAsync(userId)
    U->>US: GET api/users/{id} + Internal Key
    alt User không tồn tại
        S-->>User: 400
    else User tồn tại
        S->>R: IdentityNumberExistsAsync
        alt CCCD trùng
            S-->>User: 400
        else Hợp lệ
            S->>R: GetByUserIdAsync
            alt Chưa có profile
                S->>R: AddAsync(new UserProfile)
            else Đã có
                S->>R: UpdateAsync(profile)
            end
            S->>U: SyncDisplayAsync(FullName, Email)
            U->>US: PATCH api/users/{id}/display
            S-->>User: 200 UserProfileDto
        end
    end
```

#### 1.2 UsersService ensure / sync-basic

```mermaid
sequenceDiagram
    autonumber
    participant Users as UsersService
    participant C as UserProfilesController
    participant S as UserProfileAppService
    participant R as UserProfileRepository

    Users->>C: POST /ensure + Internal Key
    C->>S: EnsureProfileAsync
    S->>R: GetByUserIdAsync
    alt Đã có
        S-->>Users: 200 no-op
    else Chưa có
        S->>R: AddAsync(profile tối thiểu, Nationality=Việt Nam)
        S-->>Users: 200
    end

    Users->>C: POST /sync-basic + Internal Key
    C->>S: SyncBasicAsync
    Note over S: Cập nhật trực tiếp, không PATCH ngược Users
```

#### 1.3 Upload avatar

```mermaid
sequenceDiagram
    autonumber
    actor User
    participant C as UserProfilesController
    participant S as UserProfileAppService
    participant A as AvatarStorageService
    participant FS as Filesystem
    participant R as UserProfileRepository

    User->>C: POST /me/avatar multipart
    C->>C: self/Admin + file không rỗng
    C->>S: UploadAvatarAsync(userId, file)
    S->>S: validate user + ensure profile
    S->>A: SaveAsync(userId, file)
    A->>A: size ≤ 2MB + MIME allowlist
    A->>FS: xóa {userId}.* cũ + ghi file mới
    A-->>S: /uploads/avatars/file?v=unix
    S->>R: Update AvatarUrl
    S-->>User: 200 UserProfileDto
```

---

### 2. Sơ đồ Hoạt động — Activity Diagram

#### 2.1 Phân quyền route self / by-user / Admin

```mermaid
flowchart TD
    A([Request hồ sơ]) --> B{JWT / Internal Key hợp lệ?}
    B -->|Không| Z0([401])
    B -->|Có| C{Nhóm route?}
    C -->|Admin list/import/export/id| D{Role Admin?}
    D -->|Không| Z1([403])
    D -->|Có| OK[Thực hiện]
    C -->|me| E{Parse sub thành Guid?}
    E -->|Không| Z0
    E -->|Có| OK
    C -->|by-user/avatar/CV| F{Admin hoặc sub == userId?}
    F -->|Không| Z1
    F -->|Có| OK
    C -->|ensure/sync-basic| G{Admin/Internal Key?}
    G -->|Không| Z1
    G -->|Có| OK
```

#### 2.2 Upsert hồ sơ

```mermaid
flowchart TD
    A([Upsert]) --> B[Users.GetById]
    B --> C{User tồn tại?}
    C -->|Không| Z0([400])
    C -->|Có| D{FullName hợp lệ ≤ 150?}
    D -->|Không| Z0
    D -->|Có| E[Normalize optional fields]
    E --> F{IdentityNumber trùng?}
    F -->|Có| Z0
    F -->|Không| G{Profile tồn tại?}
    G -->|Không| H[Add profile]
    G -->|Có| I[Update profile]
    H --> J[PATCH Users display]
    I --> J
    J --> K([200 DTO])
```

#### 2.3 Cập nhật CV

```mermaid
flowchart TD
    A([PUT cv-layout]) --> B{Profile tồn tại?}
    B -->|Không| Z0([400])
    B -->|Có| C{CvLayoutJson != null?}
    C -->|Có| D{rỗng hay ≤ 500?}
    D -->|Quá dài| Z0
    D -->|OK| E[Gán null hoặc JSON]
    C -->|Không đổi| F{CvContentJson != null?}
    E --> F
    F -->|Có| G{rỗng hay ≤ 4000?}
    G -->|Quá dài| Z0
    G -->|OK| H[Gán null hoặc JSON]
    F -->|Không đổi| I[UpdatedAt + Save]
    H --> I
    I --> J([200])
```

---

### 3. Sơ đồ Trạng thái — State Machine Diagram

#### 3.1 Vòng đời hồ sơ

```mermaid
stateDiagram-v2
    [*] --> Missing: User đã có nhưng profile chưa tồn tại
    Missing --> Minimal: ensure / sync-basic / lazy GetByUserId
    Missing --> Complete: Upsert trực tiếp
    Minimal --> Complete: Self/Admin upsert
    Complete --> Complete: Update hồ sơ / sync-basic

    state Complete {
        [*] --> NoAvatar
        NoAvatar --> HasAvatar: UploadAvatar
        HasAvatar --> HasAvatar: Upload ảnh mới (replace file)
        HasAvatar --> NoAvatar: RemoveAvatar
    }

    Minimal --> CvConfigured: UpdateCv
    Complete --> CvConfigured: UpdateCv
    CvConfigured --> CvConfigured: Partial update layout/content

    note right of Minimal
      FullName fallback "Chưa cập nhật"
      Nationality mặc định "Việt Nam"
    end note
```

Service không có delete profile; trạng thái kết thúc chỉ xảy ra nếu DB bị quản trị ngoài API.

#### 3.2 Vòng đời avatar

```mermaid
stateDiagram-v2
    [*] --> Absent
    Absent --> Validating: Upload multipart
    Validating --> Rejected: Empty / >2MB / MIME không hỗ trợ
    Validating --> Stored: Xóa file cũ + ghi file mới
    Stored --> Referenced: DB AvatarUrl cập nhật
    Referenced --> Stored: Upload thay thế
    Referenced --> Absent: Delete avatar + clear URL
    Rejected --> [*]
```

---

### 4. Sơ đồ Triển khai — Deployment Diagram

```mermaid
flowchart TB
    subgraph ClientNode["Nút Client"]
        Browser["Web / SPA / CV"]
    end

    subgraph EdgeNode["Nút Edge"]
        GW["Gateway YARP :5000<br/>/api/userprofiles/**<br/>/uploads/avatars/**"]
    end

    subgraph AppNodes["Nút Application"]
        Profiles["«artifact» UserProfilesService.dll<br/>Kestrel :5007"]
        Users["«artifact» UsersService.dll<br/>Kestrel :5005"]
    end

    subgraph DataNodes["Nút Data"]
        PDb[("SQL Server<br/>UserProfilesDb")]
        UDb[("SQL Server<br/>UsersDb")]
        FS[("Filesystem / mounted volume<br/>avatars")]
    end

    Browser -->|"JWT / static GET"| GW
    GW --> Profiles
    Profiles <-->|"HTTP + Internal Key<br/>ensure/sync/display"| Users
    Profiles -->|"EF Core"| PDb
    Users --> UDb
    Profiles -->|"FileStream / StaticFiles"| FS
```

| Node | Cổng / tài nguyên |
|------|-------------------|
| Gateway | `:5000` |
| UserProfilesService | `:5007` |
| UsersService | `:5005` |
| UserProfilesDb | Unique UserId, filtered unique IdentityNumber |
| Avatar volume | `AVATAR_STORAGE_PATH` hoặc local `wwwroot` |

Không Redis, không RabbitMQ.

---

### 5. Sơ đồ Thành phần — Component Diagram

```mermaid
flowchart TB
    subgraph Ext["External"]
        FE[Frontend / CV]
        GW[Gateway]
        Users[UsersService]
        SQL[(UserProfilesDb)]
        FS[(Avatar filesystem)]
    end

    subgraph UserProfilesService["«component» UserProfilesService"]
        API["«component» API<br/>UserProfilesController"]
        App["«component» Application<br/>UserProfileAppService"]
        Msg["«component» Integration<br/>UsersApiClient"]
        Avatar["«component» File storage<br/>AvatarStorageService"]
        Dal["«component» Persistence<br/>Repository + DbContext"]
        Dom["«component» Domain / Contracts<br/>UserProfile + DTOs + constants"]
        Static["«component» StaticFiles<br/>/uploads/avatars"]
    end

    subgraph SharedComp["«component» Shared"]
        Auth[JWT / Internal Key / AppRoles]
        Common[ImportExport / Pagination / Search]
    end

    FE --> GW --> API
    API --> App
    API -.-> Auth
    App --> Msg <--> Users
    App --> Dal --> SQL
    App --> Avatar --> FS
    FS --> Static --> GW
    App -.-> Common
    App -.-> Dom
```

| Thành phần | Trách nhiệm |
|------------|-------------|
| **API** | Admin/self/Internal route guards |
| **Application** | Ensure, upsert, CV, avatar, import/export |
| **Integration** | Validate/enrich user và sync display |
| **File storage** | MIME/size, replace/delete file |
| **Persistence** | Unique UserId/CCCD, search, upsert |
| **StaticFiles** | Phục vụ URL avatar |

---

### 6. Sơ đồ Đối tượng — Object Diagram

Snapshot hồ sơ đã hoàn thiện, có avatar và CV:

```mermaid
classDiagram
    direction LR

    class user1 {
        <<object : ExternalUserDto>>
        Id = a1...
        Username = "nguyenvana"
        FullName = "Nguyễn Văn A"
        Email = "a@example.com"
    }

    class profile1 {
        <<object : UserProfile>>
        Id = p1...
        UserId = a1...
        FullName = "Nguyễn Văn A"
        Gender = 1
        IdentityNumber = "012345678901"
        AvatarUrl = "/uploads/avatars/a1.jpg?v=..."
        CvLayoutJson = "{...}"
        CvContentJson = "{...}"
    }

    class file1 {
        <<object : Avatar file>>
        name = "a1...jpg"
        contentType = "image/jpeg"
        size = 184320
    }

    class dto1 {
        <<object : UserProfileDto>>
        UserId = a1...
        Username = "nguyenvana"
        FullName = "Nguyễn Văn A"
        AvatarUrl = "/uploads/avatars/a1.jpg?v=..."
    }

    user1 ..> profile1 : UserId logic
    profile1 --> file1 : AvatarUrl
    profile1 --> dto1 : map
    user1 --> dto1 : enrich Username
```

---

### 7. Sơ đồ Use Case — Use Case Diagram

**Hệ thống:** UserProfilesService (hồ sơ nhân sự, avatar, CV JSON)  
**Actors chính:** Nhân viên (self), Admin nhân sự.  
**Actors phụ (supporting):** UsersService; Avatar storage (filesystem).

### 7.1 Sơ đồ tổng quan

```mermaid
flowchart TB
    subgraph Actors["Actors"]
        Staff(["«actor»<br/>Nhân viên"])
        Admin(["«actor»<br/>Admin nhân sự"])
        Users(["«actor»<br/>UsersService"])
        FS(["«actor»<br/>Avatar filesystem"])
    end

    subgraph System["«system» UserProfilesService"]
        UC01(["UC-01 Xem hồ sơ của tôi"])
        UC02(["UC-02 Xem hồ sơ theo UserId"])
        UC03(["UC-03 Upsert hồ sơ của tôi"])
        UC04(["UC-04 Upsert hồ sơ theo UserId"])
        UC05(["UC-05 Upload / thay avatar"])
        UC06(["UC-06 Xóa avatar"])
        UC07(["UC-07 Cập nhật CV layout/content"])
        UC08(["UC-08 Ensure profile tối thiểu"])
        UC09(["UC-09 Sync basic FullName/Email"])
        UC10(["UC-10 Liệt kê / paged / theo Id"])
        UC11(["UC-11 Export CSV/XLSX"])
        UC12(["UC-12 Tải template import"])
        UC13(["UC-13 Import upsert hồ sơ"])
        UC14(["UC-14 Kiểm tra sức khỏe dịch vụ"])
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
    Admin --> UC11
    Admin --> UC12
    Admin --> UC13

    Users --> UC08
    Users --> UC09

    UC02 -.->|«include» ensure nếu thiếu| UC08
    UC03 -.->|«include» validate user tồn tại| Users
    UC03 -.->|«include» sync display ngược| Users
    UC04 -.->|«include» validate user tồn tại| Users
    UC04 -.->|«include» sync display ngược| Users
    UC05 -.->|«include» lưu file + cache-bust| FS
    UC06 -.->|«include» xóa file| FS
    UC13 -.->|«include» resolve Username| Users
    UC13 -.->|«include»| UC04
```

> Mermaid không có kiểu `usecaseDiagram` chuẩn UML; sơ đồ trên dùng flowchart với stereotype «actor» / «system» / quan hệ `include` / `extend`.

### 7.2 Sơ đồ theo gói chức năng

```mermaid
flowchart LR
    Staff(["Nhân viên"])
    Admin(["Admin"])
    Users(["UsersService"])

    subgraph SelfPkg["Gói: Self-service"]
        S1([Xem /me])
        S2([Upsert /me])
        S3([Avatar upload/xóa])
        S4([CV layout/content])
    end

    subgraph AdminPkg["Gói: Quản trị hồ sơ"]
        A1([List / paged / by Id])
        A2([by-user bất kỳ])
        A3([Import / Export])
        A4([CCCD unique])
    end

    subgraph SyncPkg["Gói: Đồng bộ Users"]
        D1([Ensure khi tạo user])
        D2([Sync-basic từ Users])
        D3([Sync display ngược])
    end

    Staff --> SelfPkg
    Admin --> SelfPkg
    Admin --> AdminPkg
    Users --> D1
    Users --> D2
    S2 --> D3
    A2 --> D3
```

### 7.3 Actors

| Actor | Loại | Mô tả |
|-------|------|--------|
| **Nhân viên** | Primary | JWT bất kỳ role; chỉ thao tác hồ sơ khi `userId == sub` (me / by-user self) |
| **Admin nhân sự** | Primary | Role `Admin`; list/paged/import-export; sửa hồ sơ bất kỳ; gọi ensure/sync-basic (hoặc Internal Key) |
| **UsersService** | Supporting | Gọi `POST /ensure`, `POST /sync-basic` khi tạo/cập nhật tài khoản; nhận `PATCH …/display` khi profile upsert |
| **Avatar filesystem** | Supporting | `AvatarStorageService` — lưu `/uploads/avatars/{userId}.ext` |
| **Gateway / Auth** *(ngầm)* | Supporting | JWT edge; proxy static avatar; tiền điều kiện mọi UC API (trừ `/health`) |

### 7.4 Danh sách Use Case

| ID | Use Case | Actor chính | Include / Extend | API |
|----|----------|-------------|------------------|-----|
| UC-01 | Xem hồ sơ của tôi | Nhân viên, Admin | include → GetByUserId (+ ensure nếu thiếu) | `GET /api/userprofiles/me` |
| UC-02 | Xem hồ sơ theo UserId | Self hoặc Admin | Forbid nếu non-Admin và `userId ≠ sub` | `GET /api/userprofiles/by-user/{userId}` |
| UC-03 | Upsert hồ sơ của tôi | Nhân viên, Admin | include → Users tồn tại; sync display; CCCD unique | `PUT /api/userprofiles/me` |
| UC-04 | Upsert hồ sơ theo UserId | Self hoặc Admin | cùng UC-03; Admin sửa người khác | `PUT /api/userprofiles/by-user/{userId}` |
| UC-05 | Upload / thay avatar | Self hoặc Admin | JPEG/PNG/WebP/GIF ≤ 2 MB; replace file cũ | `POST …/me/avatar` hoặc `…/by-user/{id}/avatar` |
| UC-06 | Xóa avatar | Self hoặc Admin | xóa file + clear `AvatarUrl` | `DELETE …/me/avatar` hoặc `…/by-user/{id}/avatar` |
| UC-07 | Cập nhật CV | Self hoặc Admin | `CvLayoutJson` ≤ 500; `CvContentJson` ≤ 4000 | `PUT …/by-user/{userId}/cv-layout` |
| UC-08 | Ensure profile tối thiểu | UsersService *(Admin)* | tạo nếu chưa có UserId; không gọi ngược Users | `POST /api/userprofiles/ensure` |
| UC-09 | Sync basic FullName/Email | UsersService *(Admin)* | cập nhật hoặc tạo; không gọi ngược Users | `POST /api/userprofiles/sync-basic` |
| UC-10 | Liệt kê / paged / theo Id | Admin | search `q`; get by profile Id | `GET /`, `/paged`, `/{id}` |
| UC-11 | Export CSV/XLSX | Admin | enrich Username từ Users | `GET /api/userprofiles/export` |
| UC-12 | Tải template import | Admin | headers `ImportHeaders` | `GET /api/userprofiles/import-template` |
| UC-13 | Import upsert | Admin | resolve Username → UserId; upsert theo UserId | `POST /api/userprofiles/import` |
| UC-14 | Health check | Hệ thống / Ops | kiểm tra `UserProfilesDb` | `GET /health` |

### 7.5 Quan hệ Include / Extend

| Quan hệ | Từ → Đến | Ý nghĩa |
|---------|----------|---------|
| «include» | UC-01, UC-02 → Ensure nếu thiếu | User tồn tại nhưng chưa có profile → tạo tối thiểu rồi trả DTO |
| «include» | UC-03, UC-04 → Users GetById | Không upsert nếu UserId không tồn tại |
| «include» | UC-03, UC-04 → Sync display | `PATCH api/users/{id}/display` với FullName/Email |
| «include» | UC-05 → AvatarStorage | Lưu file `{userId}{ext}`, xóa prefix cũ, `?v=` cache-bust |
| «include» | UC-08 / UC-09 → *(no reverse Users)* | Tránh vòng lặp khi Users vừa sync sang Profiles |
| «include» | UC-13 → Resolve Username | Users GetByUsername / cột UserId; rồi upsert như UC-04 |
| «extend» | UC-02…UC-07 ← Admin | Admin bỏ qua self-guard `userId == sub` |

### 7.6 Ràng buộc nghiệp vụ gắn Use Case

```text
«precondition» mọi UC API (trừ /health)
  └─ JWT hợp lệ HOẶC X-Internal-Service-Key (→ role Admin)

UC-01…UC-07 Self
  └─ Non-Admin: userId / me phải = claim sub; ngược lại 403 Forbid

UC-03 / UC-04 Upsert
  ├─ FullName bắt buộc ≤ 150
  ├─ IdentityNumber unique (filtered index, exclude chính hồ sơ)
  ├─ 1 UserId ↔ tối đa 1 profile
  └─ Sync display ngược Users (best-effort theo client)

UC-05 Avatar
  ├─ MIME JPEG/PNG/WebP/GIF; ≤ MaxBytes (2 MB)
  └─ AvatarUrl = /uploads/avatars/{userId:N}{ext}?v={unix}

UC-07 CV
  ├─ null field = không đổi; string rỗng → null
  └─ Layout ≤ 500; Content ≤ 4000 ký tự

UC-08 Ensure / UC-09 Sync-basic
  └─ Authorize Admin (Users gọi Internal Key)
     Không gọi ngược Users

UC-10…UC-13
  └─ Role Admin; import max 10 MB; .csv / .xlsx
```

---

### 8. User Story Mapping

**Persona:** Nhân viên, Admin nhân sự, UsersService, Frontend CV.

```text
EPIC: Hồ sơ nhân sự, CV và avatar (UserProfilesService)
│
├─ ACTIVITY: Hồ sơ cá nhân
│   ├─ US-01  Nhân viên xem hồ sơ của mình.
│   ├─ US-02  Nhân viên cập nhật thông tin cá nhân.
│   ├─ US-03  Admin xem/sửa hồ sơ bất kỳ nhân viên.
│   └─ US-04  Hệ thống đảm bảo mỗi UserId có tối đa một profile.
│
├─ ACTIVITY: Avatar
│   ├─ US-05  Self/Admin upload JPEG/PNG/WebP/GIF ≤ 2 MB.
│   ├─ US-06  Upload mới thay thế file cũ và cache-bust URL.
│   └─ US-07  Self/Admin xóa avatar.
│
├─ ACTIVITY: CV
│   ├─ US-08  Lưu thứ tự/theme section trong CvLayoutJson.
│   ├─ US-09  Lưu objective/skills/... trong CvContentJson.
│   └─ US-10  Frontend ghép CV với Contracts/Certificates/... theo UserId.
│
├─ ACTIVITY: Đồng bộ tài khoản
│   ├─ US-11  Users tạo tài khoản → ensure profile tối thiểu.
│   ├─ US-12  Users sửa tên/email → sync-basic sang profile.
│   └─ US-13  Profile upsert → sync display ngược sang Users.
│
└─ ACTIVITY: Quản trị dữ liệu
    ├─ US-14  Admin list/search/paged hồ sơ.
    ├─ US-15  Admin import/export CSV/XLSX theo Username.
    └─ US-16  CCCD/CMND không trùng giữa các hồ sơ.
```

#### MoSCoW

| ID | Story | Priority | Endpoint / cơ chế |
|----|-------|----------|-------------------|
| US-01 | Xem hồ sơ của tôi | Must | `GET /me` |
| US-02 | Upsert self | Must | `PUT /me` |
| US-03 | Admin quản lý | Must | Admin + by-user |
| US-04 | Unique UserId | Must | DB unique index |
| US-05 | Upload avatar | Must | `POST .../avatar` |
| US-06 | Replace + cache bust | Should | filename userId + `?v=` |
| US-07 | Remove avatar | Must | `DELETE .../avatar` |
| US-08 | CV layout | Should | `CvLayoutJson` ≤ 500 |
| US-09 | CV content | Must | `CvContentJson` ≤ 4000 |
| US-10 | CV linked records | Should | Frontend + Gateway |
| US-11 | Ensure từ Users | Must | `POST /ensure` |
| US-12 | Sync basic | Must | `POST /sync-basic` |
| US-13 | Sync display ngược | Must | `PATCH users/{id}/display` |
| US-14 | Admin search | Should | `/`, `/paged` |
| US-15 | Import/export | Should | Admin tabular |
| US-16 | Unique CCCD | Must | filtered unique index + check |

Chưa đáp ứng (backlog): transaction/outbox cho đồng bộ Users; object storage/CDN thay local filesystem; kiểm tra magic bytes thay vì chỉ MIME; validate miền Gender/MaritalStatus; delete/anonymize profile; parse/validate cấu trúc JSON CV.

#### Story → Component

```mermaid
flowchart LR
    subgraph Stories
        US02[US-02 Upsert self]
        US05[US-05 Avatar]
        US09[US-09 CV]
        US11[US-11 Ensure]
        US15[US-15 Import]
    end
    subgraph Components
        C[UserProfilesController]
        S[UserProfileAppService]
        R[UserProfileRepository]
        U[UsersApiClient]
        A[AvatarStorageService]
    end

    US02 --> C --> S
    US02 --> R
    US02 --> U
    US05 --> C --> S --> A
    US05 --> R
    US09 --> C --> S --> R
    US11 --> C --> S --> R
    US15 --> C --> S --> U
```

---

## Nguyên lý hoạt động

### 1. Khởi động service

```
EnvLoader.Load()
      │
      ├─ SQL_*, JWT_*, USERS_SERVICE_URL, AVATAR_STORAGE_PATH,
      │  INTERNAL_SERVICE_KEY
      ▼
WebApplicationBuilder
      ├─ JWT + CORS + Form/Kestrel limit ≈ Avatar MaxBytes + 64KB
      ├─ UserProfilesDb
      ├─ HttpClient Users + Internal Key
      ├─ AvatarStorage (singleton) + Profile AppService
      ▼
InitializeUserProfilesDatabaseAsync()
      └─ patch CvLayoutJson / CvContentJson nếu thiếu
CreateDirectory(AvatarsDirectory)
UseStaticFiles → RequestPath /uploads/avatars
      ▼
/health → CanConnectAsync(UserProfilesDb)
```

Gateway nên proxy `/uploads/avatars/**` về service này (hoặc CDN cùng path).

### 2. Phân quyền

| Hành động | Ai được |
|-----------|---------|
| List / paged / get by profile id / import-export | Admin |
| `me` GET/PUT, `me/avatar`, `me` CV | Chủ JWT (`sub`) |
| `by-user/{userId}` GET/PUT/avatar/CV | Admin hoặc self |
| `ensure` / `sync-basic` | Admin (Users gọi Internal Key) |

### 3. Mô hình dữ liệu

```
UserProfilesDb.UserProfiles
      ├─ Id Guid (profile)
      ├─ UserId unique → Users.AppUser.Id
      ├─ FullName, Email?, Phone?, Address, Province/Ward…
      ├─ DateOfBirth, Gender, MaritalStatus
      ├─ IdentityNumber? (unique nếu không null)
      ├─ AvatarUrl  (/uploads/avatars/{userId}.ext?v=…)
      ├─ CvLayoutJson  (≤ 500)  — theme / thứ tự section
      ├─ CvContentJson (≤ 4000) — jobTitle, objective, skills…
      └─ CreatedAt / UpdatedAt
```

| Gender | 0 Unknown, 1 Male, 2 Female, 3 Other |
| MaritalStatus | 0 Unknown, 1 Single, 2 Married, 3 Divorced, 4 Widowed |

### 4. Ensure / Sync từ Users

```
POST /api/userprofiles/ensure
      └─ nếu chưa có UserId → tạo hồ sơ tối thiểu (Nationality=Việt Nam)

POST /api/userprofiles/sync-basic
      └─ cập nhật FullName (+ Email nếu có); tạo mới nếu thiếu
```

Không gọi ngược Users — tránh vòng lặp khi Users vừa sync sang Profiles.

### 5. Upsert hồ sơ (UI / me)

```
PUT /api/userprofiles/me  hoặc  by-user/{userId}
      ├─ Users.GetById phải tồn tại
      ├─ FullName bắt buộc ≤ 150
      ├─ IdentityNumber unique (exclude chính hồ sơ)
      ├─ Add hoặc Update theo UserId
      └─ UsersApiClient.SyncDisplayAsync(FullName, Email)
            → PATCH /api/users/{id}/display
```

`GetByUserId`: nếu chưa có hồ sơ nhưng user tồn tại → `EnsureProfile` rồi trả DTO.

### 6. Avatar

```
POST …/avatar  (multipart)
      ├─ ≤ 2 MB; JPEG/PNG/WebP/GIF
      ├─ filename = {userId:N}{ext}
      ├─ xóa file cũ cùng prefix userId
      └─ AvatarUrl = /uploads/avatars/…?v={unix}

DELETE …/avatar
      └─ TryDeleteByUrl + clear AvatarUrl
```

Static file phục vụ trực tiếp từ `AvatarsDirectory`.

### 7. CV layout / content

```
PUT by-user/{userId}/cv-layout
Body: { cvLayoutJson?, cvContentJson? }
      ├─ null field = không đổi
      ├─ string rỗng → lưu null
      └─ giới hạn 500 / 4000 ký tự
```

Frontend CV (ProfileCvView) đọc JSON này + dữ liệu linked (contracts, certificates…) từ service khác theo `userId`.

### 8. Import / Export

**Headers:**  
`Username`, `FullName`, `Email`, `PhoneNumber`, `DateOfBirth`, `Gender`, `IdentityNumber`, `Address`, `Nationality`, `Ethnicity`, `Religion`, `MaritalStatus`

- Resolve user bằng Username (hoặc cột `UserId` nếu không có username)
- Upsert theo `UserId`
- Gender/Marital: nhãn tiếng Việt hoặc số

### 9. Liên kết với Users & CV frontend

```
Users Create/Update ──ensure / sync-basic──► Profiles
Profiles Upsert ──PATCH display──► Users
Frontend Hồ sơ / CV
      ├─ GET by-user/{id} / me
      ├─ PUT cv-layout
      ├─ POST avatar
      └─ GET contracts/certificates/…?staffId=userId (Gateway)
```

### 10. Phân loại lỗi

| Trường hợp | HTTP |
|------------|------|
| Chưa login / không parse `sub` | `401` |
| Không phải self/Admin | `403` |
| Không tìm thấy hồ sơ/user | `404` |
| Validate / CCCD trùng / ảnh sai | `400` |
| Health DB lỗi | `503` |

---

## Chi tiết từng file & biến / trường

### `Program.cs`
Form/Kestrel size limit; static files avatars; Users HttpClient; health.

### `Controllers/UserProfilesController.cs`
| Nhóm route | Việc |
|------------|------|
| Admin list/IO/`{id}` | Quản trị catalog hồ sơ |
| `me` / `by-user` | Self hoặc Admin |
| avatar POST/DELETE | Upload/xóa |
| `cv-layout` | Lưu JSON CV |
| `ensure` / `sync-basic` | Internal Users |

`GetUserId()` đọc `ClaimTypes.NameIdentifier` hoặc `sub`.

### `Entities/UserProfile.cs`
Constants `Genders` / `MaritalStatuses`; field xem mục mô hình.

### `Dto/UserProfileDtos.cs`
`UserProfileDto` (+ Username enrich); `UpsertUserProfileDto`; `UpdateCvDto`; `EnsureProfileDto`; `SyncBasicProfileDto`.

### `Data/UserProfilesDbContext.cs`
Unique `UserId`; unique filtered `IdentityNumber`; max lengths khớp validation.

### `Data/DatabaseBootstrap.cs`
`ServiceDatabase.UserProfiles`; ALTER thêm cột CV nếu DB cũ.

### `Repositories/UserProfileRepository.cs`
`GetByUserId`, `IdentityNumberExists`, paged Approximate search, CRUD.

### `Services/UserProfileAppService.cs`
| Method | Việc |
|--------|------|
| `Ensure` / `SyncBasic` | Idempotent tối thiểu |
| `UpsertByUserId` | Full profile + sync display Users |
| `UpdateCvAsync` | Chỉ JSON CV |
| `Upload/RemoveAvatar` | File + AvatarUrl |
| Import/Export | Theo Username |

### `Services/AvatarStorageService.cs`
| Thành viên | Việc |
|------------|------|
| `MaxBytes = 2MB` | Giới hạn |
| `PublicPrefix` | `/uploads/avatars` |
| `AVATAR_STORAGE_PATH` | Override thư mục |
| `SaveAsync` | Validate MIME + ghi file |
| `TryDeleteByUrl` | Xóa an toàn (chặn `..`) |

### `Messaging/UsersApiClient.cs`
`GetById` / `GetAll` / `GetByUsername`; `SyncDisplay` → `PATCH api/users/{id}/display`.

### `Properties/launchSettings.json`
`http://localhost:5007`.

Chi tiết kiến trúc chung: [`../README.md`](../README.md).
