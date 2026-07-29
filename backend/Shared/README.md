# Shared

Class library dùng chung cho mọi microservice (Auth, Config, Database, Cache, Events…).

Không chạy HTTP riêng — được reference từ các `*.csproj` service.

## Cấu trúc thư mục

```
Shared/
├── Shared.csproj
├── Auth/                              ← JWT, quyền, internal key
│   ├── AppPermissions.cs              ← Mã quyền RESOURCE.ACTION
│   ├── AppRoles.cs                    ← Admin / Teacher / Student
│   ├── ClaimsPrincipalExtensions.cs   ← Lấy userId, permission từ claims
│   ├── InternalServiceAuthHandler.cs  ← Auth bằng X-Internal-Service-Key
│   ├── InternalServiceKeyHandler.cs   ← HttpClient gắn internal key
│   ├── JwtAuthExtensions.cs           ← Đăng ký JWT + scheme SmartAuth
│   ├── JwtRevocationStore.cs          ← Thu hồi jti (Redis)
│   ├── JwtSettings.cs                 ← Cấu hình JWT từ env
│   └── RolePositionDefaults.cs        ← Mapping role ↔ chức vụ mặc định
├── Cache/                             ← Redis helpers
│   ├── CacheKeys.cs
│   ├── CacheTtl.cs
│   ├── DistributedCacheJsonExtensions.cs
│   └── RedisCacheExtensions.cs        ← AddAppRedisCache
├── Config/                            ← .env + CORS
│   ├── CorsExtensions.cs
│   └── EnvLoader.cs                   ← Load .env gốc repo
├── Database/                          ← SQL Server + EF EnsureCreated
│   ├── EfDatabaseExtensions.cs
│   ├── ServiceDatabase.cs             ← Service → tên DB / biến env
│   ├── SqlConnectionBuilder.cs
│   └── SqlServerSettings.cs
├── Events/                            ← Contract RabbitMQ
│   └── Events.cs                      ← Class* / Student* events
├── ImportExport/                      ← CSV / Excel
│   ├── ImportResult.cs
│   ├── TabularFileResult.cs
│   └── TabularIO.cs
├── Pagination/                        ← Page / PagedResult
│   ├── PagedQuery.cs
│   └── QueryablePagingExtensions.cs
└── Search/                            ← Tìm gần đúng tiếng Việt
    └── ApproximateSearch.cs
```

---

## Nguyên lý hoạt động chi tiết

Shared **không** là microservice. Nó là DLL được mỗi service reference. Khi `dotnet run` AuthService / ContractsService / …, code Shared chạy **bên trong process của service đó**.

### 1. Config — `EnvLoader` + CORS

**`EnvLoader.Load()`** (gọi đầu `Program.cs` mọi service + Gateway):

```
AppContext.BaseDirectory
    → đi lên các thư mục cha
    → tìm file .env ở gốc repo
    → đọc KEY=VALUE → Environment.SetEnvironmentVariable
```

Sau đó `IConfiguration` / biến môi trường thấy `SQL_*`, `JWT_*`, `*_SERVICE_URL`, `INTERNAL_SERVICE_KEY`, …

**`CorsExtensions.AddFrontendCors`**: policy `AllowFrontend` theo `FRONTEND_URL` (mặc định `http://localhost:5173`). Gateway và các service đều có thể bật CORS; frontend chủ yếu đụng CORS ở Gateway.

### 2. Database — một service một DB

```
DatabaseBootstrap.AddXxxDatabase(config)
    → ServiceDatabase.Xxx          (ví dụ Contracts → "ContractsDb")
    → ResolveName(config)          (override bởi CONTRACTS_DATABASE trong .env)
    → SqlServerSettings.From(config)
    → BuildConnectionString(databaseName)
    → AddDbContext<XxxDbContext>(UseSqlServer(...))

InitializeXxxDatabaseAsync()
    → EnsureCreatedAsync (retry tối đa 15 lần nếu SQL chưa sẵn sàng)
    → (một số service) ExecuteSqlRaw patch cột/index
```

| File | Việc |
|------|------|
| `ServiceDatabase.cs` | Enum/map service → tên DB mặc định + key env |
| `SqlServerSettings.cs` | Host, user, password từ `.env` |
| `SqlConnectionBuilder.cs` | Ghép connection string |
| `EfDatabaseExtensions.cs` | Đăng ký EF + `EnsureCreated` có retry |

**Quy tắc:** Shared chỉ giúp *kết nối đúng DB của service đang chạy* — không cho phép join sang DB khác.

### 3. Auth — SmartAuth (JWT hoặc Internal Key)

Đăng ký: `AddSharedJwtAuthentication(configuration)`.

```
Request vào service
        │
        ▼
  Header có X-Internal-Service-Key?
        │
   Có ──┴──► scheme "Internal"
              InternalServiceAuthHandler
              so khớp INTERNAL_SERVICE_KEY
              → Principal role Admin (internal-service)
        │
   Không ──► JwtBearer
              validate issuer / audience / signature / lifetime
              OnTokenValidated: kiểm jti trên Redis (JwtRevocationStore)
              → Fail nếu đã logout/revoke
```

**Hai chiều của internal key:**

| Class | Chiều | Việc |
|-------|-------|------|
| `InternalServiceKeyHandler` | **Gửi** | `DelegatingHandler` gắn `X-Internal-Service-Key` vào mọi HttpClient gọi chéo |
| `InternalServiceAuthHandler` | **Nhận** | Xác thực request đến nếu có header key đúng |

```
ContractsService  --HttpClient+KeyHandler-->  TypesService
     (gắn key)                                    (Internal handler chấp nhận)
```

**JWT phía user:**

- AuthService phát token (`JwtTokenService` dùng `JwtSettings`).
- Claim quan trọng: `sub` / NameIdentifier (userId), `role`, `jti`.
- `ClaimsPrincipalExtensions.GetUserId()` đọc userId trong Controller/Service.
- Logout: đưa `jti` vào Redis → lần sau JWT đó bị từ chối.

**Hằng số quyền/role:**

- `AppRoles`: Admin, Teacher, Student (+ `All`).
- `AppPermissions`: mã `RESOURCE.ACTION` (frontend menu + claim nếu có).
- `RolePositionDefaults`: mapping mặc định khi seed.

### 4. Cache — Redis

```
AddAppRedisCache(config)     ← REDIS_HOST / PORT / CONNECTION
IDistributedCache
    GetJsonAsync / SetJsonAsync   (DistributedCacheJsonExtensions)
    CacheKeys.*                   (key chuẩn hóa)
    CacheTtl.*                    (TTL)
```

Dùng cho: danh sách HV/lớp, kết quả gọi API ngoài, audit log, **JWT revocation**.

Khi ghi dữ liệu → service gọi `RemoveAsync` / invalidate key tương ứng.

### 5. Events — RabbitMQ contracts

`Events.cs` chỉ định nghĩa **record message** (ClassCreated, StudentEnrolled, …).

```
ClassService (publish IPublishEndpoint)
        │  MassTransit → RabbitMQ
        ▼
StudentService consumer     → cập nhật ClassRoomId trên Student
NotificationService consumer → ghi AuditLog
```

Shared **không** chứa consumer — consumer nằm `Messaging/Messaging.cs` của từng service. Shared đảm bảo **cùng một shape message** giữa publisher và consumer.

### 6. Pagination / Search / ImportExport

| Nhóm | Cơ chế |
|------|--------|
| **Pagination** | Controller nhận `page`, `pageSize`, `q` → `PagedQuery.Normalize()` → Repository `Skip/Take` → `PagedResult` / `PagedResultDto` |
| **Search** | `ApproximateSearch` hỗ trợ tìm gần đúng CI_AI tiếng Việt trong LINQ Repository |
| **ImportExport** | Service gọi `TabularIO.Write/Read` (CSV/XLSX); Controller trả `TabularFileResult.File(...)`; import trả `ImportResult` (số dòng ok/lỗi) |

Các lớp này **không** biết Domains cụ thể — service truyền headers + rows.

### 7. Shared gắn vào lifecycle một service

```
Program.cs (ContractsService)
│
├─ EnvLoader.Load()                         // Config
├─ AddSharedJwtAuthentication()             // Auth
├─ AddFrontendCors()                        // Config
├─ AddContractsDatabase()                   // Database (qua Shared helpers)
├─ AddHttpClient<…>().AddHttpMessageHandler
│       <InternalServiceKeyHandler>()       // Auth (chiều gửi)
├─ AddScoped Repository / AppService
│
Pipeline:
  UseCors → UseAuthentication → UseAuthorization → MapControllers
  InitializeContractsDatabaseAsync()        // Database EnsureCreated
```

Gateway cũng dùng Shared nhưng **chỉ** `EnvLoader` + `AddFrontendCors` (không JWT, không DB).

### 8. Sơ đồ tổng thể Shared trong hệ thống

```
                    ┌──────────────────────────────────────┐
                    │              Shared.dll              │
                    │  Auth · Config · Database · Cache    │
                    │  Events · Pagination · Search · IO   │
                    └──────────────────────────────────────┘
                         ▲            ▲            ▲
                         │            │            │
              ┌──────────┴──┐  ┌──────┴─────┐  ┌──┴──────────┐
              │   Gateway   │  │ AuthService│  │Contracts…   │
              │ Env+CORS    │  │ +JWT+DB    │  │ +HttpClient │
              └─────────────┘  └────────────┘  └─────────────┘
```

---

## Vai trò từng nhóm (tóm tắt)

| Thư mục | Dùng khi |
|---------|----------|
| `Auth/` | `AddSharedJwtAuthentication`, `[Authorize]`, gọi chéo service |
| `Config/` | Mỗi service start: `EnvLoader.Load()`, CORS frontend |
| `Database/` | `AddServiceDatabase` / `EnsureCreated` trong `DatabaseBootstrap` |
| `Cache/` | Redis cache danh sách / revoke JWT |
| `Events/` | MassTransit publish/consume (Student, Class, Notification) |
| `ImportExport/` | API export / import CSV·XLSX |
| `Pagination/` | `GET …/paged` |
| `Search/` | Filter `q` gần đúng trong Repository |

---

## Chi tiết từng file & biến quan trọng

### `Config/EnvLoader.cs`
| Thành viên | Việc |
|------------|------|
| `Load()` | Tìm `.env` đi lên từ `AppContext.BaseDirectory` |
| Parse dòng | Bỏ `#`, tách `KEY=VALUE`, bỏ quote; `Environment.SetEnvironmentVariable` |

### `Config/CorsExtensions.cs`
Policy name `"AllowFrontend"`; origin từ `FRONTEND_URL` (default `http://localhost:5173`).

### `Auth/JwtSettings.cs`
Đọc `JWT_SECRET`, `JWT_ISSUER`, `JWT_AUDIENCE`, `JWT_EXPIRY_MINUTES`, `JWT_REFRESH_EXPIRY_DAYS`.

### `Auth/JwtAuthExtensions.cs`
| Thành viên | Việc |
|------------|------|
| Scheme `"SmartAuth"` | Forward selector: có `X-Internal-Service-Key` → Internal, else JWT |
| `OnTokenValidated` | Đọc claim `jti` → `IJwtRevocationStore.IsRevokedAsync` |
| Đăng ký | `InternalServiceKeyHandler` transient |

### `Auth/InternalServiceKeyHandler.cs`
Field `_key` = `INTERNAL_SERVICE_KEY`; `SendAsync` gắn header `X-Internal-Service-Key`.

### `Auth/InternalServiceAuthHandler.cs`
`SchemeName = "Internal"`; so khớp header với config; Principal name `internal-service`, role `Admin`.

### `Auth/JwtRevocationStore.cs`
Lưu/đọc `jti` trên Redis với TTL; dùng khi logout.

### `Auth/AppRoles.cs` / `AppPermissions.cs` / `ClaimsPrincipalExtensions.cs` / `RolePositionDefaults.cs`
Hằng role/permission; `GetUserId()` từ `sub`/NameIdentifier; `CanManageStaff` dựa claim position; map seed role↔position.

### `Database/ServiceDatabase.cs`
Map service → default DB name + env key (`CONTRACTS_DATABASE`, …).

### `Database/SqlServerSettings.cs` + `SqlConnectionBuilder.cs`
`SQL_SERVER`, `SQL_USER`, `SQL_PASSWORD` → connection string + database name.

### `Database/EfDatabaseExtensions.cs`
`AddServiceDatabase<TContext>`; `InitializeServiceDatabaseAsync` — `EnsureCreated` retry ≤ 15 × 2s.

### `Cache/RedisCacheExtensions.cs` + `CacheKeys` + `CacheTtl` + `DistributedCacheJsonExtensions`
`REDIS_*` / `REDIS_CONNECTION`; key builders (students, classes, audit, …); Get/Set JSON.

### `Events/Events.cs`
Record fields chung: `ClassId`, `ClassCode`, `Name`, `StudentId`, `StudentName`, `OccurredAt`, … (từng event một record).

### `Pagination/PagedQuery.cs`
`Page`, `PageSize`, `Q`; `Normalize()`; `PagedResult<T>` / DTO.

### `Search/ApproximateSearch.cs`
Helper CI_AI / LIKE gần đúng tiếng Việt cho Repository.

### `ImportExport/TabularIO.cs` + `TabularFileResult` + `ImportResult`
`Write`/`Read` CSV·XLSX; `ImportResult` đếm Ok/Errors; controller trả file download.

---

## Sơ đồ Use Case — Use Case Diagram

**Hệ thống:** Shared.dll (class library dùng chung)  
**Actors chính:** Microservice (Auth, Users, Contracts, …), Gateway.  
**Actors phụ:** SQL Server, Redis, RabbitMQ *(hạ tầng mà Shared giúp kết nối / định nghĩa contract)*.

> Shared **không** là HTTP service — không có Controller/API riêng.  
> “Use case” dưới đây = **năng lực Shared cung cấp** mà service/Gateway gọi khi khởi động hoặc xử lý request.

### 1. Sơ đồ tổng quan

```mermaid
flowchart TB
    subgraph Actors["Actors"]
        Svc(["«actor»<br/>Microservice"])
        GW(["«actor»<br/>Gateway"])
        SQL(["«actor»<br/>SQL Server"])
        Redis(["«actor»<br/>Redis"])
        MQ(["«actor»<br/>RabbitMQ"])
    end

    subgraph System["«system» Shared.dll"]
        UC01(["UC-01 Nạp cấu hình .env"])
        UC02(["UC-02 Đăng ký CORS Frontend"])
        UC03(["UC-03 Đăng ký SmartAuth JWT + Internal Key"])
        UC04(["UC-04 Gắn Internal Key khi gọi chéo"])
        UC05(["UC-05 Đọc claims / kiểm quyền"])
        UC06(["UC-06 Thu hồi / kiểm jti trên Redis"])
        UC07(["UC-07 Kết nối DB theo service"])
        UC08(["UC-08 EnsureCreated DB có retry"])
        UC09(["UC-09 Cache JSON trên Redis"])
        UC10(["UC-10 Định nghĩa contract sự kiện"])
        UC11(["UC-11 Phân trang & tìm gần đúng"])
        UC12(["UC-12 Import / Export CSV·XLSX"])
        UC13(["UC-13 Cung cấp hằng Role / Permission"])
    end

    Svc --> UC01
    Svc --> UC02
    Svc --> UC03
    Svc --> UC04
    Svc --> UC05
    Svc --> UC06
    Svc --> UC07
    Svc --> UC08
    Svc --> UC09
    Svc --> UC10
    Svc --> UC11
    Svc --> UC12
    Svc --> UC13

    GW --> UC01
    GW --> UC02

    UC03 -.->|«include» validate JWT / Internal| UC03
    UC03 -.->|«include» OnTokenValidated| UC06
    UC04 -.->|«include» header X-Internal-Service-Key| UC04
    UC07 -.->|«include»| SQL
    UC08 -.->|«include»| SQL
    UC06 -.->|«include»| Redis
    UC09 -.->|«include»| Redis
    UC10 -.->|«extend» publish/consume MassTransit| MQ
```

> Mermaid không có kiểu `usecaseDiagram` chuẩn UML; sơ đồ trên dùng flowchart với stereotype «actor» / «system» / quan hệ `include` / `extend`.

### 2. Sơ đồ theo gói chức năng

```mermaid
flowchart LR
    Svc(["Microservice"])
    GW(["Gateway"])

    subgraph Boot["Gói: Bootstrap"]
        B1([EnvLoader.Load])
        B2([AddFrontendCors])
        B3([AddSharedJwtAuthentication])
        B4([AddServiceDatabase / EnsureCreated])
        B5([AddAppRedisCache])
    end

    subgraph Runtime["Gói: Runtime request"]
        R1([SmartAuth JWT | Internal])
        R2([InternalServiceKeyHandler])
        R3([ClaimsPrincipalExtensions])
        R4([JwtRevocationStore])
        R5([PagedQuery / ApproximateSearch])
        R6([TabularIO ImportExport])
    end

    subgraph Contracts["Gói: Contract & catalog"]
        C1([AppRoles / AppPermissions])
        C2([RolePositionDefaults])
        C3([Events.cs records])
    end

    Svc --> Boot
    Svc --> Runtime
    Svc --> Contracts
    GW --> B1
    GW --> B2
```

### 3. Actors

| Actor | Loại | Mô tả |
|-------|------|--------|
| **Microservice** | Primary | Reference `Shared.csproj`; gọi extension/helpers trong `Program.cs`, Controller, Repository, Messaging |
| **Gateway** | Primary | Chỉ dùng `EnvLoader` + `AddFrontendCors` (không JWT/DB Shared trong process Gateway) |
| **SQL Server** | Supporting | Đích của `SqlConnectionBuilder` / EF `EnsureCreated` |
| **Redis** | Supporting | Cache JSON + JWT revocation store |
| **RabbitMQ** | Supporting | Vận chuyển message; Shared chỉ cung cấp **shape** `Events.cs` |

### 4. Danh sách Use Case

| ID | Use Case | Actor chính | Module Shared | API / entry point |
|----|----------|-------------|---------------|-------------------|
| UC-01 | Nạp cấu hình `.env` | Microservice, Gateway | `Config/EnvLoader` | `EnvLoader.Load()` đầu `Program.cs` |
| UC-02 | Đăng ký CORS Frontend | Microservice, Gateway | `Config/CorsExtensions` | `AddFrontendCors` / policy `AllowFrontend` |
| UC-03 | Đăng ký SmartAuth | Microservice | `Auth/JwtAuthExtensions` | `AddSharedJwtAuthentication` — JWT **hoặc** Internal Key |
| UC-04 | Gắn Internal Key khi gọi chéo | Microservice | `Auth/InternalServiceKeyHandler` | `HttpClient.AddHttpMessageHandler<>` |
| UC-05 | Đọc claims / kiểm quyền | Microservice | `ClaimsPrincipalExtensions`, `AppRoles` | `GetUserId()`, `CanManageStaff`, `[Authorize(Roles=…)]` |
| UC-06 | Thu hồi / kiểm `jti` | Microservice (Auth + mọi service JWT) | `JwtRevocationStore` | Logout → revoke; `OnTokenValidated` → reject |
| UC-07 | Kết nối DB theo service | Microservice | `Database/*` | `ServiceDatabase` + `SqlServerSettings` → connection string |
| UC-08 | EnsureCreated có retry | Microservice | `EfDatabaseExtensions` | `Initialize*DatabaseAsync` ≤ 15 × 2s |
| UC-09 | Cache JSON trên Redis | Microservice | `Cache/*` | `AddAppRedisCache`, `GetJsonAsync` / `SetJsonAsync` |
| UC-10 | Định nghĩa contract sự kiện | Microservice (Class/Student/Notification) | `Events/Events.cs` | Record dùng chung publish/consume |
| UC-11 | Phân trang & tìm gần đúng | Microservice | `Pagination/`, `Search/` | `PagedQuery.Normalize`, `ApproximateSearch` |
| UC-12 | Import / Export CSV·XLSX | Microservice | `ImportExport/` | `TabularIO`, `TabularFileResult`, `ImportResult` |
| UC-13 | Cung cấp hằng Role / Permission | Microservice | `AppRoles`, `AppPermissions`, `RolePositionDefaults` | Seed IAM + claim/menu |

### 5. Quan hệ Include / Extend

| Quan hệ | Từ → Đến | Ý nghĩa |
|---------|----------|---------|
| «include» | UC-03 → UC-06 | JWT validated → kiểm `jti` trên Redis nếu đã revoke |
| «include» | UC-03 → Internal Auth | Có header `X-Internal-Service-Key` → Principal Admin `internal-service` |
| «include» | UC-04 → header Internal Key | Mọi request HttpClient gọi chéo mang cùng key |
| «include» | UC-07 → UC-08 | Bootstrap DB: đăng ký DbContext rồi EnsureCreated |
| «include» | UC-11 → Repository LINQ | `q` + Skip/Take chuẩn hóa page/pageSize |
| «extend» | UC-10 ← MassTransit | Shared không chứa consumer; service tự publish/consume |
| «extend» | UC-02 ← Gateway | Frontend chủ yếu đụng CORS ở Gateway |

### 6. Ràng buộc & phạm vi Shared

```text
«precondition» mọi UC
  └─ Service/Gateway reference project Shared và gọi API tương ứng lúc boot hoặc request

UC-01 EnvLoader
  └─ Tìm .env đi lên từ AppContext.BaseDirectory; KEY=VALUE → Environment

UC-03 SmartAuth
  ├─ Có X-Internal-Service-Key đúng → scheme Internal (role Admin)
  └─ Không → JwtBearer (issuer/audience/signature/lifetime + jti)

UC-07 Database
  └─ Mỗi service một DB (ServiceDatabase) — Shared không cho join cross-DB

UC-10 Events
  └─ Chỉ contract record; không đăng ký MassTransit / không chứa consumer

Ngoài phạm vi Shared
  ├─ Controllers / business AppService / DbContext cụ thể
  ├─ Phát JWT (JwtTokenService thuộc AuthService)
  └─ Process HTTP riêng — Shared là DLL trong process service
```

### 7. Ma trận Actor × Use Case

| Use Case | Gateway | AuthService | Users / IAM | Domain services* |
|----------|:-------:|:-----------:|:-----------:|:----------------:|
| UC-01 Env | ✓ | ✓ | ✓ | ✓ |
| UC-02 CORS | ✓ | ✓ | ✓ | ✓ |
| UC-03 SmartAuth | — | ✓ | ✓ | ✓ |
| UC-04 Internal Key gửi | — | ✓ | ✓ | ✓ (khi HttpClient) |
| UC-05 Claims | — | ✓ | ✓ | ✓ |
| UC-06 Revoke jti | — | ✓ (ghi) | ✓ (đọc) | ✓ (đọc) |
| UC-07/08 DB | — | ✓ | ✓ | ✓ |
| UC-09 Cache | — | ✓ | tuỳ | tuỳ |
| UC-10 Events | — | — | — | Class/Student/Notification |
| UC-11 Paging/Search | — | — | ✓ | ✓ |
| UC-12 ImportExport | — | — | ✓ | ✓ |
| UC-13 Roles/Perms | — | ✓ | ✓ | ✓ |

\*Contracts, Certificates, Courses, …

### 8. User Story Mapping (Shared)

**Persona:** Developer microservice, Gateway, Ops (cấu hình `.env`).

```text
EPIC: Năng lực dùng chung cho mọi service (Shared.dll)
│
├─ ACTIVITY: Khởi động process
│   ├─ US-01  Nạp .env gốc repo trước khi đọc IConfiguration.
│   ├─ US-02  Bật CORS Frontend.
│   ├─ US-03  Đăng ký SmartAuth (JWT + Internal Key).
│   ├─ US-04  Kết nối đúng DB của service + EnsureCreated retry.
│   └─ US-05  (Tuỳ service) AddAppRedisCache.
│
├─ ACTIVITY: Bảo mật liên service
│   ├─ US-06  HttpClient tự gắn X-Internal-Service-Key.
│   ├─ US-07  Service đích chấp nhận Internal → role Admin.
│   └─ US-08  Logout blacklist jti; request sau bị từ chối.
│
├─ ACTIVITY: API tiện ích
│   ├─ US-09  Paged + search gần đúng tiếng Việt.
│   └─ US-10  Import/Export CSV/XLSX thống nhất.
│
└─ ACTIVITY: Contract & catalog
    ├─ US-11  Cùng shape Events giữa publisher/consumer.
    └─ US-12  AppRoles / AppPermissions / RolePositionDefaults thống nhất.
```

| ID | Story | Priority | Module |
|----|-------|----------|--------|
| US-01 | EnvLoader | Must | `Config/` |
| US-02 | CORS | Must | `Config/` |
| US-03 | SmartAuth | Must | `Auth/` |
| US-04 | DB per service | Must | `Database/` |
| US-05 | Redis cache | Should | `Cache/` |
| US-06–08 | Internal Key + revoke | Must | `Auth/` |
| US-09 | Paging/Search | Must | `Pagination/`, `Search/` |
| US-10 | Tabular IO | Should | `ImportExport/` |
| US-11 | Events contract | Should | `Events/` |
| US-12 | Role/Permission catalog | Must | `Auth/` |

---

## Liên kết

- Nguyên lý toàn backend: [`../README.md`](../README.md)
- Gateway: [`../Gateway/README.md`](../Gateway/README.md)
