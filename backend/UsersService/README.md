# UsersService

Tài khoản đăng nhập + role + chức vụ + liên kết học viên/hồ sơ. Port **5005** → **UsersDb**. Gateway: `/api/users`.

## Cấu trúc thư mục

```
UsersService/
├── UsersService.csproj
├── Program.cs
├── appsettings.json
├── README.md
├── Controllers/
│   └── UsersController.cs          ← api/users (+ verify, change-password, display)
├── Dto/
│   └── UserDtos.cs                 ← UserDto, Create/Update, Verify, ChangePassword
├── Entities/
│   ├── AppUser.cs                  ← auth + RoleId/StudentId + lock
│   └── UserPosition.cs             ← nhiều chức vụ / user
├── Data/
│   ├── UsersDbContext.cs
│   └── DatabaseBootstrap.cs        ← UsersDb + patch schema legacy
├── Repositories/
│   ├── IUserRepository.cs
│   └── UserRepository.cs           ← CRUD, soft delete, positions, unique checks
├── Services/
│   ├── UserAppService.cs           ← verify BCrypt, map permissions, import
│   └── UserSeedService.cs          ← admin/teacher/student + ensure profile
├── Messaging/
│   ├── RolesApiClient.cs           ← :5006
│   ├── PositionsApiClient.cs       ← :5009
│   ├── ProfilesApiClient.cs        ← :5007 ensure/sync-basic
│   └── StudentApiClient.cs         ← :5001
└── Properties/
    └── launchSettings.json         ← Port 5005
```

## Luồng tổng

`Controller` → `UserAppService` → `UserRepository` → `UsersDb`  
Enrich / liên kết: Roles, Positions, Profiles, Student (HTTP + Internal Key).

---

## Phân tích Class Diagram

Ký hiệu visibility: `+` public · `-` private · `#` protected · «interface» / «record» / «static». `$` = static, `*` = extension method.

### Sơ đồ tổng quan

```mermaid
classDiagram
    direction TB

    class UsersController {
        -IUserAppService _users
        +Verify(VerifyCredentialsDto) IActionResult
        +GetAll() IActionResult
        +GetPaged(...) ActionResult
        +Export(...) IActionResult
        +ImportTemplate(string) IActionResult
        +Import(IFormFile, string?) ActionResult
        +GetById(Guid) IActionResult
        +Create(CreateUserDto) IActionResult
        +Update(Guid, UpdateUserDto) IActionResult
        +ChangePassword(Guid, ChangePasswordDto) IActionResult
        +SyncDisplay(Guid, SyncUserDisplayDto) IActionResult
        +Delete(Guid) IActionResult
        -GetUserId() Guid?
        -ResolveFormat(string, string?) TabularFormat$
    }

    class IUserAppService {
        <<interface>>
        +VerifyCredentialsAsync(VerifyCredentialsDto)
        +GetByIdAsync(Guid)
        +GetAllAsync()
        +GetPagedAsync(PagedQuery)
        +ExportAsync(string?, TabularFormat)
        +GetImportTemplateAsync(TabularFormat)
        +ImportAsync(Stream, TabularFormat)
        +CreateAsync(CreateUserDto)
        +UpdateAsync(Guid, UpdateUserDto)
        +ChangePasswordAsync(Guid, ChangePasswordDto)
        +DeleteAsync(Guid, Guid)
        +SyncDisplayAsync(Guid, SyncUserDisplayDto)
    }

    class UserAppService {
        +ImportHeaders string[]$
        -MaxFailedLogins int$
        -IUserRepository _users
        -IRolesApiClient _roles
        -IStudentApiClient _students
        -IProfilesApiClient _profiles
        -IPositionsApiClient _positions
        -ResolvePositionIdsAsync(...)
        -ValidateStudentLinkAsync(...)
        -ValidateNewUserAsync(...)
        -MapToDtoAsync(AppUser, string?, IReadOnlyList~Guid~?)
        -ApplyPasswordChange(AppUser, string)$
        -ValidatePassword(string) string?$
        -NewPasswordVersion() string$
        -TryParseStatus(...) bool$
    }

    class UserSeedService {
        <<static>>
        +SeedDefaultUsersAsync(IServiceProvider)$
        -EnsureDefaultPositionsAsync(...)$
        -AssignDefaultPositionsAsync(...)$
        -BuildDefaults(IConfiguration)$
    }

    class IUserRepository {
        <<interface>>
        +GetPagedAsync(...)
        +SearchAllAsync(string?)
        +GetAllAsync()
        +GetByIdAsync(Guid)
        +GetByUsernameAsync(string)
        +UsernameExistsAsync(string, Guid?)
        +EmailExistsAsync(string, Guid?)
        +StudentIdLinkedAsync(int, Guid?)
        +GetByStudentIdAsync(int)
        +CountByRoleIdAsync(int, bool)
        +AddAsync(AppUser)
        +UpdateAsync(AppUser)
        +SoftDeleteAsync(Guid)
        +CountAsync()
        +GetPositionIdsAsync(Guid)
        +GetPositionIdsByUserIdsAsync(IEnumerable~Guid~)
        +SetPositionsAsync(Guid, IReadOnlyList~Guid~)
    }

    class UserRepository {
        -UsersDbContext _db
        -IQueryable~AppUser~ ActiveUsers
        -ApplySearch(IQueryable, string?)$
    }

    class AppUser {
        +Guid Id
        +string Username
        +string PasswordHash
        +byte Status
        +bool IsLocked
        +int FailedLoginCount
        +string PasswordVersion
        +DateTime? LastLoginAt
        +DateTime? LastPasswordChangedAt
        +DateTime CreatedAt
        +DateTime? UpdatedAt
        +bool IsDeleted
        +string Email
        +string FullName
        +int RoleId
        +int? StudentId
        +bool CanLogin
    }

    class UserPosition {
        +Guid UserId
        +Guid PositionId
        +DateTime AssignedAt
        +AppUser? User
    }

    class UserStatuses {
        <<static>>
        +Inactive byte$
        +Active byte$
    }

    class UsersDbContext {
        +DbSet~AppUser~ Users
        +DbSet~UserPosition~ UserPositions
        #OnModelCreating(ModelBuilder)
    }

    class DatabaseBootstrap {
        <<static>>
        +ServiceDatabase Database$
        +string DatabaseName$
        +AddUsersDatabase()*
        +InitializeUsersDatabaseAsync()*
        -ApplySchemaUpdatesAsync(UsersDbContext)$
    }

    class IRolesApiClient {
        <<interface>>
        +GetByNameAsync(string)
        +GetByIdAsync(int)
    }
    class RolesApiClient {
        -HttpClient _http
    }
    class IPositionsApiClient {
        <<interface>>
        +GetAllAsync()
        +ResolveAsync(IReadOnlyList~Guid~)
        +ResolveByCodesAsync(IReadOnlyList~string~)
    }
    class PositionsApiClient {
        -HttpClient _http
    }
    class IProfilesApiClient {
        <<interface>>
        +EnsureProfileAsync(Guid, string, string?)
        +SyncBasicAsync(Guid, string, string?)
    }
    class ProfilesApiClient {
        -HttpClient _http
    }
    class IStudentApiClient {
        <<interface>>
        +GetByIdAsync(int)
        +GetManyAsync(int)
    }
    class StudentApiClient {
        -HttpClient _http
    }

    class UserDto {
        <<record>>
        +Guid Id
        +string Username
        +string Role
        +byte Status
        +bool IsLocked
        +int? StudentId
        +IReadOnlyList~Guid~ PositionIds
        +IReadOnlyList~string~ PermissionCodes
        +bool IsActive
    }
    class CreateUserDto {
        <<record>>
        +string Username
        +string Password
        +string Role
        +int? StudentId
        +IReadOnlyList~Guid~? PositionIds
        +bool AutoAssignPositions
    }
    class UpdateUserDto {
        <<record>>
        +string? Role
        +byte? Status
        +bool? IsLocked
        +string? NewPassword
        +int? StudentId
        +IReadOnlyList~Guid~? PositionIds
    }
    class VerifyCredentialsDto {
        <<record>>
        +string Username
        +string Password
    }

    UsersController --> IUserAppService : dependency
    IUserAppService <|.. UserAppService : realization
    UserAppService --> IUserRepository : persists
    UserAppService --> IRolesApiClient : role + permissions
    UserAppService --> IPositionsApiClient : positions + permissions
    UserAppService --> IProfilesApiClient : ensure / sync
    UserAppService --> IStudentApiClient : validate / enrich
    UserAppService ..> AppUser : creates / updates
    UserAppService ..> UserDto : maps
    UserSeedService ..> IUserRepository : seeds
    UserSeedService ..> IRolesApiClient : resolves roles
    UserSeedService ..> IPositionsApiClient : default positions
    UserSeedService ..> IProfilesApiClient : ensures profiles
    IUserRepository <|.. UserRepository : realization
    UserRepository --> UsersDbContext : uses
    UsersDbContext "1" --> "*" AppUser : manages
    AppUser "1" --> "*" UserPosition : composition / cascade
    UserPosition --> AppUser : FK UserId
    AppUser ..> UserStatuses : status constants
    DatabaseBootstrap ..> UsersDbContext : configures / patches
    IRolesApiClient <|.. RolesApiClient
    IPositionsApiClient <|.. PositionsApiClient
    IProfilesApiClient <|.. ProfilesApiClient
    IStudentApiClient <|.. StudentApiClient
    UsersController ..> CreateUserDto : receives
    UsersController ..> VerifyCredentialsDto : receives
```

### Quan hệ tổng hợp

| Quan hệ | Từ → Đến | Ý nghĩa |
|---------|----------|---------|
| **Dependency** | `UsersController` → `IUserAppService` | HTTP authentication và quản trị user |
| **Realization** | `UserAppService` → `IUserAppService` | Nghiệp vụ IAM trung tâm |
| **Realization** | `UserRepository` → `IUserRepository` | SQL, soft delete và junction positions |
| **Composition** | `AppUser` → `UserPosition` | Cascade nếu user bị hard delete; API hiện soft delete |
| **Dependency logic** | `RoleId` → RolesService | `int`, không FK SQL |
| **Dependency logic** | `PositionId` → PositionsService | `Guid`, không FK SQL |
| **Dependency logic** | `StudentId` → StudentService | Unique filtered, chỉ role Student |
| **Dependency** | Users → UserProfiles | Ensure/sync-basic best-effort |
| **Dependency ngược** | UserProfiles → Users `PATCH display` | Đồng bộ FullName/Email mà không lặp lại Profiles |
| **Aggregation quyền** | Role permissions ∪ Position permissions | Tạo `PermissionCodes` cho Auth phát JWT |
| **Uses (Shared)** | `RolePositionDefaults`, `AppRoles` | Auto-assign DIRECTOR/LECTURER/LEARNER |

---

### 1. `UsersController` — Presentation

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `UsersController` |
| **Namespace** | `UsersService.Controllers` |
| **Kế thừa** | `ControllerBase`; route `api/users`; `[Authorize]` |

| Nhóm method | Quyền | Kết quả |
|-------------|-------|---------|
| `Verify` | Admin / Internal Key | `401` nếu credential/lock/status lỗi; exception → `500` |
| List, paged, IO, create, update, sync-display, delete | Admin | Quản trị |
| `GetById` | Self hoặc Admin | DTO đã enrich |
| `ChangePassword` | Self hoặc Admin | Service vẫn yêu cầu CurrentPassword |
| `GetUserId` | private | Parse `NameIdentifier` / `sub` |
| `ResolveFormat` | private static | CSV/XLSX |

Admin muốn reset mật khẩu không cần mật khẩu hiện tại phải dùng `PUT` với `NewPassword`; endpoint `change-password` luôn verify mật khẩu cũ.

---

### 2. `IUserAppService` / `UserAppService` — Application

**Thuộc tính**

| Visibility | Tên | Vai trò |
|------------|-----|---------|
| `+` static readonly | `ImportHeaders` | 7 cột |
| `-` const | `MaxFailedLogins = 5` | Ngưỡng khóa |
| `-` | `_users` | Repository |
| `-` | `_roles`, `_positions`, `_profiles`, `_students` | 4 HTTP integration |

**Phương thức chính**

| Method | Vai trò |
|--------|---------|
| `VerifyCredentialsAsync` | BCrypt verify; tăng FailedLoginCount; khóa ở lần thứ 5; reset và set LastLoginAt khi đúng |
| `CreateAsync` | Validate role/user/email/password/student; hash; positions; ensure profile |
| `UpdateAsync` | Partial update; đổi role/student/status/lock/password/positions; sync profile |
| `ChangePasswordAsync` | Verify current password; tạo hash + PasswordVersion mới |
| `DeleteAsync` | Guard self + admin cuối; soft delete |
| `SyncDisplayAsync` | Profiles cập nhật display, không gọi lại Profiles |
| `MapToDtoAsync` | Role + Student + Positions + union PermissionCodes |
| `ImportAsync` | Upsert theo Username; role/position code; status text |

`CreateAsync` ghi Users và UserPositions trước khi gọi Profiles; ensure profile là best-effort, không transaction phân tán.

---

### 3. `AppUser`, `UserPosition`, `UserStatuses` — Domain

| Class | Thuộc tính / ý nghĩa |
|-------|----------------------|
| `AppUser` | Credential, trạng thái, lock counters, RoleId, StudentId, display, timestamps, soft-delete |
| `UserPosition` | Composite `(UserId, PositionId)`, AssignedAt, navigation User |
| `UserStatuses` | Inactive=0, Active=1 |

`AppUser.CanLogin = !IsDeleted && !IsLocked && Status == Active`, là computed property bị EF ignore.

Các unique index: Username, Email và StudentId khi khác null.

---

### 4. `IUserRepository` / `UserRepository`

| Thành viên | Cơ chế |
|------------|--------|
| `ActiveUsers` | Luôn lọc `!IsDeleted` |
| List/paged/search | Approximate Username/Email/FullName; sort Username |
| Unique helpers | Username, Email, StudentId |
| `CountByRoleIdAsync` | Guard admin cuối; mặc định chỉ active + unlocked |
| `SoftDeleteAsync` | `IsDeleted=true`, không xóa row/junction |
| `SetPositionsAsync` | Replace toàn bộ UserPositions |
| Position map methods | Load batch giảm query junction |

---

### 5. `UserSeedService`

| Visibility | Method | Vai trò |
|------------|--------|---------|
| `+` static | `SeedDefaultUsersAsync` | DB trống: tạo admin/teacher/student; DB có dữ liệu: ensure profile và bổ sung position thiếu |
| `-` static | `EnsureDefaultPositionsAsync` | Chỉ gán nếu user chưa có position |
| `-` static | `AssignDefaultPositionsAsync` | Role → position code defaults |
| `-` static | `BuildDefaults` | Đọc `SEED_*`, có fallback credentials |

Program retry toàn seed tối đa 15 lần × 2 giây để chờ Roles/Profiles/Positions.

---

### 6. HTTP integration clients

| Client | Endpoint / mục đích |
|--------|---------------------|
| `RolesApiClient` | `GET roles/by-name/{name}`, `GET roles/{id}`; lấy Role + permissions |
| `PositionsApiClient` | list, `POST positions/resolve`, resolve codes; lấy position + permissions |
| `ProfilesApiClient` | `POST userprofiles/ensure`, `POST sync-basic` |
| `StudentApiClient` | `GET students/{id}`, paged list cho seed StudentId |

Tất cả dùng `InternalServiceKeyHandler`, không đi Gateway.

---

### 7. `UsersDbContext` / `DatabaseBootstrap`

| Class | Vai trò |
|-------|---------|
| `UsersDbContext` | Mapping Users/UserPositions; unique indexes; cascade junction; ignore CanLogin |
| `DatabaseBootstrap` | Migrate int Id legacy → UUID (drop/recreate), thêm auth/status fields, StudentId index, đổi IsActive→Status, drop UserProfiles cũ, tạo UserPositions |

Schema patch chứa thao tác phá hủy bảng Users nếu phát hiện Id kiểu `int`; đây là migration legacy có rủi ro mất dữ liệu và chỉ nên chạy với backup.

---

### 8. DTO layer

| DTO | Vai trò |
|-----|---------|
| `UserDto` | User + role/student/positions/permissions; computed `IsActive` |
| `CreateUserDto` | Tạo user; `AutoAssignPositions=true` mặc định |
| `UpdateUserDto` | Partial update |
| `VerifyCredentialsDto` | Username/password từ Auth |
| `ChangePasswordDto` | Current/New |
| `SyncUserDisplayDto` | Profiles → Users |
| `UserPositionItemDto` | Id/Code/Name/IsManagement |

---

### Ma trận phụ thuộc

```text
AuthService ──verify──▶ UsersController
                           │
                           ▼
                 IUserAppService ◁·· UserAppService
                           │
       ┌───────────┬───────┼─────────┬───────────┐
       ▼           ▼       ▼         ▼           ▼
 IUserRepository  Roles  Positions  Profiles   Student
       │          :5006    :5009     :5007      :5001
       ▼
 UserRepository ──▶ UsersDbContext
                         ├── AppUser
                         └── UserPosition

PermissionCodes = Role.Permissions ∪ Position.Permissions
```

---

## Các sơ đồ phân tích (UML & User Story)

### 1. Sơ đồ Trình tự — Sequence Diagram

#### 1.1 Verify credentials và khóa tài khoản

```mermaid
sequenceDiagram
    autonumber
    participant Auth as AuthService
    participant C as UsersController
    participant S as UserAppService
    participant R as UserRepository
    participant Roles as RolesService
    participant Pos as PositionsService

    Auth->>C: POST /api/users/verify + Internal Key
    C->>S: VerifyCredentialsAsync
    S->>R: GetByUsernameAsync
    alt Không có / inactive / locked
        S-->>Auth: 401
    else Có user
        S->>S: BCrypt.Verify
        alt Sai password
            S->>S: FailedLoginCount++
            opt count >= 5
                S->>S: IsLocked = true
            end
            S->>R: UpdateAsync
            S-->>Auth: 401
        else Đúng
            S->>S: reset count + LastLoginAt
            S->>R: UpdateAsync
            S->>Roles: GetById (role + permissions)
            S->>Pos: Resolve positionIds
            S->>S: union PermissionCodes
            S-->>Auth: 200 UserDto
        end
    end
```

#### 1.2 Tạo user và ensure profile

```mermaid
sequenceDiagram
    autonumber
    actor Admin
    participant C as UsersController
    participant S as UserAppService
    participant Roles as RolesService
    participant Stu as StudentService
    participant Pos as PositionsService
    participant R as UserRepository
    participant Profiles as UserProfilesService

    Admin->>C: POST /api/users
    C->>S: CreateAsync
    S->>Roles: GetByName(role)
    opt StudentId có giá trị
        S->>Stu: GetById
        S->>R: StudentIdLinkedAsync
    end
    S->>Pos: Resolve manual + default positions
    S->>S: BCrypt hash + PasswordVersion
    S->>R: AddAsync(user)
    S->>R: SetPositionsAsync
    S->>Profiles: POST /ensure (best-effort)
    S-->>Admin: 201 UserDto
```

#### 1.3 Map UserDto cho Auth

```mermaid
sequenceDiagram
    autonumber
    participant S as UserAppService
    participant R as UserRepository
    participant Roles as RolesApiClient
    participant Pos as PositionsApiClient
    participant Stu as StudentApiClient

    S->>Roles: GetById(RoleId)
    opt StudentId != null
        S->>Stu: GetById(StudentId)
    end
    S->>R: GetPositionIdsAsync(UserId)
    S->>Pos: ResolveAsync(ids)
    S->>S: permission set := role permissions
    loop mỗi position
        S->>S: union position permissions
    end
    S-->>S: UserDto + sorted PermissionCodes
```

---

### 2. Sơ đồ Hoạt động — Activity Diagram

#### 2.1 Verify login

```mermaid
flowchart TD
    A([Verify]) --> B{Username/password có dữ liệu?}
    B -->|Không| Z0([401])
    B -->|Có| C{User active query tìm thấy?}
    C -->|Không| Z0
    C -->|Có| D{Locked?}
    D -->|Có| Z1([401 locked])
    D -->|Không| E{Status Active?}
    E -->|Không| Z2([401 inactive])
    E -->|Có| F{BCrypt đúng?}
    F -->|Không| G[FailedLoginCount++]
    G --> H{>= 5?}
    H -->|Có| I[IsLocked=true]
    H -->|Không| J[Save]
    I --> J
    J --> Z0
    F -->|Có| K[Reset count + LastLoginAt]
    K --> L[Map role/student/positions/permissions]
    L --> M([200 UserDto])
```

#### 2.2 Update user

```mermaid
flowchart TD
    A([Admin PUT user]) --> B{User tồn tại?}
    B -->|Không| Z0([400])
    B -->|Có| C[Áp dụng field optional]
    C --> D{Đổi role?}
    D -->|Có| E[Role phải active]
    E --> F{Role mới != Student?}
    F -->|Có| G[Clear StudentId]
    F -->|Không| H[Validate Student link]
    D -->|Không| H
    G --> I{NewPassword?}
    H --> I
    I -->|Có| J[Hash + version + reset failed]
    I -->|Không| K[Save user]
    J --> K
    K --> L{PositionIds hoặc auto role-change?}
    L -->|Có| M[Resolve + replace positions]
    L -->|Không| N{Tên/email đổi?}
    M --> N
    N -->|Có| O[Profiles sync-basic best-effort]
    N -->|Không| P([200])
    O --> P
```

#### 2.3 Soft delete

```mermaid
flowchart TD
    A([Admin DELETE user]) --> B{id == currentUserId?}
    B -->|Có| Z0([400 không xóa chính mình])
    B -->|Không| C{User tồn tại?}
    C -->|Không| Z1([400])
    C -->|Có| D{Role Admin?}
    D -->|Không| F[IsDeleted=true]
    D -->|Có| E{Số admin active <= 1?}
    E -->|Có| Z2([400 admin cuối])
    E -->|Không| F
    F --> G([204])
```

---

### 3. Sơ đồ Trạng thái — State Machine Diagram

#### 3.1 Vòng đời tài khoản

```mermaid
stateDiagram-v2
    [*] --> Active: Create / Seed
    Active --> Inactive: Admin Status=Inactive
    Inactive --> Active: Admin Status=Active

    Active --> Locked: 5 lần sai password<br/>hoặc Admin IsLocked=true
    Locked --> Active: Admin unlock<br/>(reset FailedLoginCount)
    Locked --> Inactive: Status inactive

    Active --> Deleted: SoftDelete
    Inactive --> Deleted: SoftDelete
    Locked --> Deleted: SoftDelete
    Deleted --> [*]

    note right of Deleted
      Row và UserPositions còn trong DB,
      nhưng ActiveUsers lọc IsDeleted=true.
    end note
```

#### 3.2 Vòng đời password

```mermaid
stateDiagram-v2
    [*] --> VersionN: Create BCrypt hash
    VersionN --> FailedAttempt: Verify sai
    FailedAttempt --> VersionN: Verify đúng / chưa khóa
    FailedAttempt --> Locked: FailedLoginCount >= 5
    VersionN --> VersionN1: ChangePassword / Admin NewPassword
    VersionN1 --> VersionN1: Verify đúng
    Locked --> VersionN1: Admin đổi password + unlock riêng
```

| Trạng thái | Điều kiện đăng nhập |
|------------|---------------------|
| Active | Được login nếu không locked/deleted |
| Inactive | Bị từ chối |
| Locked | Bị từ chối dù Status Active |
| Deleted | Repository không trả về |

---

### 4. Sơ đồ Triển khai — Deployment Diagram

```mermaid
flowchart TB
    subgraph Client["Nút Client"]
        FE[Web / SPA]
    end
    subgraph Edge["Nút Edge"]
        GW[Gateway :5000]
    end
    subgraph Apps["Nút Application"]
        Users["UsersService :5005"]
        Auth["AuthService"]
        Roles["RolesService :5006"]
        Profiles["UserProfilesService :5007"]
        Positions["PositionsService :5009"]
        Students["StudentService :5001"]
    end
    subgraph Data["Nút Data"]
        UDb[("UsersDb<br/>Users + UserPositions")]
    end

    FE --> GW --> Users
    Auth -->|"verify + Internal Key"| Users
    Users -->|"HTTP + Internal Key"| Roles
    Users -->|"HTTP + Internal Key"| Profiles
    Users -->|"HTTP + Internal Key"| Positions
    Users -->|"HTTP + Internal Key"| Students
    Users --> UDb
```

Không Redis, không RabbitMQ. Độ sẵn sàng của các service IAM ảnh hưởng trực tiếp việc enrich/validate.

---

### 5. Sơ đồ Thành phần — Component Diagram

```mermaid
flowchart TB
    subgraph UsersService["«component» UsersService"]
        API["API<br/>UsersController"]
        App["Application<br/>UserAppService"]
        Seed["Bootstrap<br/>UserSeedService"]
        Dal["Persistence<br/>Repository + DbContext"]
        Domain["Domain<br/>AppUser + UserPosition"]
        Clients["Integration clients<br/>Roles/Positions/Profiles/Student"]
    end
    Auth[AuthService]
    IAM[Roles + Positions]
    Profile[UserProfiles]
    Student[StudentService]
    DB[(UsersDb)]

    Auth --> API
    API --> App
    Seed --> Dal
    Seed --> Clients
    App --> Dal --> DB
    App --> Clients
    Clients --> IAM
    Clients --> Profile
    Clients --> Student
    Dal --> Domain
```

| Thành phần | Trách nhiệm |
|------------|-------------|
| **API** | Role/self guards và HTTP mapping |
| **Application** | Credential, lock, link validation, permission union |
| **Persistence** | ActiveUsers filter, soft delete, positions replace |
| **Integration** | Bốn service liên quan |
| **Bootstrap** | Seed account/profile/default position |

---

### 6. Sơ đồ Đối tượng — Object Diagram

```mermaid
classDiagram
    direction LR

    class user1 {
        <<object : AppUser>>
        Id = u1...
        Username = "teacher"
        RoleId = 2
        Status = Active
        IsLocked = false
        StudentId = null
    }
    class up1 {
        <<object : UserPosition>>
        UserId = u1...
        PositionId = p1...
    }
    class role1 {
        <<object : ExternalRoleDto>>
        Name = "Teacher"
        Permissions = [STUDENT.VIEW, CLASS.UPDATE, ...]
    }
    class pos1 {
        <<object : ExternalPositionDto>>
        Code = "LECTURER"
        IsManagement = false
        Permissions = [PROFILE.UPDATE, ...]
    }
    class dto1 {
        <<object : UserDto>>
        Username = "teacher"
        Role = "Teacher"
        Positions = [LECTURER]
        PermissionCodes = union(role1, pos1)
    }

    user1 --> up1 : composition
    user1 ..> role1 : RoleId logic
    up1 ..> pos1 : PositionId logic
    user1 --> dto1 : maps
    role1 --> dto1 : permission union
    pos1 --> dto1 : permission union
```

---

### 7. Sơ đồ Use Case — Use Case Diagram

**Hệ thống:** UsersService (tài khoản, xác thực credential, IAM nội bộ)  
**Actors chính:** Admin IAM, Người dùng (self).  
**Actors phụ (supporting):** AuthService, UserProfilesService, RolesService, PositionsService, StudentService.

### 7.1 Sơ đồ tổng quan

```mermaid
flowchart TB
    subgraph Actors["Actors"]
        Admin(["«actor»<br/>Admin IAM"])
        User(["«actor»<br/>Người dùng"])
        Auth(["«actor»<br/>AuthService"])
        Profiles(["«actor»<br/>UserProfilesService"])
        Roles(["«actor»<br/>RolesService"])
        Positions(["«actor»<br/>PositionsService"])
        Student(["«actor»<br/>StudentService"])
    end

    subgraph System["«system» UsersService"]
        UC01(["UC-01 Xác minh username/password"])
        UC02(["UC-02 Xem tài khoản theo Id"])
        UC03(["UC-03 Liệt kê toàn bộ tài khoản"])
        UC04(["UC-04 Liệt kê phân trang / tìm kiếm"])
        UC05(["UC-05 Tạo tài khoản"])
        UC06(["UC-06 Cập nhật tài khoản"])
        UC07(["UC-07 Đổi mật khẩu"])
        UC08(["UC-08 Đồng bộ display từ profile"])
        UC09(["UC-09 Xóa mềm tài khoản"])
        UC10(["UC-10 Export CSV/XLSX"])
        UC11(["UC-11 Tải template import"])
        UC12(["UC-12 Import upsert tài khoản"])
        UC13(["UC-13 Kiểm tra sức khỏe dịch vụ"])
    end

    Auth --> UC01

    Admin --> UC02
    Admin --> UC03
    Admin --> UC04
    Admin --> UC05
    Admin --> UC06
    Admin --> UC08
    Admin --> UC09
    Admin --> UC10
    Admin --> UC11
    Admin --> UC12

    User --> UC02
    User --> UC07

    Profiles --> UC08

    UC01 -.->|«include» BCrypt + khóa sau 5 lần sai| UC01
    UC01 -.->|«include» Map UserDto + permissions| Roles
    UC01 -.->|«include»| Positions
    UC05 -.->|«include» validate role| Roles
    UC05 -.->|«include» resolve / auto-assign positions| Positions
    UC05 -.->|«include» ensure profile| Profiles
    UC05 -.->|«extend» gắn StudentId| Student
    UC06 -.->|«include» validate role / status / lock| Roles
    UC06 -.->|«include» cập nhật positions| Positions
    UC06 -.->|«include» sync basic profile| Profiles
    UC06 -.->|«extend» gắn StudentId| Student
    UC12 -.->|«include»| UC05
    UC12 -.->|«include»| UC06
```

> Mermaid không có kiểu `usecaseDiagram` chuẩn UML; sơ đồ trên dùng flowchart với stereotype «actor» / «system» / quan hệ `include` / `extend`.

### 7.2 Sơ đồ theo gói chức năng

```mermaid
flowchart LR
    Admin(["Admin"])
    User(["Người dùng"])
    Auth(["AuthService"])
    Profiles(["Profiles"])

    subgraph AuthPkg["Gói: Xác thực credential"]
        A1([Verify username/password])
        A2([Khóa sau 5 lần sai])
        A3([Reset FailedLoginCount khi đúng])
        A4([Trả role + position + PermissionCodes])
    end

    subgraph SelfPkg["Gói: Self-service"]
        S1([Xem hồ sơ của mình])
        S2([Đổi mật khẩu])
    end

    subgraph AdminPkg["Gói: Quản trị IAM"]
        M1([CRUD tài khoản])
        M2([Gán role / status / lock])
        M3([Gán nhiều position])
        M4([Liên kết StudentId])
        M5([Export / Import])
        M6([Soft-delete có guard])
    end

    subgraph SyncPkg["Gói: Đồng bộ liên service"]
        D1([Ensure profile khi tạo])
        D2([Sync basic khi update])
        D3([Nhận display từ Profiles])
    end

    Auth --> AuthPkg
    User --> SelfPkg
    Admin --> AdminPkg
    Admin --> M5
    Profiles --> D3
    M1 --> SyncPkg
```

### 7.3 Actors

| Actor | Loại | Mô tả |
|-------|------|--------|
| **Admin IAM** | Primary | Role `Admin` (JWT hoặc `X-Internal-Service-Key` → Admin); quản lý toàn bộ tài khoản, import/export |
| **Người dùng** | Primary | User đã JWT; chỉ `GET /{id}` và `POST /{id}/change-password` khi `id == sub` |
| **AuthService** | Supporting | Gọi `POST /verify` với Internal Key trong luồng login; nhận `UserDto` + `PermissionCodes` để phát JWT |
| **UserProfilesService** | Supporting | Sau khi profile đổi display → `PATCH /{id}/display`; Users gọi ngược `ensure` / `sync-basic` khi create/update |
| **RolesService** | Supporting | Validate `RoleId`/`RoleName`; lấy permission của role |
| **PositionsService** | Supporting | Resolve position theo Id/Code; mặc định theo `RolePositionDefaults` |
| **StudentService** | Supporting | Validate `StudentId` tồn tại và chưa được user khác gắn (role Student) |
| **Gateway / Auth** *(ngầm)* | Supporting | JWT edge; tiền điều kiện mọi UC API (trừ `/health`) |

### 7.4 Danh sách Use Case

| ID | Use Case | Actor chính | Include / Extend | API |
|----|----------|-------------|------------------|-----|
| UC-01 | Xác minh username/password | AuthService | include → BCrypt; include → lock `MaxFailedLogins=5`; include → MapToDto (Roles + Positions) | `POST /api/users/verify` |
| UC-02 | Xem tài khoản theo Id | Admin, Người dùng | self chỉ khi `id == sub`; Admin xem mọi user | `GET /api/users/{id}` |
| UC-03 | Liệt kê toàn bộ | Admin | — | `GET /api/users` |
| UC-04 | Liệt kê phân trang / tìm kiếm | Admin | query `q` trên username/email/fullName | `GET /api/users/paged` |
| UC-05 | Tạo tài khoản | Admin | include → Roles; include → Positions; include → ensure profile; extend → StudentId | `POST /api/users` |
| UC-06 | Cập nhật tài khoản | Admin | include → Roles/Positions; include → sync profile; extend → đổi password/status/lock/StudentId | `PUT /api/users/{id}` |
| UC-07 | Đổi mật khẩu | Người dùng (self) | bắt buộc `CurrentPassword`; tăng `PasswordVersion` *(Admin reset MK user khác → UC-06)* | `POST /api/users/{id}/change-password` |
| UC-08 | Đồng bộ display từ profile | Admin *(Profiles gọi qua Internal Key)* | cập nhật FullName/Email; không gọi ngược Profiles | `PATCH /api/users/{id}/display` |
| UC-09 | Xóa mềm tài khoản | Admin | guard: không xóa chính mình; không xóa admin cuối | `DELETE /api/users/{id}` |
| UC-10 | Export CSV/XLSX | Admin | lọc `q`; map position codes | `GET /api/users/export` |
| UC-11 | Tải template import | Admin | headers chuẩn `ImportHeaders` | `GET /api/users/import-template` |
| UC-12 | Import upsert | Admin | include UC-05 (tạo mới) hoặc UC-06 (cập nhật theo Username) | `POST /api/users/import` |
| UC-13 | Health check | Hệ thống / Ops | kiểm tra kết nối `UsersDb` | `GET /health` |

### 7.5 Quan hệ Include / Extend

| Quan hệ | Từ → Đến | Ý nghĩa |
|---------|----------|---------|
| «include» | UC-01 → BCrypt + lock | Sai mật khẩu tăng `FailedLoginCount`; `>= 5` → `IsLocked=true` |
| «include» | UC-01 → MapToDto | Union `PermissionCodes` từ role và từng position |
| «include» | UC-05 → Validate role (RolesService) | `GetByName`; role phải active |
| «include» | UC-05 → Resolve positions | Manual ids + `AutoAssignPositions` theo `RolePositionDefaults` |
| «include» | UC-05 → Ensure profile | `POST /ensure` best-effort sau khi tạo user |
| «extend» | UC-05 ← StudentId | Chỉ role Student; `StudentId` unique trên active users |
| «include» | UC-06 → Sync basic profile | Khi đổi Email/FullName → `SyncBasicAsync` |
| «include» | UC-12 → UC-05 hoặc UC-06 | Upsert theo Username; create-only row mới, update row đã có |
| «extend» | UC-06 ← đổi mật khẩu Admin | Admin đặt `NewPassword` qua Update mà không cần `CurrentPassword` |

### 7.6 Ràng buộc nghiệp vụ gắn Use Case

```text
«precondition» mọi UC API (trừ /health)
  └─ JWT hợp lệ HOẶC X-Internal-Service-Key (→ role Admin)

UC-01 Verify
  ├─ AuthService gọi với Internal Key (controller yêu cầu Admin)
  ├─ User phải active query (không soft-deleted)
  ├─ Status == Active, IsLocked == false
  └─ Đúng MK → reset FailedLoginCount, cập nhật LastLoginAt

UC-02 GetById
  └─ Non-Admin: chỉ id == claim sub; ngược lại 403 Forbid

UC-07 ChangePassword
  ├─ Self hoặc Admin
  ├─ Self: bắt buộc CurrentPassword đúng
  └─ NewPassword qua ValidatePassword; PasswordVersion mới

UC-09 Delete
  ├─ Không xóa currentUserId
  ├─ Không xóa admin cuối cùng (CountByRoleId <= 1)
  └─ Soft delete (DeletedAt), filter ActiveUsers

UC-05 / UC-06 StudentId
  └─ Chỉ role Student; StudentService validate tồn tại + chưa link user khác

UC-10 / UC-11 / UC-12
  └─ Role Admin; import max 10 MB; format .csv / .xlsx
```

---

### 8. User Story Mapping

**Persona:** AuthService, Admin IAM, người dùng, học viên.

```text
EPIC: Tài khoản và định danh truy cập (UsersService)
│
├─ ACTIVITY: Đăng nhập
│   ├─ US-01  Auth xác minh username/password.
│   ├─ US-02  Sai 5 lần tự khóa tài khoản.
│   ├─ US-03  Login đúng trả role/position/permission cho JWT.
│   └─ US-04  Đổi mật khẩu tạo PasswordVersion mới.
│
├─ ACTIVITY: Quản trị tài khoản
│   ├─ US-05  Admin tạo tài khoản và gán role.
│   ├─ US-06  Admin cập nhật trạng thái/khóa/role/password.
│   ├─ US-07  Admin gán nhiều position hoặc auto-assign theo role.
│   ├─ US-08  Admin soft-delete nhưng không xóa chính mình/admin cuối.
│   └─ US-09  Admin import/export CSV/XLSX.
│
├─ ACTIVITY: Liên kết miền
│   ├─ US-10  Role Student có thể gắn duy nhất một StudentId.
│   ├─ US-11  Tạo user tự ensure profile.
│   ├─ US-12  Đổi tên/email sync sang profile.
│   └─ US-13  Profile cập nhật display ngược về user.
│
└─ ACTIVITY: Phân quyền
    ├─ US-14  PermissionCodes là union quyền role và positions.
    ├─ US-15  Position mặc định theo Admin/Teacher/Student.
    └─ US-16  Self chỉ xem/changepassword chính mình.
```

#### MoSCoW

| ID | Story | Priority | Endpoint / cơ chế |
|----|-------|----------|-------------------|
| US-01 | Verify credentials | Must | `POST /verify` |
| US-02 | Auto lock | Must | `MaxFailedLogins=5` |
| US-03 | Claims source | Must | `MapToDtoAsync` |
| US-04 | Password version | Must | change/update password |
| US-05 | Create | Must | `POST /api/users` |
| US-06 | Partial update | Must | `PUT /{id}` |
| US-07 | Multi-position | Must | UserPositions |
| US-08 | Safe soft delete | Must | Delete guards |
| US-09 | Import/export | Should | Admin tabular |
| US-10 | Student link | Should | StudentId unique |
| US-11 | Ensure profile | Must | Profiles client |
| US-12 | Sync profile | Must | sync-basic |
| US-13 | Sync display | Must | `PATCH /display` |
| US-14 | Permission union | Must | Role ∪ Positions |
| US-15 | Auto positions | Should | RolePositionDefaults |
| US-16 | Self authorization | Must | Controller guards |

Chưa đáp ứng (backlog): distributed transaction/outbox cho Users↔Profiles; rate limit/IP audit cho verify; configurable lock duration/unlock workflow; stronger password policy; refresh invalidation dựa trên PasswordVersion; restore soft-deleted user; batch enrich để giảm N+1 HTTP.

#### Story → Component

```mermaid
flowchart LR
    US01[US-01 Verify] --> C[UsersController] --> S[UserAppService]
    US01 --> R[UserRepository]
    US03[US-03 Claims] --> S
    S --> Roles[RolesApiClient]
    S --> Pos[PositionsApiClient]
    US10[US-10 Student link] --> Stu[StudentApiClient]
    US11[US-11 Ensure profile] --> Prof[ProfilesApiClient]
    US08[US-08 Soft delete] --> S --> R
```

---

## Nguyên lý hoạt động

### 1. Khởi động service

```
EnvLoader.Load()
      │
      ├─ SQL_*, JWT_*, ROLES/POSITIONS/USERPROFILES/STUDENT_SERVICE_URL,
      │  INTERNAL_SERVICE_KEY, SEED_* credentials
      ▼
WebApplicationBuilder
      ├─ JWT + CORS + UsersDb
      ├─ 4× HttpClient + InternalServiceKeyHandler
      ├─ UserRepository / UserAppService
      ▼
InitializeUsersDatabaseAsync()
      ├─ EnsureCreated + patch (Status/IsLocked/StudentId/UserPositions…)
      └─ drop bảng UserProfiles cũ nếu còn trong UsersDb
UserSeedService (retry ≤ 15 × 2s)
      └─ chờ Roles/Positions/Profiles sẵn sàng
      ▼
/health → CanConnectAsync(UsersDb)
```

### 2. Phân quyền API

| Hành động | Role |
|-----------|------|
| `POST verify` | Admin (Auth gọi với Internal Key / admin JWT) |
| List / paged / export / import / create / update / delete / sync-display | Admin |
| `GET /{id}` | Self hoặc Admin |
| `change-password` | Self hoặc Admin |

### 3. Mô hình dữ liệu

```
UsersDb
├── Users (AppUser)
│     ├─ Id Guid, Username/Email unique
│     ├─ PasswordHash (BCrypt), PasswordVersion
│     ├─ Status (0 Inactive / 1 Active), IsLocked, FailedLoginCount
│     ├─ RoleId → RolesService (int, không FK SQL)
│     ├─ StudentId? → StudentService (unique nếu không null)
│     ├─ FullName, Email (display)
│     └─ IsDeleted (soft delete)
└── UserPositions
      ├─ PK (UserId, PositionId)
      └─ PositionId → PositionsService
```

`CanLogin` = `!IsDeleted && !IsLocked && Status == Active` (computed, không map cột).

### 4. Verify credentials (Auth login)

```
POST /api/users/verify { username, password }
      ├─ user không có / sai MK → tăng FailedLoginCount
      │     ≥ 5 → IsLocked = true
      ├─ IsLocked / Status ≠ Active → từ chối
      └─ đúng → FailedLoginCount=0, LastLoginAt=UtcNow
            → UserDto (+ Role, Positions, PermissionCodes union)
```

AuthService dùng DTO này để phát JWT (role + permission + position claims).

### 5. Create / Update / Delete

```
POST Create
      ├─ Validate username/email unique, password ≥ 6, role active
      ├─ StudentId chỉ khi Role=Student + HV tồn tại + chưa gắn user khác
      ├─ ResolvePositionIds (manual ± AutoAssign theo RolePositionDefaults)
      │     Admin→DIRECTOR, Teacher→LECTURER, Student→LEARNER
      ├─ BCrypt hash + PasswordVersion mới
      └─ ProfilesApiClient.EnsureProfileAsync (best-effort)

PUT Update
      ├─ Partial fields; đổi Role → có thể clear StudentId nếu không còn Student
      ├─ IsActive? map → Status; unlock reset FailedLoginCount
      ├─ NewPassword → ApplyPasswordChange
      ├─ PositionIds / auto-assign khi đổi role
      └─ SyncBasic → Profiles (FullName/Email)

DELETE (soft)
      ├─ Không xóa chính mình
      ├─ Không xóa admin cuối cùng
      └─ SoftDeleteAsync (IsDeleted)
```

### 6. Map UserDto & permission

```
PermissionCodes = ∪(Role.Permissions.Code ∪ mỗi Position.Permissions.Code)
Positions      = Resolve(PositionIds) → Id, Code, Name, IsManagement
StudentCode/Name = StudentApi nếu có StudentId
IsActive (DTO) = Status==1 && !IsLocked   ← tương thích UI cũ
```

### 7. Seed mặc định

Khi `Count == 0`: tạo `admin` / `teacher` / `student` từ env `SEED_*` (fallback mật khẩu mẫu), gán role + position mặc định + ensure profile.

Khi DB đã có user: vẫn ensure profile + bổ sung position mặc định nếu user chưa có position.

### 8. Import / Export

**Headers:** `Username`, `Email`, `FullName`, `Role`, `Password`, `Status`, `PositionCodes`

- Tạo mới: Password bắt buộc; `PositionCodes` dạng `DIRECTOR;LECTURER`
- Status: `Active` / `Inactive` / `Locked` (hoặc byte)
- Export để trống cột Password

### 9. Liên kết chéo

```
Auth ──verify──► Users
Users ──ensure/sync-basic──► UserProfiles :5007
Users ──by-name/get──► Roles :5006
Users ──resolve──► Positions :5009
Users ──get──► Student :5001 (optional link)
UserProfiles ──PATCH display──► Users (khi upsert hồ sơ)
```

### 10. Phân loại lỗi

| Trường hợp | HTTP |
|------------|------|
| Verify sai / khóa / inactive | `401` |
| Không phải Admin / không phải self | `403` |
| Không tìm thấy user | `404` |
| Validate / xóa admin cuối / xóa chính mình | `400` |
| Verify exception nội bộ | `500` |
| Health DB lỗi | `503` |

---

## Chi tiết từng file & biến / trường

### `Program.cs`
4 HttpClient; seed retry; `/health`.

### `Controllers/UsersController.cs`
| Action | Việc |
|--------|------|
| `Verify` | Auth login |
| CRUD / paged / IO | Admin |
| `ChangePassword` | Self/Admin |
| `SyncDisplay` | Profiles → Users display |
| `Delete` | Soft + guard |

### `Entities/AppUser.cs` / `UserPosition.cs`
Xem mục mô hình; `UserStatuses.Inactive=0`, `Active=1`.

### `Dto/UserDtos.cs`
`CreateUserDto.AutoAssignPositions` mặc định `true`; `UpdateUserDto` partial.

### `Data/*`
Unique Username/Email/StudentId; cascade UserPositions; bootstrap patch legacy.

### `Repositories/UserRepository.cs`
Soft delete filter; `SetPositionsAsync` replace; unique/exists helpers; `CountByRoleIdAsync`.

### `Services/UserAppService.cs`
| Thành viên | Việc |
|------------|------|
| `MaxFailedLogins = 5` | Khóa tài khoản |
| `VerifyCredentialsAsync` | BCrypt + lock |
| `Create/Update/Delete` | Nghiệp vụ chính |
| `ResolvePositionIdsAsync` | Manual + RolePositionDefaults |
| `MapToDtoAsync` | Union permissions |
| Import/Export | Tabular |

### `Services/UserSeedService.cs`
`SEED_ADMIN_*` / `SEED_TEACHER_*` / `SEED_STUDENT_*`; gán DIRECTOR/LECTURER/LEARNER.

### `Messaging/*`
Roles (by id/name + permissions), Positions (resolve/by codes), Profiles (ensure/sync-basic), Student (get by id / list).

### `Properties/launchSettings.json`
`http://localhost:5005`.

Chi tiết kiến trúc chung: [`../README.md`](../README.md).
