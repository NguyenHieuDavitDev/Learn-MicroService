# AuthService

Đăng nhập, JWT, refresh token, quản lý phiên. Port **5004** → **AuthDb**. Gateway: `/api/auth`.

Phụ thuộc: `UsersService` (`:5005`) — verify mật khẩu / profile / đổi MK; **Redis** — blacklist `jti` khi revoke.

## Luồng tổng

`AuthController` → `IAuthAppService` / `AuthAppService` → `IAuthTokenRepository` → `AuthDbContext` → `AuthDb`.  
Phát token: `IJwtTokenService` / `JwtTokenService` (Singleton).  
Verify / đổi MK: `IUsersApiClient` → UsersService.  
Thu hồi access: `IJwtRevocationStore` → Redis.

---

## 1. Phân tích Class Diagram

Ký hiệu visibility: `+` public · `-` private · `#` protected · `~` internal · «interface» / «record» / «static».  
`$` = static · `*` = extension method.

### 1.0 Cấu trúc thư mục ↔ lớp

```text
AuthService/
├── Program.cs                         ← Composition root (DI + middleware + /health)
├── AuthService.csproj                 ← net10.0, EF SQL Server, Shared
├── appsettings.json                   ← Logging / AllowedHosts
├── Controllers/
│   └── AuthController.cs              ← AuthController
├── Data/
│   ├── AuthDbContext.cs               ← AuthDbContext
│   └── DatabaseBootstrap.cs           ← DatabaseBootstrap «static»
├── Dto/
│   └── AuthDtos.cs                    ← Login/Refresh/Profile/Session DTOs
├── Entities/
│   └── AuthToken.cs                   ← AuthToken
├── Messaging/
│   └── UsersApiClient.cs              ← ExternalUserDto, IUsersApiClient, UsersApiClient
├── Properties/
│   └── launchSettings.json            ← profile http :5004
├── Repositories/
│   ├── IAuthTokenRepository.cs        ← IAuthTokenRepository «interface»
│   └── AuthTokenRepository.cs         ← AuthTokenRepository
└── Services/
    ├── AuthAppService.cs              ← IAuthAppService, AuthAppService
    └── JwtTokenService.cs             ← IJwtTokenService, JwtTokenService
```

| Thư mục / File | Stereotype UML | Vai trò |
|----------------|----------------|---------|
| `Program.cs` | «composition root» | Wiring DI, pipeline, health |
| `Controllers/` | Presentation | HTTP + claims helpers |
| `Services/` | Application + Token factory | Nghiệp vụ phiên / JWT |
| `Repositories/` | Persistence | CRUD / revoke `AuthToken` |
| `Data/` | Infrastructure EF | DbContext + bootstrap (kèm drop legacy schema) |
| `Entities/` | Domain model | `AuthToken` (phiên) |
| `Dto/` | Data Transfer | Request/response auth |
| `Messaging/` | Anti-corruption | HTTP UsersService (verify / profile / đổi MK) |
| `Properties/` | Runtime config | Port 5004 |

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

    class AuthController {
        -IAuthAppService _auth
        +Login(LoginRequestDto) IActionResult
        +Refresh(RefreshTokenRequestDto) IActionResult
        +Me() IActionResult
        +ChangePassword(ChangePasswordRequestDto) IActionResult
        +Logout() IActionResult
        +LogoutAll(bool) IActionResult
        +GetSessions(Guid?) IActionResult
        +RevokeSession(Guid) IActionResult
        -GetUserId() Guid?
        -GetTokenId() Guid?
        -GetBearerToken() string?
    }

    class IAuthAppService {
        <<interface>>
        +LoginAsync(LoginRequestDto)
        +RefreshAsync(RefreshTokenRequestDto)
        +GetCurrentUserAsync(Guid)
        +ChangePasswordAsync(Guid, ChangePasswordRequestDto)
        +LogoutAsync(Guid, Guid?, string?)
        +LogoutAllAsync(Guid, Guid?)
        +RevokeSessionAsync(Guid, Guid, bool)
        +GetSessionsAsync(Guid, Guid?, Guid?, bool)
    }

    class AuthAppService {
        -IUsersApiClient _users
        -IJwtTokenService _jwt
        -IAuthTokenRepository _tokens
        -IJwtRevocationStore _revocation
        -JwtSettings _jwtSettings
        -IssueSessionAsync(ExternalUserDto)
        -RevokeTokenInternalAsync(AuthToken)
        -ToProfile(ExternalUserDto) UserProfileDto$
    }

    class IJwtTokenService {
        <<interface>>
        +CreateAccessToken(ExternalUserDto, Guid)
        +CreateRefreshToken() string
        +GetRefreshExpiry() DateTime
    }

    class JwtTokenService {
        +PermissionClaimType string$
        +PositionClaimType string$
        -JwtSettings _settings
    }

    class IAuthTokenRepository {
        <<interface>>
        +GetByIdAsync(Guid)
        +GetByRefreshTokenAsync(string)
        +GetByAccessTokenAsync(string)
        +GetByUserIdAsync(Guid, bool)
        +AddAsync(AuthToken)
        +UpdateAsync(AuthToken)
        +RevokeAsync(AuthToken)
        +RevokeAllForUserAsync(Guid, Guid?)
    }

    class AuthTokenRepository {
        -AuthDbContext _db
    }

    class AuthToken {
        +Guid Id
        +Guid UserId
        +string AccessToken
        +string RefreshToken
        +DateTime ExpiredAt
        +DateTime? RevokedAt
        +DateTime CreatedAt
        +bool IsActive
    }

    class AuthDbContext {
        +DbSet~AuthToken~ AuthTokens
        #OnModelCreating(ModelBuilder)
    }

    class DatabaseBootstrap {
        <<static>>
        +ServiceDatabase Database$
        +string DatabaseName$
        +AddAuthDatabase()*
        +InitializeAuthDatabaseAsync()*
    }

    class IUsersApiClient {
        <<interface>>
        +VerifyCredentialsAsync(string, string)
        +GetByIdAsync(Guid)
        +ChangePasswordAsync(Guid, string, string)
    }

    class UsersApiClient {
        -HttpClient _http
        -ReadErrorMessageAsync(HttpResponseMessage)$
    }

    class ExternalUserDto {
        <<record>>
        +Guid Id
        +string Username
        +string Role
        +byte Status
        +bool IsLocked
        +bool IsActive
        +IReadOnlyList~string~ PermissionCodes
    }

    class IJwtRevocationStore {
        <<interface>>
        <<Shared>>
        +RevokeAsync(string, TimeSpan)
    }

    class JwtSettings {
        <<Shared>>
        +string Secret
        +int ExpiryMinutes
        +int RefreshExpiryDays
    }

    Program ..> AuthController : maps
    Program ..> DatabaseBootstrap : registers / initializes
    Program ..> IAuthAppService : DI Scoped
    Program ..> IAuthTokenRepository : DI Scoped
    Program ..> IJwtTokenService : DI Singleton
    Program ..> IUsersApiClient : HttpClient DI
    AuthController --> IAuthAppService : dependency
    IAuthAppService <|.. AuthAppService : realization
    AuthAppService --> IUsersApiClient : verify / profile
    AuthAppService --> IJwtTokenService : issue tokens
    AuthAppService --> IAuthTokenRepository : persist session
    AuthAppService --> IJwtRevocationStore : blacklist jti
    AuthAppService --> JwtSettings : TTL revoke
    AuthAppService ..> AuthToken : creates / revokes
    IJwtTokenService <|.. JwtTokenService : realization
    JwtTokenService --> JwtSettings : reads
    JwtTokenService ..> ExternalUserDto : claims source
    IAuthTokenRepository <|.. AuthTokenRepository : realization
    AuthTokenRepository --> AuthDbContext : uses
    AuthDbContext "1" --> "*" AuthToken : manages
    DatabaseBootstrap ..> AuthDbContext : configures
    IUsersApiClient <|.. UsersApiClient : realization
    UsersApiClient ..> ExternalUserDto : deserializes
```

### 1.2 Quan hệ tổng hợp (UML)

| Quan hệ (UML) | Từ → Đến | Ý nghĩa |
|---------------|----------|---------|
| **Dependency** | `Program` → service/repo/client | Composition root |
| **Dependency** | `AuthController` → `IAuthAppService` | Ủy thác nghiệp vụ |
| **Realization** | `AuthAppService` → `IAuthAppService` | Application layer |
| **Realization** | `JwtTokenService` → `IJwtTokenService` | Token factory (Singleton) |
| **Realization** | `AuthTokenRepository` → `IAuthTokenRepository` | Persistence |
| **Realization** | `UsersApiClient` → `IUsersApiClient` | HTTP UsersService |
| **Association (EF)** | `AuthDbContext` → `AuthToken` | 1 context · N phiên |
| **Dependency** | `AuthAppService` → `IJwtRevocationStore` | Redis blacklist `jti` |
| **Dependency** | `AuthAppService` / `JwtTokenService` → `JwtSettings` | Issuer/Secret/TTL |
| **Dependency logic** | `AuthToken.UserId` → `User.Id` | Cross-service, không FK SQL |
| **Generalization** | `AuthController` → `ControllerBase` | ASP.NET MVC |
| **Generalization** | `AuthDbContext` → `DbContext` | EF Core |

---

### 1.3 `Program.cs` — Composition root

| Mục | Nội dung |
|-----|----------|
| **Stereotype** | «composition root» |
| **File** | `Program.cs` |

| Nhóm | Thành phần |
|------|------------|
| Config | `EnvLoader.Load()`, `WebApplication.CreateBuilder` |
| HTTP | `AddControllers` + camelCase, `AddOpenApi` |
| Auth/CORS | `AddSharedJwtAuthentication`, `AddFrontendCors` |
| Data | `AddAuthDatabase` → `AuthDbContext` |
| Messaging | `AddHttpClient<IUsersApiClient, UsersApiClient>` + `InternalServiceKeyHandler` |
| App DI | `AddScoped<IAuthTokenRepository, AuthTokenRepository>` |
| App DI | `AddScoped<IAuthAppService, AuthAppService>` |
| Token | `AddSingleton<IJwtTokenService, JwtTokenService>` |
| Startup | `InitializeAuthDatabaseAsync()` (có drop legacy `RefreshToken` varchar(max)) |
| Pipeline | CORS → Authentication → Authorization → Controllers |
| Health | `GET /health` → `AuthDbContext.CanConnectAsync` |

| File cấu hình | Nội dung |
|---------------|----------|
| `Properties/launchSettings.json` | `http://localhost:5004` |
| `appsettings.json` | Logging; JWT/SQL/Redis từ env |

---

### 1.4 `Controllers/` — `AuthController`

| Mục | Nội dung |
|-----|----------|
| **Class Name** | `AuthController` |
| **Namespace** | `AuthService.Controllers` |
| **Kế thừa** | `ControllerBase` |
| **Route** | `api/[controller]` → `api/auth` |

**Thuộc tính**

| Visibility | Tên | Kiểu |
|------------|-----|------|
| `-` private readonly | `_auth` | `IAuthAppService` |

**Phương thức**

| Visibility | Signature | Route / Auth | Vai trò |
|------------|-----------|--------------|---------|
| `+` | `Login(LoginRequestDto)` | `POST login` · Anonymous | 401 nếu sai MK |
| `+` | `Refresh(RefreshTokenRequestDto)` | `POST refresh` · Anonymous | Rotation refresh |
| `+` | `Me()` | `GET me` · Authorize | Profile từ Users |
| `+` | `ChangePassword(ChangePasswordRequestDto)` | `POST change-password` | Đổi MK + revoke all |
| `+` | `Logout()` | `POST logout` | Revoke phiên hiện tại |
| `+` | `LogoutAll(bool keepCurrent)` | `POST logout-all` | Revoke hàng loạt |
| `+` | `GetSessions(Guid? userId)` | `GET sessions` | Self / Admin |
| `+` | `RevokeSession(Guid sessionId)` | `POST sessions/{id}/revoke` | Self / Admin |
| `-` | `GetUserId()` | — | `sub` / `NameIdentifier` |
| `-` | `GetTokenId()` | — | claim `jti` |
| `-` | `GetBearerToken()` | — | cắt `Authorization: Bearer` |

**Mối quan hệ:** Dependency → `IAuthAppService`, DTOs, `AppRoles.Admin`. Không gọi Repo/DbContext.

---

### 1.5 `Services/` — Application & Token factory

#### `IAuthAppService` / `AuthAppService`

**Thuộc tính**

| Visibility | Tên | Kiểu | Ghi chú |
|------------|-----|------|---------|
| `-` | `_users` | `IUsersApiClient` | Verify / profile / đổi MK |
| `-` | `_jwt` | `IJwtTokenService` | Phát access + refresh |
| `-` | `_tokens` | `IAuthTokenRepository` | Persist phiên |
| `-` | `_revocation` | `IJwtRevocationStore` | Redis blacklist |
| `-` | `_jwtSettings` | `JwtSettings` | TTL khi revoke |

**Phương thức public**

| Visibility | Signature | Kết quả |
|------------|-----------|---------|
| `+` | `LoginAsync` | `(LoginResponseDto?, string?)` |
| `+` | `RefreshAsync` | `(RefreshTokenResponseDto?, string?)` |
| `+` | `GetCurrentUserAsync` | `(UserProfileDto?, string?)` |
| `+` | `ChangePasswordAsync` | Đổi MK → `LogoutAll` mọi phiên |
| `+` | `LogoutAsync` | Idempotent nếu không còn token |
| `+` | `LogoutAllAsync` | `(int Revoked, string?)` + blacklist từng jti |
| `+` | `RevokeSessionAsync` | Self hoặc Admin |
| `+` | `GetSessionsAsync` | `List<AuthSessionDto>` |

**Phương thức private**

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `-` | `IssueSessionAsync(ExternalUserDto)` | New `tokenId` → JWT + refresh → `AddAsync` |
| `-` | `RevokeTokenInternalAsync(AuthToken)` | DB revoke + Redis TTL |
| `-` static | `ToProfile(ExternalUserDto)` | Map → `UserProfileDto` + positions |

#### `IJwtTokenService` / `JwtTokenService` (Singleton)

| Visibility | Thành viên | Vai trò |
|------------|------------|---------|
| `+` const | `PermissionClaimType = "permission"` | Claim quyền |
| `+` const | `PositionClaimType = "position"` | Claim chức vụ |
| `-` | `_settings` | `JwtSettings` |
| `+` | `CreateAccessToken(user, tokenId)` | HMAC-SHA256; claims `sub`, `jti`, role, permission*, position* |
| `+` | `CreateRefreshToken()` | 64 bytes RNG → Base64 |
| `+` | `GetRefreshExpiry()` | `UtcNow + RefreshExpiryDays` |

---

### 1.6 `Repositories/` — Persistence

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `+` | `GetByIdAsync(Guid)` | Theo `jti` |
| `+` | `GetByRefreshTokenAsync(string)` | Lookup refresh opaque |
| `+` | `GetByAccessTokenAsync(string)` | Fallback logout |
| `+` | `GetByUserIdAsync(Guid, bool activeOnly)` | List phiên; sort `CreatedAt` desc |
| `+` | `AddAsync` / `UpdateAsync` | Persist |
| `+` | `RevokeAsync(AuthToken)` | Set `RevokedAt` nếu chưa |
| `+` | `RevokeAllForUserAsync(Guid, Guid? except)` | Bulk revoke active |

`AuthTokenRepository` inject `- AuthDbContext _db`.

---

### 1.7 `Data/` — EF Core

#### `AuthDbContext`

| Mapping | Giá trị |
|---------|---------|
| Table | `AuthTokens` |
| PK | `Id` |
| AccessToken | `varchar(max)` required (không index) |
| RefreshToken | max 255, non-unicode, **có index** |
| Indexes | `UserId`, `RefreshToken` |
| Ignore | `IsActive` (computed) |
| datetime | `ExpiredAt` / `RevokedAt` / `CreatedAt` → `datetime2(7)` |

#### `DatabaseBootstrap`

| Thành viên | Vai trò |
|------------|---------|
| `Database` / `DatabaseName` | `ServiceDatabase.Auth` / `AuthDb` |
| `AddAuthDatabase*` | Đăng ký EF |
| `InitializeAuthDatabaseAsync*` | Drop bảng legacy nếu `RefreshToken` varchar(max) → `EnsureCreated` |

---

### 1.8 `Entities/` — `AuthToken`

| Visibility | Tên | Kiểu | Ghi chú |
|------------|-----|------|---------|
| `+` | `Id` | `Guid` | = `jti` trong access JWT |
| `+` | `UserId` | `Guid` | FK logic → Users |
| `+` | `AccessToken` | `string` | JWT đầy đủ |
| `+` | `RefreshToken` | `string` | Opaque Base64 |
| `+` | `ExpiredAt` | `DateTime` | Hết hạn **refresh** |
| `+` | `RevokedAt` | `DateTime?` | null = chưa thu hồi |
| `+` | `CreatedAt` | `DateTime` | UTC |
| `+` | `IsActive` | `bool` computed | `RevokedAt == null && ExpiredAt > UtcNow` |

---

### 1.9 `Dto/` — Data Transfer Objects

| Class | Attributes chính | Vai trò |
|-------|------------------|---------|
| `LoginRequestDto` | Username, Password | Input login |
| `LoginResponseDto` | Access/Refresh/TokenId/Expires… + User; `+ Token` | Output login |
| `RefreshTokenRequestDto` | RefreshToken | Input refresh |
| `RefreshTokenResponseDto` | Access/Refresh/TokenId/Expires…; `+ Token` | Output refresh |
| `ChangePasswordRequestDto` | CurrentPassword, NewPassword | Input đổi MK |
| `UserPositionDto` | Id, Code, Name, IsManagement | Nested profile |
| `UserProfileDto` | Profile + Positions + PermissionCodes; `+ IsActive` | Me / Login |
| `AuthSessionDto` | Id, UserId, CreatedAt, ExpiredAt, RevokedAt, IsCurrent, IsActive | List sessions |

```
LoginResponseDto ◆── UserProfileDto ◆── UserPositionDto
ExternalUserDto ──maps──▷ UserProfileDto
AuthToken ──maps──▷ AuthSessionDto
```

---

### 1.10 `Messaging/` — Users HTTP client

| Visibility | Signature | HTTP |
|------------|-----------|------|
| `+` | `VerifyCredentialsAsync(username, password)` | `POST api/users/verify` → `(User?, Error?)` |
| `+` | `GetByIdAsync(Guid)` | `GET api/users/{id}` |
| `+` | `ChangePasswordAsync(id, current, new)` | `POST …/change-password` |
| `-` static | `ReadErrorMessageAsync` | Parse `{ message }` |

Records kèm: `ExternalUserDto`, `ExternalUserPositionDto`, `VerifyCredentialsRequest`, `ChangePasswordRequest`.

Base URL: `USERS_SERVICE_URL` / `:5005`. Handler: `InternalServiceKeyHandler`.

---

### 1.11 Shared phụ thuộc (ngoài project)

| Type | Quan hệ |
|------|---------|
| `IJwtRevocationStore` | Blacklist `jti` trên Redis |
| `JwtSettings` | Secret / Issuer / Audience / Expiry |
| `InternalServiceKeyHandler` | Header khi gọi Users |
| `AppRoles` | Check Admin cho sessions |

---

### 1.12 Ma trận lớp × thư mục

| Class | Thư mục | DI | Quan hệ then chốt |
|-------|---------|-----|-------------------|
| `Program` | root | entry | wires tất cả |
| `AuthController` | Controllers | Scoped | → AppService |
| `AuthAppService` | Services | Scoped | → Users, JWT, Repo, Redis |
| `JwtTokenService` | Services | **Singleton** | → JwtSettings |
| `AuthTokenRepository` | Repositories | Scoped | → DbContext |
| `AuthDbContext` | Data | Scoped | → AuthToken |
| `DatabaseBootstrap` | Data | static | → DbContext |
| `AuthToken` | Entities | — | domain phiên |
| Auth DTOs | Dto | — | API boundary |
| `UsersApiClient` | Messaging | Typed HttpClient | → UsersService |

---

## 2. Phân tích thiết kế dữ liệu

### 2.1 Lược đồ quan hệ

```mermaid
erDiagram
    AUTH_TOKENS {
        uniqueidentifier Id PK
        uniqueidentifier UserId
        varchar_max AccessToken
        varchar_255 RefreshToken
        datetime2 ExpiredAt
        datetime2 RevokedAt
        datetime2 CreatedAt
    }

    USERS_LOGICAL {
        uniqueidentifier Id PK
        string Username
        string Role
        byte Status
        bool IsLocked
    }

    REDIS_REVOCATION {
        string jti PK
        timespan TTL
    }

    USERS_LOGICAL ||--o{ AUTH_TOKENS : "UserId logic"
    AUTH_TOKENS ||--o| REDIS_REVOCATION : "jti = Id khi revoke"
```

### 2.2 Index & ràng buộc

| Index / Rule | Mục đích |
|--------------|----------|
| PK `Id` | = `jti` access JWT |
| Index `UserId` | List / logout-all theo user |
| Index `RefreshToken` | Lookup O(1) khi refresh |
| Không index `AccessToken` | `varchar(max)` — lookup chỉ fallback logout |
| `IsActive` | Computed, **EF Ignore** |

### 2.3 Nhất quán cross-service

- AuthDb chỉ sở hữu **phiên**; UsersDb sở hữu **tài khoản/mật khẩu**.
- Xóa User không cascade AuthTokens → phiên mồ côi (refresh fail khi `GetById` user null/inactive).
- Đổi MK → Auth thu hồi mọi phiên + blacklist Redis.
- Redis và AuthDb phải đồng bộ khi revoke: DB chặn refresh; Redis chặn access JWT còn hạn.

---

## 3. Phân tích bảo mật và phân quyền

### 3.1 Ma trận quyền

| Hành động | Anonymous | User đã login | Admin |
|-----------|-----------|---------------|-------|
| Login / Refresh | Có | — | — |
| Me / ChangePassword / Logout / LogoutAll | — | Self | Self |
| GET sessions | — | Self | Self hoặc `?userId=` |
| Revoke session | — | Phiên của mình | Mọi phiên |
| Health | Có | — | — |

### 3.2 Cơ chế bảo vệ

```text
Access JWT (HMAC-SHA256)
  ├─ chữ ký + issuer/audience + exp
  └─ jti ∈ Redis? → 401 nếu đã revoke

Refresh opaque (Base64 64 bytes)
  ├─ lookup AuthTokens.RefreshToken
  ├─ RevokedAt / ExpiredAt
  └─ rotation: revoke cũ → issue mới (một lần dùng)
```

### 3.3 Rủi ro / ghi chú

1. **Access token lưu nguyên văn trong DB** (`varchar(max)`) — tăng bề mặt lộ nếu DB bị đọc; chỉ cần cho fallback logout theo bearer.
2. **Logout idempotent** — không tìm thấy token vẫn 200 (tránh leak trạng thái).
3. **GetSessions/Revoke trả 400** (không 403) khi thiếu quyền — API hiện tại.
4. **JwtTokenService Singleton** — chỉ đọc `JwtSettings`; an toàn thread-safe.
5. **TTL Redis** = max(refresh remaining, access window) — access có thể sống đến `ExpiryMinutes` nếu không blacklist kịp.

Khuyến nghị: không lưu full access JWT nếu không bắt buộc; hash refresh token at-rest; trả 403 chuẩn HTTP cho lỗi quyền.

---

## 4. Các sơ đồ Trình tự — Sequence Diagram

### 4.1 Đăng nhập (`POST /api/auth/login`)

```mermaid
sequenceDiagram
    autonumber
    actor User as Người dùng / Frontend
    participant GW as Gateway :5000
    participant AC as AuthController
    participant AS as AuthAppService
    participant UC as UsersApiClient
    participant US as UsersService :5005
    participant JWT as JwtTokenService
    participant Repo as AuthTokenRepository
    participant DB as AuthDb

    User->>GW: POST /api/auth/login {username, password}
    GW->>AC: forward
    AC->>AS: LoginAsync(dto)
    AS->>UC: VerifyCredentialsAsync(username, password)
    UC->>US: POST api/users/verify (+ Internal Key)
    alt Sai mật khẩu / user khóa
        UC-->>AS: (null, error)
        AC-->>User: 401 Unauthorized
    else Hợp lệ
        UC-->>AS: (user, null)
        AS->>JWT: CreateAccessToken(user, tokenId)
        AS->>JWT: CreateRefreshToken() / GetRefreshExpiry()
        AS->>Repo: AddAsync(AuthToken)
        Repo->>DB: INSERT AuthTokens
        AS-->>AC: LoginResponseDto
        AC-->>User: 200 {accessToken, refreshToken, tokenId, user}
    end
```

### 4.2 Làm mới token (`POST /api/auth/refresh`)

```mermaid
sequenceDiagram
    autonumber
    actor Client
    participant AC as AuthController
    participant AS as AuthAppService
    participant Repo as AuthTokenRepository
    participant UC as UsersApiClient
    participant JWT as JwtTokenService
    participant Redis as IJwtRevocationStore

    Client->>AC: POST refresh {refreshToken}
    AC->>AS: RefreshAsync(dto)
    AS->>Repo: GetByRefreshTokenAsync
    alt Không tìm thấy / đã revoke / hết hạn / user inactive
        AS-->>Client: 401
    else Token còn hiệu lực
        AS->>UC: GetByIdAsync(userId)
        AS->>AS: RevokeTokenInternalAsync(existing)
        AS->>Repo: RevokeAsync
        AS->>Redis: RevokeAsync(jti, ttl)
        AS->>JWT: IssueSession (cặp mới)
        AS->>Repo: AddAsync(AuthToken mới)
        AS-->>Client: 200 RefreshTokenResponseDto
    end
```

### 4.3 Đăng xuất phiên hiện tại (`POST /api/auth/logout`)

```mermaid
sequenceDiagram
    autonumber
    actor Client
    participant AC as AuthController
    participant AS as AuthAppService
    participant Repo as AuthTokenRepository
    participant Redis as IJwtRevocationStore

    Client->>AC: POST logout + Bearer JWT
    AC->>AC: GetUserId / GetTokenId / GetBearerToken
    AC->>AS: LogoutAsync(userId, tokenId, accessToken)
    AS->>Repo: GetByIdAsync(jti) [fallback GetByAccessToken]
    alt Token thuộc user khác
        AS-->>AC: 400
    else OK hoặc không còn token (idempotent)
        AS->>Repo: RevokeAsync
        AS->>Redis: RevokeAsync(jti, ttl)
        AC-->>Client: 200 Đã đăng xuất
    end
```

### 4.4 Hồ sơ hiện tại (`GET /api/auth/me`)

```mermaid
sequenceDiagram
    autonumber
    actor Client
    participant AC as AuthController
    participant AS as AuthAppService
    participant UC as UsersApiClient
    participant US as UsersService

    Client->>AC: GET /me + Bearer JWT
    AC->>AC: GetUserId() từ claim sub
    alt Không parse được userId
        AC-->>Client: 401
    else Có userId
        AC->>AS: GetCurrentUserAsync(userId)
        AS->>UC: GetByIdAsync(userId)
        UC->>US: GET api/users/{id}
        alt Không tìm thấy
            AC-->>Client: 404
        else Có
            AS->>AS: ToProfile(ExternalUserDto)
            AC-->>Client: 200 UserProfileDto
        end
    end
```

### 4.5 Đổi mật khẩu (`POST /api/auth/change-password`)

```mermaid
sequenceDiagram
    autonumber
    actor Client
    participant AC as AuthController
    participant AS as AuthAppService
    participant UC as UsersApiClient
    participant Repo as AuthTokenRepository
    participant Redis as IJwtRevocationStore

    Client->>AC: POST change-password {current, new}
    AC->>AS: ChangePasswordAsync(userId, dto)
    AS->>UC: ChangePasswordAsync → UsersService
    alt Sai mật khẩu cũ
        AS-->>Client: 400
    else Thành công
        AS->>AS: LogoutAllAsync(userId, except=null)
        AS->>Repo: RevokeAllForUserAsync
        loop mỗi phiên active
            AS->>Redis: RevokeAsync(jti, ttl)
        end
        AS-->>Client: 200 UserProfileDto
        Note over Client: Mọi thiết bị phải đăng nhập lại
    end
```

### 4.6 Logout tất cả & quản lý session

```mermaid
sequenceDiagram
    autonumber
    actor User
    participant AC as AuthController
    participant AS as AuthAppService
    participant Repo as AuthTokenRepository
    participant Redis as IJwtRevocationStore

    alt Logout-all
        User->>AC: POST logout-all?keepCurrent=
        AC->>AS: LogoutAllAsync(userId, exceptTokenId?)
        AS->>Repo: GetByUserIdAsync(activeOnly) + RevokeAllForUserAsync
        AS->>Redis: blacklist từng jti
        AC-->>User: 200 {revoked}
    else List sessions
        User->>AC: GET sessions?userId=
        AC->>AS: GetSessionsAsync(..., isAdmin)
        AS->>Repo: GetByUserIdAsync(activeOnly=false)
        AS-->>User: 200 List AuthSessionDto
    else Revoke one
        User->>AC: POST sessions/{id}/revoke
        AC->>AS: RevokeSessionAsync(userId, sessionId, isAdmin)
        AS->>Repo: GetByIdAsync + RevokeTokenInternalAsync
        AS->>Redis: RevokeAsync(jti)
        AC-->>User: 200
    end
```

---

## 5. Sơ đồ Hoạt động — Activity Diagram

### 5.1 Luồng đăng nhập

```mermaid
flowchart TD
    A([Bắt đầu: Login]) --> B{Username/Password<br/>không rỗng?}
    B -->|Không| Z1([401 lỗi validate])
    B -->|Có| C[UsersApiClient.VerifyCredentials]
    C --> D{Verify OK & user active?}
    D -->|Không| Z1
    D -->|Có| E[Sinh Guid tokenId]
    E --> F[CreateAccessToken]
    F --> G[CreateRefreshToken + GetRefreshExpiry]
    G --> H[Lưu AuthToken vào AuthDb]
    H --> I[Map ExternalUser → UserProfileDto]
    I --> J([200 LoginResponseDto])
```

### 5.2 Luồng đổi mật khẩu + thu hồi phiên

```mermaid
flowchart TD
    A([ChangePassword]) --> B{JWT hợp lệ?}
    B -->|Không| Z0([401])
    B -->|Có| C[Đọc userId từ claims]
    C --> D[UsersApiClient.ChangePassword]
    D --> E{Đổi MK thành công?}
    E -->|Không| Z1([400])
    E -->|Có| F[RevokeAllForUserAsync]
    F --> G[Blacklist mọi jti trên Redis]
    G --> H([200 UserProfileDto — mọi phiên chết])
```

### 5.3 Luồng xem / thu hồi session

```mermaid
flowchart TD
    A([GET sessions / POST revoke]) --> B{Đã xác thực?}
    B -->|Không| Z0([401])
    B -->|Có| C{forUserId khác self?}
    C -->|Có & không Admin| Z1([400 Không có quyền])
    C -->|Self hoặc Admin| D{Loại thao tác?}
    D -->|List| E[GetByUserIdAsync → AuthSessionDto]
    E --> F([200 danh sách])
    D -->|Revoke| G[GetByIdAsync sessionId]
    G --> H{Tồn tại & quyền OK?}
    H -->|Không| Z2([400])
    H -->|Có| I[RevokeTokenInternalAsync]
    I --> J([200 Đã thu hồi])
```

---

## 6. Sơ đồ Trạng thái — State Machine Diagram (`AuthToken`)

```mermaid
stateDiagram-v2
    [*] --> Creating: IssueSessionAsync<br/>(Login / Refresh)

    Creating --> Active: INSERT AuthTokens<br/>RevokedAt = null<br/>ExpiredAt > UtcNow

    Active --> Revoked: Logout / LogoutAll /<br/>RevokeSession / Refresh cũ /<br/>ChangePassword
    note right of Revoked
      RevokedAt = UtcNow
      jti → Redis blacklist
    end note

    Active --> Expired: ExpiredAt ≤ UtcNow
    note right of Expired
      Refresh bị từ chối
      Access có thể còn sống
      đến ExpiryMinutes hoặc blacklist
    end note

    Revoked --> [*]
    Expired --> [*]

    state Active {
        [*] --> Usable
        Usable --> Usable: GET /me, API có JWT
        Usable --> Refreshing: POST /refresh
    }

    Refreshing --> [*]: phiên cũ Revoked<br/>phiên mới Creating
```

| Trạng thái | Điều kiện | Hành vi |
|------------|-----------|---------|
| **Creating** | Đang cấp cặp token | Chưa/vừa persist |
| **Active** | `IsActive == true` | Dùng access; refresh được |
| **Revoked** | `RevokedAt != null` | Refresh fail; JWT bị Redis chặn |
| **Expired** | `ExpiredAt ≤ UtcNow` | Refresh fail |

---

## 7. Sơ đồ Triển khai — Deployment Diagram

```mermaid
flowchart TB
    subgraph ClientNode["Nút Client"]
        Browser["Web / SPA Frontend"]
    end

    subgraph EdgeNode["Nút Edge"]
        GW["Gateway YARP :5000<br/>/api/auth/**"]
    end

    subgraph AppNodes["Nút Application"]
        Auth["AuthService :5004"]
        Users["UsersService :5005"]
    end

    subgraph DataNodes["Nút Data"]
        AuthDb[("SQL Server · AuthDb<br/>AuthTokens")]
        UsersDb[("UsersDb")]
        Redis[("Redis · JWT Revocation")]
    end

    Browser -->|JWT / credentials| GW --> Auth
    Auth -->|"HTTP + Internal Key"| Users
    Auth -->|EF Core| AuthDb
    Auth -->|IJwtRevocationStore| Redis
    Users --> UsersDb
```

| Node | Trách nhiệm |
|------|-------------|
| Gateway `:5000` | Route + edge JWT |
| AuthService `:5004` | Phiên / JWT / refresh |
| UsersService `:5005` | Verify MK / profile |
| AuthDb | `AuthTokens` |
| Redis | Blacklist `jti` |

Khác các CRUD service: AuthService **có Redis** cho revocation.

---

## 8. Sơ đồ Thành phần — Component Diagram

```mermaid
flowchart TB
    subgraph Ext["External"]
        FE[Frontend]
        GW[Gateway]
        US[UsersService]
        Redis[(Redis)]
        SQL[(AuthDb)]
    end

    subgraph AuthService["«component» AuthService"]
        API["API · AuthController"]
        App["Application · AuthAppService"]
        Tok["Token · JwtTokenService"]
        Msg["Messaging · UsersApiClient"]
        Dal["Persistence · AuthTokenRepository / AuthDbContext"]
        Dto["Contracts · AuthDtos"]
    end

    subgraph SharedComp["«component» Shared"]
        JwtAuth[JWT Middleware / JwtSettings]
        Rev[IJwtRevocationStore]
        KeyH[InternalServiceKeyHandler]
    end

    FE --> GW --> API
    API --> App
    API -.-> Dto
    App --> Tok
    App --> Msg
    App --> Dal
    App --> Rev
    Msg --> KeyH --> US
    Dal --> SQL
    Tok -.-> JwtAuth
    GW -.-> JwtAuth
    Rev --> Redis
```

---

## 9. Sơ đồ Đối tượng — Object Diagram (sau login)

```mermaid
classDiagram
    direction LR

    class loginReq {
        <<object : LoginRequestDto>>
        Username = "admin"
        Password = "***"
    }

    class authSvc {
        <<object : AuthAppService>>
        _users / _jwt / _tokens / _revocation
    }

    class jwtSvc {
        <<object : JwtTokenService>>
        ExpiryMinutes = 60
        RefreshExpiryDays = 7
    }

    class extUser {
        <<object : ExternalUserDto>>
        Username = "admin"
        Role = "Admin"
        Status = 1
        IsLocked = false
    }

    class token1 {
        <<object : AuthToken>>
        Id = f47ac10b-...
        ExpiredAt = t0+7d
        RevokedAt = null
        IsActive = true
    }

    class loginRes {
        <<object : LoginResponseDto>>
        TokenId = f47ac10b-...
        User = profile1
    }

    class profile1 {
        <<object : UserProfileDto>>
        Username = "admin"
        IsActive = true
    }

    class sessionDto {
        <<object : AuthSessionDto>>
        IsCurrent = true
        IsActive = true
    }

    loginReq --> authSvc : LoginAsync
    authSvc --> extUser : verify
    authSvc --> jwtSvc : create tokens
    authSvc --> token1 : persists
    authSvc --> loginRes : returns
    loginRes --> profile1 : contains
    token1 ..> sessionDto : maps GET /sessions
    token1 ..> extUser : UserId logic
```

---

## 10. Sơ đồ Use Case — Use Case Diagram

**Hệ thống:** AuthService (đăng nhập JWT, refresh rotation, quản lý phiên)  
**Actors chính:** Người dùng (Anonymous / đã login), Admin.  
**Actors phụ (supporting):** UsersService, Redis (revocation store).

### 10.1 Sơ đồ tổng quan

```mermaid
flowchart TB
    subgraph Actors["Actors"]
        Anon(["«actor»<br/>Anonymous / Client"])
        User(["«actor»<br/>Người dùng đã login"])
        Admin(["«actor»<br/>Admin"])
        Users(["«actor»<br/>UsersService"])
        Redis(["«actor»<br/>Redis Revocation"])
    end

    subgraph System["«system» AuthService"]
        UC01(["UC-01 Đăng nhập"])
        UC02(["UC-02 Làm mới token"])
        UC03(["UC-03 Xem hồ sơ hiện tại /me"])
        UC04(["UC-04 Đổi mật khẩu"])
        UC05(["UC-05 Đăng xuất phiên hiện tại"])
        UC06(["UC-06 Đăng xuất tất cả thiết bị"])
        UC07(["UC-07 Xem danh sách phiên"])
        UC08(["UC-08 Thu hồi một phiên"])
        UC09(["UC-09 Kiểm tra sức khỏe dịch vụ"])
    end

    Anon --> UC01
    Anon --> UC02

    User --> UC03
    User --> UC04
    User --> UC05
    User --> UC06
    User --> UC07
    User --> UC08

    Admin --> UC03
    Admin --> UC04
    Admin --> UC05
    Admin --> UC06
    Admin --> UC07
    Admin --> UC08

    UC01 -.->|«include» verify credentials| Users
    UC01 -.->|«include» issue JWT + AuthToken| UC01
    UC02 -.->|«include» reload user| Users
    UC02 -.->|«include» revoke cũ + issue mới| Redis
    UC03 -.->|«include» GetById| Users
    UC04 -.->|«include» change-password| Users
    UC04 -.->|«include»| UC06
    UC05 -.->|«include» blacklist jti| Redis
    UC06 -.->|«include» blacklist các jti| Redis
    UC08 -.->|«include» blacklist jti| Redis
```

> Mermaid không có kiểu `usecaseDiagram` chuẩn UML; sơ đồ trên dùng flowchart với stereotype «actor» / «system» / quan hệ `include` / `extend`.

### 10.2 Sơ đồ theo gói chức năng

```mermaid
flowchart LR
    Anon(["Anonymous"])
    User(["User đã login"])
    Admin(["Admin"])

    subgraph Access["Gói: Truy cập hệ thống"]
        A1([Login username/password])
        A2([Refresh token rotation])
        A3([Nhận access + refresh + profile])
        A4([Claims role / permission / positions])
    end

    subgraph SelfSvc["Gói: Self-service"]
        S1([Xem /me])
        S2([Đổi mật khẩu])
        S3([Logout thiết bị hiện tại])
        S4([Logout all ± keepCurrent])
    end

    subgraph Sessions["Gói: Quản lý phiên"]
        P1([List sessions của mình])
        P2([Revoke một session])
        P3([Admin xem / revoke user khác])
        P4([Redis blacklist jti])
    end

    Anon --> Access
    User --> SelfSvc
    User --> Sessions
    Admin --> SelfSvc
    Admin --> P3
    SelfSvc --> P4
    Sessions --> P4
```

### 10.3 Actors

| Actor | Loại | Mô tả |
|-------|------|--------|
| **Anonymous / Client** | Primary | Chưa có JWT; gọi login / refresh (`[AllowAnonymous]`) |
| **Người dùng đã login** | Primary | JWT hợp lệ; self-service `/me`, đổi MK, logout, sessions của mình |
| **Admin** | Primary | Như User; thêm xem/thu hồi phiên của user khác (`?userId=` / revoke bất kỳ) |
| **UsersService** | Supporting | Verify credentials; GetById profile; ChangePassword — SoT tài khoản |
| **Redis Revocation** | Supporting | Blacklist `jti` (= AuthToken.Id) sau logout/revoke/refresh; middleware JWT kiểm tra |
| **Gateway** *(ngầm)* | Supporting | Route `/api/auth/**`; JWT edge cho endpoint `[Authorize]` |

### 10.4 Danh sách Use Case

| ID | Use Case | Actor chính | Include / Extend | API |
|----|----------|-------------|------------------|-----|
| UC-01 | Đăng nhập | Anonymous | include → Users verify; include → issue Access+Refresh+AuthToken | `POST /api/auth/login` |
| UC-02 | Làm mới token | Anonymous *(có refresh)* | include → validate refresh; include → revoke cũ + Redis; include → Users GetById | `POST /api/auth/refresh` |
| UC-03 | Xem hồ sơ hiện tại | User, Admin | include → Users GetById → `UserProfileDto` | `GET /api/auth/me` |
| UC-04 | Đổi mật khẩu | User, Admin *(self)* | include → Users change-password; include → UC-06 (thu hồi mọi phiên) | `POST /api/auth/change-password` |
| UC-05 | Đăng xuất phiên hiện tại | User, Admin | include → revoke AuthToken + Redis; idempotent nếu không tìm thấy | `POST /api/auth/logout` |
| UC-06 | Đăng xuất tất cả thiết bị | User, Admin | query `keepCurrent`; include → blacklist từng jti | `POST /api/auth/logout-all` |
| UC-07 | Xem danh sách phiên | User, Admin | self hoặc Admin `?userId=`; đánh dấu `IsCurrent` theo jti | `GET /api/auth/sessions` |
| UC-08 | Thu hồi một phiên | User, Admin | self chỉ phiên của mình; Admin mọi phiên | `POST /api/auth/sessions/{sessionId}/revoke` |
| UC-09 | Health check | Hệ thống / Ops | kiểm tra kết nối `AuthDb` | `GET /health` |

### 10.5 Quan hệ Include / Extend

| Quan hệ | Từ → Đến | Ý nghĩa |
|---------|----------|---------|
| «include» | UC-01 → UsersService verify | `POST api/users/verify` + Internal Key; nhận role/positions/permissions |
| «include» | UC-01 → IssueSession | `JwtTokenService` tạo access (`jti`=sessionId) + refresh opaque; lưu `AuthToken` |
| «include» | UC-02 → Rotate | Revoke refresh cũ (DB + Redis) rồi issue session mới — one-time use |
| «include» | UC-02 → Users GetById | Kiểm tra tài khoản còn active trước khi cấp token mới |
| «include» | UC-04 → UC-06 | Đổi MK thành công → `LogoutAllAsync` không giữ phiên nào |
| «include» | UC-05, UC-06, UC-08 → Redis | `IJwtRevocationStore.RevokeAsync(jti, ttl)` |
| «extend» | UC-07 ← Admin `?userId=` | Admin xem phiên user khác; non-Admin → lỗi quyền |
| «extend» | UC-06 ← `keepCurrent` | Tuỳ chọn giữ phiên hiện tại khi logout-all |

### 10.6 Ràng buộc nghiệp vụ gắn Use Case

```text
«precondition» UC-03…UC-08
  └─ JWT hợp lệ + jti chưa nằm trong Redis blacklist

UC-01 Login
  ├─ Username/Password không rỗng
  ├─ UsersService quyết định sai MK / locked / inactive
  └─ Response: accessToken, refreshToken, sessionId, expires, profile

UC-02 Refresh
  ├─ RefreshToken lookup AuthTokens
  ├─ RevokedAt == null && ExpiredAt > UtcNow
  ├─ User còn active
  └─ Rotation: revoke cũ → issue mới (refresh one-time)

UC-04 ChangePassword
  ├─ CurrentPassword đúng (UsersService)
  └─ Thu hồi mọi AuthToken + blacklist Redis

UC-05 Logout
  ├─ Tìm token theo jti hoặc fallback AccessToken trong DB
  ├─ token.UserId phải = sub
  └─ Không tìm thấy → vẫn Success (idempotent)

UC-07 / UC-08 Sessions
  ├─ Non-Admin: chỉ targetUserId == sub / session.UserId == sub
  └─ API hiện trả 400 (không 403) khi thiếu quyền

UC-01 / UC-02
  └─ [AllowAnonymous] — không cần JWT
```

---

## 11. User Story Mapping

**Persona:** End User, Admin, Frontend.

```text
EPIC: Xác thực & quản lý phiên (AuthService)
│
├─ ACTIVITY: Truy cập hệ thống
│   ├─ US-01  Đăng nhập nhận access + refresh + profile.
│   ├─ US-02  Gọi /me với JWT để hiển thị hồ sơ / role / permission.
│   └─ US-03  Refresh token khi access hết hạn (rotation).
│
├─ ACTIVITY: Kết thúc phiên an toàn
│   ├─ US-04  Đăng xuất thiết bị hiện tại (DB + Redis).
│   └─ US-05  Đăng xuất tất cả thiết bị (tuỳ chọn keepCurrent).
│
├─ ACTIVITY: Tự phục vụ bảo mật
│   └─ US-06  Đổi mật khẩu → thu hồi mọi phiên.
│
└─ ACTIVITY: Giám sát phiên
    ├─ US-07  Xem danh sách phiên của mình.
    ├─ US-08  Thu hồi một phiên cụ thể.
    └─ US-09  Admin xem / thu hồi phiên user khác.
```

### MoSCoW

| ID | Story | Priority | Endpoint |
|----|-------|----------|----------|
| US-01 | Login JWT | Must | `POST /login` |
| US-02 | `/me` | Must | `GET /me` |
| US-03 | Refresh rotation | Must | `POST /refresh` |
| US-04 | Logout | Must | `POST /logout` |
| US-05 | Logout all | Should | `POST /logout-all` |
| US-06 | Change password | Must | `POST /change-password` |
| US-07 | List sessions | Should | `GET /sessions` |
| US-08 | Revoke session | Should | `POST /sessions/{id}/revoke` |
| US-09 | Admin sessions | Could | `?userId=` + revoke |

### Mapping Story → Thành phần

```mermaid
flowchart LR
    subgraph Stories
        US01[US-01 Login]
        US03[US-03 Refresh]
        US04[US-04 Logout]
        US06[US-06 Change password]
        US07[US-07 Sessions]
    end

    subgraph Components
        AC[AuthController]
        AS[AuthAppService]
        JWT[JwtTokenService]
        UC[UsersApiClient]
        Repo[AuthTokenRepository]
        Redis[RevocationStore]
    end

    US01 --> AC --> AS
    US01 --> UC
    US01 --> JWT
    US01 --> Repo
    US03 --> AS
    US03 --> Repo
    US03 --> Redis
    US04 --> AS
    US04 --> Redis
    US06 --> UC
    US06 --> Repo
    US06 --> Redis
    US07 --> Repo
```

---

## 12. Đánh giá thuộc tính chất lượng

| Thuộc tính | Hiện trạng | Đánh giá |
|------------|------------|----------|
| Modularity | Controller / App / JWT / Repo / Messaging tách rõ | Tốt |
| Security | JWT + refresh rotation + Redis revoke | Tốt |
| Data integrity | Index RefreshToken; không unique bắt buộc | Khá |
| Cross-service | Users là SoT tài khoản; Auth là SoT phiên | Tốt |
| Availability | Phụ thuộc Users (login/refresh) + Redis (revoke check) | Cần giám sát |
| Auditability | Có CreatedAt/RevokedAt; thiếu IP/UA thiết bị | Trung bình |
| Scalability | Stateless app; JWT verify local; Redis shared | Tốt |
| Secret storage | Access JWT full text trong SQL | Cần cải thiện |

### Khuyến nghị

1. Hash refresh token at-rest; không lưu full access JWT nếu có thể bỏ fallback.
2. Ghi IP / User-Agent trên `AuthToken` để UI sessions hữu ích hơn.
3. Trả HTTP 403 cho lỗi quyền session thay vì 400.
4. Circuit breaker / timeout cho Users HTTP.
5. Integration test: refresh reuse (rotation), logout Redis deny, change-password revoke-all.
6. Monitor độ trễ Redis và AuthDb trên đường login hot path.

---

## Nguyên lý hoạt động

### 1. Khởi động service

```
EnvLoader.Load()
      │
      ├─ đọc JWT_*, SQL_*, REDIS_*, USERS_SERVICE_URL,
      │  INTERNAL_SERVICE_KEY từ .env
      ▼
WebApplicationBuilder
      ├─ AddControllers + JSON camelCase
      ├─ AddSharedJwtAuthentication (JWT / Internal Key)
      ├─ AddFrontendCors
      ├─ AddAuthDatabase → AuthDbContext → AuthDb
      ├─ AddHttpClient<IUsersApiClient> → UsersService
      ├─ AddScoped<IAuthTokenRepository, AuthTokenRepository>
      ├─ AddScoped<IAuthAppService, AuthAppService>
      └─ AddSingleton<IJwtTokenService, JwtTokenService>
      ▼
InitializeAuthDatabaseAsync()
      ├─ xử lý bảng AuthTokens legacy nếu cần
      └─ EnsureCreated với retry
      ▼
CORS → Authentication → Authorization → Controllers
```

Mỗi HTTP request tạo một scope DI mới. `AuthAppService`, repository và
`AuthDbContext` sống trong scope đó; `HttpClient` do `IHttpClientFactory` quản lý.

### 2. Đăng nhập

```
POST /api/auth/login
        │
        ▼
AuthController.Login(dto)
        │  [AllowAnonymous]
        ▼
AuthAppService.LoginAsync
        ├─ kiểm Username / Password không rỗng
        ├─ trim Username
        └─ UsersApiClient.VerifyCredentialsAsync
                │  POST api/users/verify
                │  X-Internal-Service-Key
                ▼
           UsersService
                ├─ tìm user
                ├─ kiểm Active / IsLocked
                ├─ BCrypt.Verify password
                └─ trả role, positions, permissions
        │
        ▼
IssueSessionAsync(user)
        ├─ tokenId = Guid.NewGuid()
        ├─ access JWT có jti = tokenId
        ├─ refresh token = 64 byte ngẫu nhiên Base64
        ├─ lưu AuthToken vào AuthDb
        └─ trả LoginResponseDto
```

`AuthService` không đọc `UsersDb` và không kiểm hash mật khẩu trực tiếp.
UsersService là nguồn sự thật về tài khoản; AuthService là nguồn sự thật về phiên.

### 3. Claims trong access JWT

| Claim | Nguồn | Mục đích |
|-------|-------|----------|
| `sub` | `user.Id` | Xác định user hiện tại |
| `jti` | `AuthToken.Id` | Định danh phiên và thu hồi token |
| `unique_name` | `Username` | Tên đăng nhập |
| `email` | `Email` | Email |
| `ClaimTypes.Name` | `FullName` | Tên hiển thị |
| `ClaimTypes.Role` | `Role` | `[Authorize(Roles = ...)]` |
| `permission` | từng `PermissionCode` | Kiểm quyền chi tiết |
| `position` | từng mã chức vụ | Xác định quyền quản lý nhân sự |

JWT được ký HMAC SHA-256 bằng `JWT_SECRET`; service khác dùng cùng cấu hình
issuer/audience/secret để xác thực mà không cần gọi ngược AuthService.

### 4. Refresh token rotation

```
POST /api/auth/refresh { refreshToken }
        │
        ├─ tìm AuthToken theo RefreshToken
        ├─ lỗi nếu không tồn tại / đã revoke / hết ExpiredAt
        ├─ gọi UsersService kiểm tài khoản vẫn IsActive
        ├─ revoke phiên cũ trong AuthDb + jti trên Redis
        └─ IssueSessionAsync → access + refresh + tokenId mới
```

Đây là cơ chế **rotation**: refresh token cũ chỉ dùng một lần. Sau khi refresh
thành công, cặp token cũ bị thu hồi và một hàng `AuthToken` mới được tạo.

### 5. Xác thực request sau đăng nhập

```
Authorization: Bearer <accessToken>
        │
        ▼
SmartAuth chọn JwtBearer
        ├─ kiểm chữ ký
        ├─ issuer / audience
        ├─ thời gian hết hạn (+ ClockSkew)
        └─ đọc jti, hỏi JwtRevocationStore (Redis)
                ├─ chưa revoke → tạo ClaimsPrincipal → Controller
                └─ đã revoke   → 401
```

Nếu request có `X-Internal-Service-Key`, SmartAuth chuyển sang scheme
`Internal`; cơ chế này dành cho service gọi service, không dành cho frontend.

### 6. Logout và quản lý phiên

**Logout một phiên**

1. Controller lấy `userId` từ `sub`, `tokenId` từ `jti`.
2. Repository tìm `AuthToken` bằng Id; fallback bằng access token.
3. Kiểm `token.UserId == userId`.
4. Đặt `RevokedAt = UtcNow`.
5. Lưu `jti` vào Redis với TTL đủ bao phủ access/refresh còn lại.

Nếu không tìm thấy token, logout trả thành công để API có tính idempotent.

**Logout tất cả**

- Query mọi phiên active của `userId`.
- Có thể giữ `exceptTokenId` nếu `keepCurrent=true`.
- Cập nhật `RevokedAt` trong AuthDb.
- Ghi từng `jti` vào Redis để access token đã phát bị từ chối ngay.

**Xem / thu hồi session**

- User chỉ được xem và revoke phiên của mình.
- Admin có thể truyền `userId` hoặc revoke phiên của user khác.
- `IsCurrent` được tính bằng cách so `AuthSessionDto.Id` với claim `jti`.

### 7. Đổi mật khẩu

```
POST /api/auth/change-password
        ├─ Auth lấy userId từ JWT
        ├─ UsersApiClient.ChangePasswordAsync
        │     → UsersService kiểm mật khẩu cũ, hash mật khẩu mới
        └─ LogoutAllAsync(userId, exceptTokenId: null)
              → thu hồi mọi phiên trên mọi thiết bị
```

### 8. Trạng thái phiên

```
                 login / refresh
                        │
                        ▼
               ┌────────────────┐
               │ ACTIVE         │
               │ RevokedAt=null │
               │ ExpiredAt>now  │
               └───────┬────────┘
                       │
            ┌──────────┴──────────┐
            │                     │
       logout/revoke        thời gian vượt
            │                 ExpiredAt
            ▼                     ▼
      ┌───────────┐         ┌───────────┐
      │ REVOKED   │         │ EXPIRED   │
      └───────────┘         └───────────┘
```

`ExpiredAt` trong entity là hạn refresh token. Hạn access token được chứa trong
JWT và trả riêng qua `AccessExpiresAt`.

### 9. Phân loại lỗi

| Trường hợp | HTTP |
|------------|------|
| Sai user/password, refresh không hợp lệ | `401 Unauthorized` |
| Thiếu / access JWT hết hạn hoặc revoked | `401 Unauthorized` |
| Không phải chủ phiên và không phải Admin | `400` theo controller hiện tại |
| Không tìm thấy user ở `me` | `404 Not Found` |
| Đổi mật khẩu thất bại | `400 Bad Request` |
| Health không kết nối được AuthDb | `503 Service Unavailable` |

---

## Chi tiết từng file & biến / trường quan trọng

### `Program.cs`
- `EnvLoader.Load()` → đọc `.env`.
- Đăng ký: JWT SmartAuth, CORS, `AddAuthDatabase`, `HttpClient<IUsersApiClient>` + `InternalServiceKeyHandler`, `AuthAppService`, `JwtTokenService`, `AuthTokenRepository`.
- Pipeline: CORS → AuthN → AuthZ → Controllers; `InitializeAuthDatabaseAsync()`; `/health`.

### `Controllers/AuthController.cs`
| Method | Biến / tham số chính | Việc |
|--------|----------------------|------|
| `Login` | `LoginRequestDto dto` | Anonymous → `LoginAsync` |
| `Refresh` | `RefreshTokenRequestDto` | Đổi access từ refresh |
| `Me` | `GetUserId()` từ JWT `sub` | Profile hiện tại |
| `ChangePassword` | `CurrentPassword`, `NewPassword` | Gọi Users rồi revoke sessions |
| `Logout` | `tokenId` (jti), bearer | Thu hồi 1 phiên |
| `LogoutAll` | `keepCurrent` | Thu hồi mọi phiên |
| `GetSessions` / `RevokeSession` | `userId`, `sessionId` | Quản lý phiên |

Helpers nội bộ: `GetUserId()`, `GetTokenId()` (claim `jti`), `GetBearerToken()`.

### `Dto/AuthDtos.cs`
| Record | Trường chính |
|--------|----------------|
| `LoginRequestDto` | `Username`, `Password` |
| `LoginResponseDto` | `AccessToken`, `RefreshToken`, `TokenId`, `ExpiresAt`, `RefreshExpiresAt`, `User` (+ alias `Token`) |
| `RefreshTokenRequestDto` | `RefreshToken` |
| `RefreshTokenResponseDto` | Giống login nhưng không có `User` |
| `UserProfileDto` | `Id`, `Username`, `Email`, `FullName`, `Role`, `RoleId`, `Status`, `IsLocked`, `FailedLoginCount`, `StudentId`, `PositionIds`, `Positions`, `PermissionCodes`; computed `IsActive` |
| `UserPositionDto` | `Id`, `Code`, `Name`, `IsManagement` |
| `AuthSessionDto` | `Id`, `UserId`, `CreatedAt`, `ExpiredAt`, `RevokedAt`, `IsCurrent`, `IsActive` |
| `ChangePasswordRequestDto` | `CurrentPassword`, `NewPassword` |

### `Entities/AuthToken.cs`
| Field | Ý nghĩa |
|-------|---------|
| `Id` | = `jti` trong JWT (định danh phiên) |
| `UserId` | User bên UsersService |
| `AccessToken` / `RefreshToken` | Chuỗi lưu DB (refresh opaque) |
| `ExpiredAt` | Hết hạn refresh |
| `RevokedAt` | null = chưa thu hồi |
| `CreatedAt` | UTC |
| `IsActive` | `RevokedAt == null && ExpiredAt > UtcNow` |

### `Data/AuthDbContext.cs`
- `DbSet<AuthToken> AuthTokens` — map bảng `AuthTokens`.

### `Data/DatabaseBootstrap.cs`
- `Database` → `ServiceDatabase.Auth` / `AuthDb`.
- `AddAuthDatabase` / `InitializeAuthDatabaseAsync` — `EnsureCreated`; có thể drop bảng legacy nếu schema `RefreshToken` lỗi.

### `Repositories/*AuthToken*`
- Interface + impl: `Add`, `GetById`, `GetByRefreshToken`, `GetActiveByUser`, `Update` (revoke), v.v. Chỉ đụng `AuthDbContext`.

### `Services/JwtTokenService.cs`
| Thành viên | Việc |
|------------|------|
| `_settings` | `JwtSettings` từ env (`JWT_SECRET`, `JWT_ISSUER`, `JWT_AUDIENCE`, `JWT_EXPIRY_MINUTES`, `JWT_REFRESH_EXPIRY_DAYS`) |
| `PermissionClaimType` | `"permission"` |
| `PositionClaimType` | `"position"` |
| `CreateAccessToken(user, tokenId)` | Claims: `sub`, `jti`(=tokenId), `unique_name`, `email`, `Name`, `Role`, lặp permission/position |
| `CreateRefreshToken()` | 64 bytes Base64 |
| `GetRefreshExpiry()` | `UtcNow + RefreshExpiryDays` |

### `Services/AuthAppService.cs`
| Method | Cơ chế |
|--------|--------|
| `LoginAsync` | Verify Users → `IssueSessionAsync` (new Guid tokenId, JWT, refresh, save AuthToken) |
| `RefreshAsync` | Tìm token theo refresh, check `IsActive` → phát cặp mới |
| `LogoutAsync` | Set `RevokedAt` + `IJwtRevocationStore.RevokeAsync(jti)` → Redis |
| `LogoutAllAsync` / `RevokeSessionAsync` | Thu hồi hàng loạt / 1 session |
| `ChangePasswordAsync` | UsersApiClient đổi MK → revoke all sessions |
| `GetSessionsAsync` | Map `AuthToken` → `AuthSessionDto` |

Deps ctor: `IUsersApiClient`, `IAuthTokenRepository`, `IJwtTokenService`, `IJwtRevocationStore`.

### `Messaging/UsersApiClient.cs`
| Thành viên | Việc |
|------------|------|
| `ExternalUserDto` | Mirror user từ Users (Id, Username, Email, FullName, Role, RoleId, Status, IsLocked, FailedLoginCount, dates, Student*, Positions, PermissionCodes) |
| `VerifyCredentialsAsync` | `POST api/users/verify` |
| `GetByIdAsync` | `GET api/users/{id}` |
| `ChangePasswordAsync` | `POST api/users/{id}/change-password` |
| `_http` | BaseAddress = `USERS_SERVICE_URL` / `:5005` |


Chi tiết kiến trúc chung: [`../README.md`](../README.md).
