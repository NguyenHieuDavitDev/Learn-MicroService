# Backend — Microservice

ASP.NET Core, **database-per-service** (SQL Server), Redis, RabbitMQ (MassTransit), JWT. Frontend chỉ gọi **Gateway** (`5080`).

---

## Sơ đồ

### Kiến trúc tổng quan

```mermaid
flowchart TB
    FE["Frontend :5173"] --> GW["Gateway YARP :5080"]

    GW --> S01["Student :5001"]
    GW --> S02["Notification :5002"]
    GW --> S03["Class :5003"]
    GW --> S04["Auth :5004"]
    GW --> S05["Users :5005"]
    GW --> S06["Roles :5006"]
    GW --> S07["Profiles :5007"]
    GW --> S08["Permissions :5008"]
    GW --> S09["Positions :5009"]
    GW --> S10["Departments :5010"]
    GW --> S11["Types :5011"]
    GW --> S12["Contracts :5012"]
    GW --> S13["Insurance :5013"]
    GW --> S14["Certificates :5014"]
    GW --> S15["Experiences :5015"]
    GW --> S16["Research :5016"]
    GW --> S17["Courses :5017"]
    GW --> S18["Chapters :5018"]
    GW --> S19["Lessons :5019"]
    GW --> S20["Articles :5020"]
    GW --> S21["Qa :5021"]

    Shared["Shared.dll — Auth · Config · DB · Cache · Events · IO"]

    S01 & S02 & S03 & S04 & S05 -.-> Shared

    SQL[("SQL Server :14333 — 21 DB")]
    Redis[("Redis :6379")]
    MQ[["RabbitMQ :5672"]]

    S01 & S03 --> SQL
    S01 & S03 --> Redis
    S01 & S03 <--> MQ
    S02 <-- MQ
```

### Bảng port → database

```
Frontend (5173)
      │
      ▼
Gateway (5080)  ── YARP Reverse Proxy
      │
      ├── StudentService        5001 → StudentDb
      ├── NotificationService  5002 → NotificationDb
      ├── ClassService         5003 → ClassDb
      ├── AuthService          5004 → AuthDb
      ├── UsersService         5005 → UsersDb
      ├── RolesService         5006 → RolesDb
      ├── UserProfilesService  5007 → UserProfilesDb  (+ /uploads/avatars)
      ├── PermissionsService   5008 → PermissionsDb
      ├── PositionsService     5009 → PositionsDb
      ├── DepartmentsService   5010 → DepartmentsDb
      ├── TypesService         5011 → TypesDb
      ├── ContractsService     5012 → ContractsDb
      ├── InsuranceService     5013 → InsuranceDb
      ├── CertificatesService  5014 → CertificatesDb
      ├── ExperiencesService   5015 → ExperiencesDb
      ├── ResearchWorksService 5016 → ResearchWorksDb
      ├── CoursesService       5017 → CoursesDb
      ├── ChaptersService      5018 → ChaptersDb
      ├── LessonsService       5019 → LessonsDb
      ├── ArticlesService      5020 → ArticlesDb
      └── QaService            5021 → QaDb

Shared/  ← thư viện dùng chung (Auth, Config, Database, Cache, Events, …)
```

Sơ đồ kiến trúc & nguyên lý toàn repo: [`../README.md`](../README.md#kiến-trúc-hệ-thống).

---

## Luồng hoạt động của các service

### 1. Luồng tổng quát (mọi request từ web)

```
┌──────────┐   HTTP + JWT    ┌──────────┐   YARP path    ┌──────────────┐
│ Frontend │ ──────────────► │ Gateway  │ ─────────────► │ XxxService   │
│  :5173   │                 │  :5080   │                │ :5001–5016   │
└──────────┘                 └──────────┘                └──────┬───────┘
                                                                │
                     ┌──────────────────────────────────────────┼────────────────┐
                     │                                          │                │
                     ▼                                          ▼                ▼
              ┌────────────┐                           ┌──────────────┐   ┌────────────┐
              │ DB riêng   │                           │ HttpClient   │   │ RabbitMQ   │
              │ (SQL)      │                           │ → service    │   │ (nếu có)   │
              └────────────┘                           │   khác       │   └────────────┘
                                                       └──────────────┘
```

1. Browser gọi `VITE_API_URL` (= Gateway).  
2. Gateway match path → forward sang service đúng port.  
3. Service xác thực (JWT / Internal Key) → Controller → AppService → Repository → **DB của chính nó**.  
4. Nếu cần dữ liệu service khác: **HTTP sync** (Messaging ApiClient).  
5. Nếu cần đồng bộ sau ghi (lớp/HV): **publish RabbitMQ** → consumer ở service khác.

Service **không** gọi thẳng DB của service khác.

---

### 2. Luồng đăng nhập & phiên (Auth ↔ Users)

```
POST /api/auth/login
        │
        ▼
   Gateway → AuthService :5004
        │
        ├─ AuthAppService
        │     └─ UsersApiClient.verify(username, password)
        │              │
        │              ▼
        │        UsersService :5005
        │              └─ kiểm tra AppUser + hash mật khẩu
        │              └─ trả userId, roles, permissions…
        │
        ├─ JwtTokenService phát accessToken + refreshToken
        ├─ lưu AuthToken vào AuthDb
        └─ trả JSON token về Frontend

Các request sau:
  Authorization: Bearer <accessToken>
  → Gateway → service đích → SmartAuth (JWT) → [Authorize]
```

| Bước | Service | DB |
|------|---------|-----|
| Verify mật khẩu | UsersService | UsersDb |
| Phát / lưu token | AuthService | AuthDb |
| Thu hồi khi logout | AuthService + Redis (`jti`) | AuthDb + Redis |

**Refresh:** `POST /api/auth/refresh` → AuthService đọc refresh token trong AuthDb → cấp access mới.  
**Me / sessions:** AuthService (+ có thể gọi Users để enrich hồ sơ).

---

### 3. Luồng phân quyền (Users ↔ Roles ↔ Permissions ↔ Positions)

Khi tạo/sửa tài khoản hoặc load menu:

```
UsersService
    │
    ├─ RolesApiClient ──────────► RolesService
    │                                  │
    │                                  └─ PermissionsApiClient ──► PermissionsService
    │                                                              (catalog Permission)
    │
    └─ PositionsApiClient ──────► PositionsService
                                       └─ PermissionsApiClient ──► PermissionsService
```

```
PermissionsService   ← nguồn sự thật mã quyền (seed)
        ▲
        │ HTTP
RolesService / PositionsService   ← gắn quyền vào role / chức vụ
        ▲
        │ HTTP
UsersService   ← user có role + position → claim trên JWT (qua Auth login)
        ▲
Frontend   ← ẩn/hiện tab theo permission
```

**DepartmentsService / TypesService** độc lập hơn: CRUD trên DB riêng, ít gọi chéo (Types được Contracts gọi để lấy tên loại HĐ).

---

### 4. Luồng hồ sơ nhân sự & HR (Profiles + Contracts + …)

```
Frontend tab "Hồ sơ nhân sự"
        │
        ▼
UserProfilesService (:5007)
        ├─ UserProfilesDb (CV JSON, avatar path)
        ├─ AvatarStorage → wwwroot/uploads/avatars
        └─ UsersApiClient → UsersService (đồng bộ tên / ensure user)

Trên CV / tab riêng:
        │
        ├─ ContractsService     ──Users──► UsersService
        │                   └──Types──► TypesService
        ├─ InsuranceService     ──Users──► UsersService
        ├─ CertificatesService  ──Users──► UsersService
        ├─ ExperiencesService   ──Users──► UsersService
        └─ ResearchWorksService ──Users──► UsersService
```

Mỗi HR service lưu **StaffId / UserId** (GUID tham chiếu), không FK sang UsersDb.  
Tên nhân sự / username lấy lúc đọc qua `UsersApiClient` (enrich Dto).

**Avatar:** `GET /uploads/avatars/...` → Gateway proxy → UserProfilesService static files.

---

### 5. Luồng học viên ↔ lớp (HTTP + RabbitMQ)

Hai chiều đồng bộ (eventual consistency):

#### A) Ghi danh từ tab Lớp học

```
POST /api/classes/{id}/students
        │
        ▼
ClassService
        ├─ ghi ClassEnrollment → ClassDb
        ├─ (có thể) StudentApiClient lấy tên HV
        └─ publish StudentEnrolledEvent ──RabbitMQ──┐
                                                     │
                    ┌────────────────────────────────┤
                    ▼                                ▼
            StudentService                    NotificationService
            consumer: cập nhật                consumer: ghi AuditLog
            Student.ClassRoomId /
            ClassCode / ClassName
            → StudentDb
```

#### B) Chọn lớp từ form Học viên

```
PUT /api/students/{id}  (có ClassRoomId)
        │
        ▼
StudentService
        ├─ cập nhật Student → StudentDb
        └─ publish StudentClassChangedEvent ──RabbitMQ──┐
                                                         │
                    ┌────────────────────────────────────┤
                    ▼                                    ▼
            ClassService                          NotificationService
            consumer: cập nhật                    AuditLog
            ClassEnrollments
```

#### C) Đổi tên / xóa lớp

```
ClassService publish ClassUpdatedEvent / ClassDeletedEvent
        │
        ▼
StudentService consumer → cập nhật hoặc xóa ClassCode/ClassName/ClassRoomId trên HV
NotificationService consumer → AuditLog
```

#### D) Xóa học viên

```
StudentService publish StudentDeletedEvent
        │
        ▼
ClassService consumer → xóa enrollment liên quan
NotificationService → AuditLog
```

**Redis:** Student/Class cache danh sách; khi ghi → invalidate.  
**ClassApiClient / StudentApiClient:** đọc chéo có cache Redis (`CacheKeys`, `CacheTtl`).

---

### 6. Luồng nhật ký sự kiện (Notification)

```
Mọi event lớp / học viên (Created, Updated, Deleted, Enrolled, …)
        │
        ▼ RabbitMQ
NotificationService consumers
        │
        ▼
AuditLog → NotificationDb
        │
Frontend GET /api/auditlogs ← Gateway ← NotificationService (có thể cache Redis)
```

Notification **không** là nguồn sự thật nghiệp vụ — chỉ audit.

---

### 7. Luồng gọi chéo nội bộ (bỏ qua Gateway)

```
┌────────────────┐   X-Internal-Service-Key   ┌────────────────┐
│ ContractsSvc   │ ─────────────────────────► │ TypesService   │
│ :5012          │                            │ :5011          │
└────────────────┘                            └────────────────┘
```

- Base URL từ `*_SERVICE_URL` trong `.env`.  
- `InternalServiceKeyHandler` gắn key khi **gửi**.  
- Service nhận dùng `InternalServiceAuthHandler` (scheme Internal).  
- **Không** đi `:5080` (tránh vòng proxy, giảm latency).

---

### 8. Bảng “ai gọi ai”

| Service | Gọi HTTP tới | Publish / Consume RabbitMQ |
|---------|--------------|----------------------------|
| Gateway | (proxy) tất cả | — |
| AuthService | Users | — |
| UsersService | Roles, Positions, Profiles, Student | — |
| RolesService | Permissions | — |
| PositionsService | Permissions | — |
| PermissionsService | — | — |
| UserProfilesService | Users | — |
| DepartmentsService | — | — |
| TypesService | — | — |
| ContractsService | Types, Users | — |
| Insurance / Certificates / Experiences / ResearchWorks | Users | — |
| StudentService | Class | Publish Student*; Consume Class* / Enrolled / Unenrolled |
| ClassService | Student | Publish Class* / Enrolled; Consume StudentClassChanged / StudentDeleted |
| NotificationService | — | Consume hầu hết event lớp/HV → AuditLog |

---

### 9. Thứ tự khởi động (`start.sh`)

```
Docker (SQL + Redis + RabbitMQ)
    → DbInit tạo các database
    → chạy song song các service
         Permissions, Departments, Types, Profiles, Student, Notification, …
         wait-on port phụ thuộc rồi mới:
              Roles (cần Permissions)
              Positions (cần Permissions)
              Users (cần Roles + Profiles + …)
              Auth (cần Users)
              Contracts (cần Types + Users)
              Insurance/Certificates/… (cần Users)
         cuối: Gateway (đủ mọi port) → Frontend (đủ Gateway)
```

Đúng thứ tự để seed và HttpClient không gọi vào service chưa listen.

---

### 10. README từng service

Chi tiết cây thư mục + luồng trong process:

| | |
|--|--|
| [Gateway](Gateway/README.md) | [Shared](Shared/README.md) |
| [Auth](AuthService/README.md) | [Users](UsersService/README.md) |
| [Roles](RolesService/README.md) | [Permissions](PermissionsService/README.md) |
| [UserProfiles](UserProfilesService/README.md) | [Positions](PositionsService/README.md) |
| [Departments](DepartmentsService/README.md) | [Types](TypesService/README.md) |
| [Contracts](ContractsService/README.md) | [Insurance](InsuranceService/README.md) |
| [Certificates](CertificatesService/README.md) | [Experiences](ExperiencesService/README.md) |
| [ResearchWorks](ResearchWorksService/README.md) | [Student](StudentService/README.md) |
| [Class](ClassService/README.md) | [Notification](NotificationService/README.md) |

---

## Cấu trúc thư mục `backend/`

```
backend/
├── README.md
├── Gateway/                     # Cổng API (không có DB)
├── Shared/                      # Class library dùng chung
│
├── AuthService/
├── UsersService/
├── RolesService/
├── PermissionsService/
├── UserProfilesService/
├── PositionsService/
├── DepartmentsService/
├── TypesService/
├── ContractsService/
├── InsuranceService/
├── CertificatesService/
├── ExperiencesService/
├── ResearchWorksService/
├── StudentService/
├── ClassService/
└── NotificationService/
```

### Cấu trúc mỗi service domain (lặp lại)

```
XxxService/
├── Program.cs                 ← DI, JWT, CORS, DB, Redis/RabbitMQ (nếu có)
├── appsettings.json
├── XxxService.csproj
├── Controllers/               ← API HTTP ([Authorize], route api/…)
├── Dto/                       ← Request / response JSON
├── Entities/                  ← Model EF ↔ bảng SQL
├── Repositories/              ← Truy vấn DB (IXxxRepository)
├── Services/                  ← Logic nghiệp vụ (XxxAppService)
├── Data/
│   ├── XxxDbContext.cs
│   └── DatabaseBootstrap.cs   ← EnsureCreated / seed nhẹ
├── Messaging/                 ← HttpClient gọi service khác / MassTransit (tùy service)
└── Properties/
    └── launchSettings.json    ← Port (5001–5016)
```

### Luồng request trong 1 service

```
Controllers  →  Services  →  Repositories  →  Entities / DbContext
                    │
                    ├── Messaging (HttpClient nội bộ + X-Internal-Service-Key)
                    └── MassTransit (publish / consume RabbitMQ)  ← Student, Class, Notification
```

### Bootstrap chung (`Program.cs`)

1. `EnvLoader.Load()` — đọc `.env` ở thư mục gốc repo  
2. Controllers + JSON camelCase + OpenAPI  
3. `AddSharedJwtAuthentication` — JWT **hoặc** `X-Internal-Service-Key`  
4. `AddFrontendCors` — `FRONTEND_URL`  
5. Đăng ký DbContext + `Initialize*DatabaseAsync` (`EnsureCreated`)  
6. (Tùy service) Redis, HttpClient, MassTransit  
7. Pipeline: CORS → Authentication → Authorization → `MapControllers` → `/health`

---

## Nguyên lý hoạt động giữa các file trong service

Mỗi service domain tuân thủ **tách lớp rõ ràng**. File không gọi nhảy tầng (Controller không gọi thẳng Repository; Repository không gọi HttpClient).

### Vai trò từng lớp

| Thư mục / file | Vai trò | Được phép phụ thuộc |
|----------------|---------|---------------------|
| `Program.cs` | Đăng ký DI, middleware, khởi tạo DB | Shared + mọi lớp |
| `Controllers/` | Nhận HTTP, kiểm tra quyền, map status code | `Services`, `Dto`, Shared.Auth |
| `Dto/` | Shape JSON request/response (không chứa DB) | — |
| `Services/` | Nghiệp vụ: validate, map Entity↔Dto, gọi service khác | `Repositories`, `Messaging`, `Dto`, Shared |
| `Repositories/` | Truy vấn SQL qua EF (`DbContext`) | `Data`, `Entities`, Shared.Search |
| `Entities/` | Model bảng DB | — |
| `Data/*DbContext.cs` | `DbSet<>`, cấu hình EF | `Entities` |
| `Data/DatabaseBootstrap.cs` | `Add*Database` + `EnsureCreated` (+ patch cột) | Shared.Database |
| `Messaging/` | HttpClient nội bộ **hoặc** MassTransit consumer/publisher | Shared.Auth/Cache/Events |

### Sơ đồ phụ thuộc (trong 1 process)

```
                    ┌─────────────┐
   HTTP request ──► │ Controllers │  ← [Authorize], lấy User.GetUserId()
                    └──────┬──────┘
                           │ gọi IXxxAppService
                           ▼
                    ┌─────────────┐
                    │  Services   │  ← logic + map Dto
                    └──┬───────┬──┘
           IRepository │       │ IXxxApiClient (Messaging)
                       ▼       ▼
              ┌────────────┐  ┌──────────────┐
              │Repositories│  │ HttpClient   │──► service khác
              └─────┬──────┘  │ (+ Internal  │    (Types, Users…)
                    │         │   Key)       │
                    ▼         └──────────────┘
              ┌────────────┐
              │ DbContext  │──► SQL Server (DB riêng của service)
              │ + Entities │
              └────────────┘
```

### Ví dụ cụ thể: tạo hợp đồng (`ContractsService`)

Luồng `POST /api/contracts` (qua Gateway → port 5012):

```
1. Gateway          forward /api/contracts → ContractsService:5012
2. Middleware       SmartAuth: JWT (user) hoặc X-Internal-Service-Key (service)
3. ContractsController.Create
                      - [Authorize(Roles = Admin)]
                      - nhận CreateContractDto
                      - gọi _contracts.CreateAsync(dto)
4. ContractAppService.CreateAsync
                      - validate mã HĐ, ngày, status
                      - (nếu cần) _types.Get… / _users.Get… để enrich tên
                      - tạo Entity Contract
                      - gọi _contracts.AddAsync(entity)  // Repository
                      - map sang ContractDto trả về
5. ContractRepository
                      - _db.Contracts.Add(entity)
                      - SaveChangesAsync()
6. ContractsDbContext → ContractsDb (SQL)
7. Controller       return Ok(dto) / BadRequest(error)
```

**Ai làm gì:**

| Bước | File | Việc |
|------|------|------|
| Nhận HTTP | `Controllers/ContractsController.cs` | Parse query/body, phân quyền Admin vs user thường |
| Nghiệp vụ | `Services/ContractAppService.cs` | Rule nghiệp vụ, gọi Types/Users, map Dto |
| Đọc tên loại / user | `Messaging/TypesApiClient.cs`, `UsersApiClient.cs` | HTTP nội bộ, **không** query DB của service khác |
| Ghi DB | `Repositories/ContractRepository.cs` | LINQ / EF trên `Contracts` |
| Schema | `Entities/Contract.cs` + `Data/ContractsDbContext.cs` | Cột bảng |
| Khởi tạo DB | `Data/DatabaseBootstrap.cs` | `EnsureCreated` + SQL patch cột nếu thiếu |

### Cơ chế DI (`Program.cs`)

```csharp
// 1. Đọc .env gốc
EnvLoader.Load();

// 2. Auth + CORS (Shared)
AddSharedJwtAuthentication(...)
AddFrontendCors(...)

// 3. DB của service này thôi
AddContractsDatabase(...)           // → ContractsDbContext → ContractsDb

// 4. Gọi chéo service (HttpClient + gắn INTERNAL_SERVICE_KEY)
AddHttpClient<ITypesApiClient, TypesApiClient>(...)
  .AddHttpMessageHandler<InternalServiceKeyHandler>();
AddHttpClient<IUsersApiClient, UsersApiClient>(...)
  .AddHttpMessageHandler<InternalServiceKeyHandler>();

// 5. Đăng ký lớp nghiệp vụ (Scoped = 1 request = 1 instance)
AddScoped<IContractRepository, ContractRepository>();
AddScoped<IContractAppService, ContractAppService>();

// 6. Pipeline
UseCors → UseAuthentication → UseAuthorization → MapControllers
InitializeContractsDatabaseAsync()  // EnsureCreated khi start
```

Controller chỉ nhận `IContractAppService` qua constructor — không `new` Repository.

---

## Cơ chế chi tiết (xuyên service)

### 1. Database per service

- Mỗi service **một database** (`ContractsDb`, `UsersDb`, …) trên cùng SQL Server (`localhost,14333`).
- `DatabaseBootstrap` gọi Shared `AddServiceDatabase` / `InitializeServiceDatabaseAsync`:
  - Build connection string từ `.env` (`SQL_*` + `CONTRACTS_DATABASE`, …)
  - `EnsureCreatedAsync` (retry nếu SQL chưa sẵn sàng)
  - Một số service chạy thêm SQL patch cột/index.
- **Cấm** join / FK sang bảng DB của service khác. Tham chiếu chỉ lưu **id** (ví dụ `Contract.UserId`, `Contract.TypeItemId`).

### 2. Xác thực SmartAuth (JWT hoặc Internal Key)

```
Request vào service
        │
        ▼
  Có header X-Internal-Service-Key?
        │
   Có ──┼──► InternalServiceAuthHandler  (service → service)
        │         so khớp INTERNAL_SERVICE_KEY
        │
   Không─┘──► JwtBearer
                  validate issuer/audience/signature
                  kiểm tra jti có bị thu hồi trên Redis không
```

- Frontend / user: `Authorization: Bearer <access_token>` (do AuthService phát).
- Service A gọi Service B: HttpClient tự gắn `X-Internal-Service-Key` nhờ `InternalServiceKeyHandler`.
- Controller dùng `[Authorize]`, `[Authorize(Roles = …)]`, `User.GetUserId()` (Shared).

### 3. Gọi chéo service (HTTP sync)

Dùng khi cần **dữ liệu tức thì** từ service khác (tên user, tên loại HĐ…):

```
ContractAppService
    → IUsersApiClient.GetAllAsync()     → UsersService :5005
    → ITypesApiClient.GetNameMapAsync() → TypesService :5011
```

- Base URL lấy từ `*_SERVICE_URL` trong `.env`.
- Không đi qua Gateway (gọi thẳng port nội bộ).
- Kết quả thường map vào Dto (enrich), **không** copy cả bảng sang DB local (trừ pattern sync event của Student/Class).

### 4. RabbitMQ / MassTransit (async — Student ↔ Class ↔ Notification)

Dùng khi cần **đồng bộ sau khi ghi** mà không block request:

```
ClassService ghi danh
    → publish StudentEnrolledEvent
         ├── StudentService consumer  → cập nhật ClassRoomId trên Student
         └── NotificationService consumer → ghi AuditLog
```

| Thành phần | File |
|------------|------|
| Contract event | `Shared/Events/Events.cs` |
| Publish | trong AppService Student/Class (MassTransit `IPublishEndpoint`) |
| Consume | `Messaging/Messaging.cs` (Student, Class, Notification) |

**Eventual consistency:** DB hai bên có thể lệch vài trăm ms; chấp nhận để giữ độc lập database.

### 5. Redis cache

- Đăng ký: Shared `AddAppRedisCache`.
- Key/TTL: `Shared/Cache/CacheKeys.cs`, `CacheTtl.cs`.
- Student / Class / Notification: cache danh sách, chi tiết, kết quả gọi API ngoài (`ClassApiClient` cache `ExternalClassRoomDto`).
- Auth: `JwtRevocationStore` lưu `jti` đã logout/revoke.

Khi ghi dữ liệu → **invalidate** key liên quan (tránh đọc cũ).

### 6. Dto ↔ Entity

```
Client JSON (camelCase)
    ↔ Dto (CreateContractDto, ContractDto, …)
    ↔ Entity (Contract) trong Services
    ↔ Cột SQL qua EF
```

- `Dto/`: contract API ổn định với frontend.
- `Entities/`: phản ánh schema DB; không expose thẳng ra JSON nếu có field nội bộ.
- Mapping thường nằm trong `*AppService` (không để Controller map phức tạp).

### 7. Phân trang / tìm kiếm / import-export

| Nhu cầu | Shared | Dùng ở |
|---------|--------|--------|
| Page / pageSize / q | `Pagination/PagedQuery`, `PagedResult` | Controller → Service → Repository |
| Tìm gần đúng tiếng Việt | `Search/ApproximateSearch` | Repository (filter LINQ) |
| CSV / Excel | `ImportExport/TabularIO` | Service Export/Import; Controller trả file |

Pattern API lặp lại trên nhiều service: `GET`, `GET paged`, `GET export`, `GET import-template`, `POST import`, `GET {id}`, `POST`, `PUT`, `DELETE`.

### 8. Phân quyền trong Controller

```
[Authorize]                          ← bắt buộc đăng nhập (JWT hoặc internal)
[Authorize(Roles = AppRoles.Admin)]  ← chỉ Admin
[Authorize(Roles = AppRoles.All)]    ← Admin / Teacher / Student

if (!User.IsInRole(Admin))
    userId = User.GetUserId();       ← user thường chỉ xem dữ liệu của mình
```

Mã quyền chi tiết (`RESOURCE.ACTION`) nằm Shared `AppPermissions` — frontend dùng để ẩn/hiện menu; backend chủ yếu check Role (+ một số chỗ permission claim).

### 9. Gateway trong chuỗi gọi

```
Trình duyệt
  → Frontend :5173
  → Gateway :5080  (YARP path prefix → cluster)
  → XxxService :50xx
```

- Frontend **không** gọi thẳng `:5012`.
- Service↔service **không** bắt buộc qua Gateway (gọi thẳng URL nội bộ).

### 10. Health check

Mỗi service expose `GET /health`:

- Kiểm `Database.CanConnectAsync()`
- Trả `{ status, service, database }` — 200 hoặc 503

Dùng để `wait-on` trong `start.sh` và theo dõi khi debug.

---

## Tóm tắt quy tắc thiết kế

| Được làm | Không làm |
|----------|-----------|
| Controller mỏng → Service dày | Controller gọi thẳng `DbContext` |
| Repository chỉ đụng DB của mình | Repository gọi HttpClient |
| Lưu `UserId` / `TypeItemId` tham chiếu | FK SQL sang `UsersDb` / `TypesDb` |
| Enrich tên qua Messaging API | JOIN chéo database |
| Sync lớp–HV qua RabbitMQ | Gọi vòng hai service trong cùng transaction phân tán |
| JWT cho user, Internal key cho service | Để API mở không `[Authorize]` (trừ health/openapi) |

---

## Gateway (`5080`)

Không có Controllers/DB. Cấu hình YARP trong `Gateway/appsettings.json`.

| Path prefix | Service | Port |
|-------------|---------|------|
| `/api/students` | StudentService | 5001 |
| `/api/auditlogs` | NotificationService | 5002 |
| `/api/classes` | ClassService | 5003 |
| `/api/auth` | AuthService | 5004 |
| `/api/users` | UsersService | 5005 |
| `/api/roles` | RolesService | 5006 |
| `/api/userprofiles`, `/uploads/avatars` | UserProfilesService | 5007 |
| `/api/permissions` | PermissionsService | 5008 |
| `/api/positions` | PositionsService | 5009 |
| `/api/departments` | DepartmentsService | 5010 |
| `/api/types` | TypesService | 5011 |
| `/api/contracts` | ContractsService | 5012 |
| `/api/insurance-infos` | InsuranceService | 5013 |
| `/api/certificates` | CertificatesService | 5014 |
| `/api/experiences` | ExperiencesService | 5015 |
| `/api/research-works` | ResearchWorksService | 5016 |

Mỗi route có cặp path gốc + `{**catch-all}`.

---

## Shared/ — thư viện dùng chung

```
Shared/
├── Shared.csproj
├── Auth/
│   ├── AppPermissions.cs              ← Mã quyền RESOURCE.ACTION
│   ├── AppRoles.cs                    ← Admin / Teacher / Student
│   ├── ClaimsPrincipalExtensions.cs   ← Lấy userId, permission từ claims
│   ├── InternalServiceAuthHandler.cs  ← Auth bằng X-Internal-Service-Key
│   ├── InternalServiceKeyHandler.cs   ← HttpClient gắn internal key
│   ├── JwtAuthExtensions.cs           ← Đăng ký JWT + scheme Internal
│   ├── JwtRevocationStore.cs          ← Thu hồi jti (Redis)
│   ├── JwtSettings.cs                 ← Cấu hình JWT từ env
│   └── RolePositionDefaults.cs        ← Mapping role ↔ chức vụ mặc định
├── Cache/
│   ├── CacheKeys.cs
│   ├── CacheTtl.cs
│   ├── DistributedCacheJsonExtensions.cs
│   └── RedisCacheExtensions.cs        ← AddAppRedisCache
├── Config/
│   ├── CorsExtensions.cs              ← CORS frontend
│   └── EnvLoader.cs                   ← Load .env gốc repo
├── Database/
│   ├── EfDatabaseExtensions.cs        ← DbContext + EnsureCreated
│   ├── ServiceDatabase.cs             ← Service → tên DB / biến env
│   ├── SqlConnectionBuilder.cs
│   └── SqlServerSettings.cs
├── Events/
│   └── Events.cs                      ← Contract RabbitMQ (lớp / HV)
├── ImportExport/
│   ├── ImportResult.cs
│   ├── TabularFileResult.cs
│   └── TabularIO.cs                   ← CSV / Excel
├── Pagination/
│   ├── PagedQuery.cs
│   └── QueryablePagingExtensions.cs
└── Search/
    └── ApproximateSearch.cs           ← Tìm gần đúng tiếng Việt
```

---

## Cấu trúc thư mục từng service

### Gateway — `5080` (không DB)

```
Gateway/
├── Gateway.csproj
├── Program.cs                     ← YARP reverse proxy + CORS + /health
├── appsettings.json               ← ReverseProxy routes / clusters
└── Properties/
    └── launchSettings.json        ← Port 5080
```

### AuthService — `5004` → `AuthDb`

Đăng nhập, JWT, refresh token, phiên.

```
AuthService/
├── AuthService.csproj
├── Program.cs
├── appsettings.json
├── Controllers/
│   └── AuthController.cs          ← api/Auth (login, refresh, me, logout, sessions…)
├── Dto/
│   └── AuthDtos.cs
├── Entities/
│   └── AuthToken.cs
├── Data/
│   ├── AuthDbContext.cs
│   └── DatabaseBootstrap.cs
├── Repositories/
│   ├── IAuthTokenRepository.cs
│   └── AuthTokenRepository.cs
├── Services/
│   ├── AuthAppService.cs
│   └── JwtTokenService.cs         ← Phát access / refresh token
├── Messaging/
│   └── UsersApiClient.cs          ← Verify mật khẩu qua UsersService
└── Properties/
    └── launchSettings.json
```

### UsersService — `5005` → `UsersDb`

Tài khoản người dùng, gắn role / chức vụ / hồ sơ / học viên.

```
UsersService/
├── UsersService.csproj
├── Program.cs
├── Controllers/
│   └── UsersController.cs         ← api/Users (+ verify, change-password)
├── Dto/
│   └── UserDtos.cs
├── Entities/
│   ├── AppUser.cs
│   └── UserPosition.cs
├── Data/
│   ├── UsersDbContext.cs
│   └── DatabaseBootstrap.cs
├── Repositories/
│   ├── IUserRepository.cs
│   └── UserRepository.cs
├── Services/
│   ├── UserAppService.cs
│   └── UserSeedService.cs         ← Seed admin / teacher / student từ .env
├── Messaging/
│   ├── RolesApiClient.cs
│   ├── PositionsApiClient.cs
│   ├── ProfilesApiClient.cs
│   └── StudentApiClient.cs
└── Properties/
    └── launchSettings.json
```

### RolesService — `5006` → `RolesDb`

Vai trò và quyền gắn với role.

```
RolesService/
├── RolesService.csproj
├── Program.cs
├── Controllers/
│   └── RolesController.cs         ← api/Roles (+ by-name/{name})
├── Dto/
│   └── RoleDtos.cs
├── Entities/
│   ├── AppRole.cs
│   └── RolePermission.cs
├── Data/
│   ├── RolesDbContext.cs
│   └── DatabaseBootstrap.cs
├── Repositories/
│   ├── IRoleRepository.cs
│   └── RoleRepository.cs
├── Services/
│   ├── RoleAppService.cs
│   └── RoleSeedService.cs
├── Messaging/
│   └── PermissionsApiClient.cs
└── Properties/
    └── launchSettings.json
```

### PermissionsService — `5008` → `PermissionsDb`

Catalog quyền hệ thống (không gọi service khác).

```
PermissionsService/
├── PermissionsService.csproj
├── Program.cs
├── appsettings.json
├── Controllers/
│   └── PermissionsController.cs   ← api/Permissions (+ by-code/{code})
├── Dto/
│   └── PermissionDtos.cs
├── Entities/
│   └── Permission.cs
├── Data/
│   ├── PermissionsDbContext.cs
│   └── DatabaseBootstrap.cs
├── Repositories/
│   ├── IPermissionRepository.cs
│   └── PermissionRepository.cs
├── Services/
│   ├── PermissionAppService.cs
│   └── PermissionSeedService.cs   ← Seed catalog quyền
└── Properties/
    └── launchSettings.json
```

### UserProfilesService — `5007` → `UserProfilesDb`

Hồ sơ nhân sự, CV (`cvLayoutJson` / `cvContentJson`), avatar.

```
UserProfilesService/
├── UserProfilesService.csproj
├── Program.cs
├── appsettings.json
├── Controllers/
│   └── UserProfilesController.cs  ← api/userprofiles (me, avatar, CV, ensure…)
├── Dto/
│   └── UserProfileDtos.cs
├── Entities/
│   └── UserProfile.cs
├── Data/
│   ├── UserProfilesDbContext.cs
│   └── DatabaseBootstrap.cs
├── Repositories/
│   └── UserProfileRepository.cs
├── Services/
│   ├── UserProfileAppService.cs
│   └── AvatarStorageService.cs    ← Lưu file ảnh
├── Messaging/
│   └── UsersApiClient.cs
├── wwwroot/
│   └── uploads/
│       └── avatars/               ← File avatar (Gateway proxy /uploads/avatars)
└── Properties/
    └── launchSettings.json
```

### PositionsService — `5009` → `PositionsDb`

Chức vụ + quyền theo chức vụ.

```
PositionsService/
├── PositionsService.csproj
├── Program.cs
├── appsettings.json
├── Controllers/
│   └── PositionsController.cs     ← api/Positions (+ resolve, by-code)
├── Dto/
│   └── PositionDtos.cs
├── Entities/
│   ├── Position.cs
│   └── PositionPermission.cs
├── Data/
│   ├── PositionsDbContext.cs
│   └── DatabaseBootstrap.cs
├── Repositories/
│   ├── IPositionRepository.cs
│   └── PositionRepository.cs
├── Services/
│   ├── PositionAppService.cs
│   └── PositionSeedService.cs
├── Messaging/
│   └── PermissionsApiClient.cs
└── Properties/
    └── launchSettings.json
```

### DepartmentsService — `5010` → `DepartmentsDb`

Phòng ban (cây thư mục).

```
DepartmentsService/
├── DepartmentsService.csproj
├── Program.cs
├── appsettings.json
├── Controllers/
│   └── DepartmentsController.cs   ← api/Departments (+ tree, by-code)
├── Dto/
│   └── DepartmentDtos.cs
├── Entities/
│   └── Department.cs
├── Data/
│   ├── DepartmentsDbContext.cs
│   └── DatabaseBootstrap.cs
├── Repositories/
│   ├── IDepartmentRepository.cs
│   └── DepartmentRepository.cs
├── Services/
│   ├── DepartmentAppService.cs
│   └── DepartmentSeedService.cs
└── Properties/
    └── launchSettings.json
```

### TypesService — `5011` → `TypesDb`

Danh mục loại (HĐ, BH, chứng chỉ…).

```
TypesService/
├── TypesService.csproj
├── Program.cs
├── appsettings.json
├── Controllers/
│   └── TypesController.cs         ← api/Types
├── Dto/
│   └── TypeDtos.cs
├── Entities/
│   └── CatalogType.cs
├── Data/
│   ├── TypesDbContext.cs
│   └── DatabaseBootstrap.cs
├── Repositories/
│   ├── ITypeRepository.cs
│   └── TypeRepository.cs
├── Services/
│   ├── TypeAppService.cs
│   └── TypeSeedService.cs         ← Seed catalog
└── Properties/
    └── launchSettings.json
```

### ContractsService — `5012` → `ContractsDb`

Hợp đồng lao động (gắn user + loại HĐ).

```
ContractsService/
├── ContractsService.csproj
├── Program.cs
├── appsettings.json
├── Controllers/
│   └── ContractsController.cs     ← api/Contracts (+ expiring, assign)
├── Dto/
│   └── ContractDtos.cs
├── Entities/
│   └── Contract.cs
├── Data/
│   ├── ContractsDbContext.cs
│   └── DatabaseBootstrap.cs
├── Repositories/
│   ├── IContractRepository.cs
│   └── ContractRepository.cs
├── Services/
│   └── ContractAppService.cs
├── Messaging/
│   ├── TypesApiClient.cs
│   └── UsersApiClient.cs
└── Properties/
    └── launchSettings.json
```

### InsuranceService — `5013` → `InsuranceDb`

Thông tin bảo hiểm gắn nhân sự.

```
InsuranceService/
├── InsuranceService.csproj
├── Program.cs
├── appsettings.json
├── Controllers/
│   └── InsuranceInfosController.cs  ← api/insurance-infos (+ expiring)
├── Dto/
│   └── InsuranceDtos.cs
├── Entities/
│   └── InsuranceInfo.cs
├── Data/
│   ├── InsuranceDbContext.cs
│   └── DatabaseBootstrap.cs
├── Repositories/
│   ├── IInsuranceRepository.cs
│   └── InsuranceRepository.cs
├── Services/
│   └── InsuranceAppService.cs
├── Messaging/
│   └── UsersApiClient.cs
└── Properties/
    └── launchSettings.json
```

### CertificatesService — `5014` → `CertificatesDb`

Chứng chỉ gắn nhân sự.

```
CertificatesService/
├── CertificatesService.csproj
├── Program.cs
├── appsettings.json
├── Controllers/
│   └── CertificatesController.cs  ← api/certificates (+ expiring)
├── Dto/
│   └── CertificateDtos.cs
├── Entities/
│   └── Certificate.cs
├── Data/
│   ├── CertificatesDbContext.cs
│   └── DatabaseBootstrap.cs
├── Repositories/
│   ├── ICertificateRepository.cs
│   └── CertificateRepository.cs
├── Services/
│   └── CertificateAppService.cs
├── Messaging/
│   └── UsersApiClient.cs
└── Properties/
    └── launchSettings.json
```

### ExperiencesService — `5015` → `ExperiencesDb`

Kinh nghiệm làm việc gắn nhân sự.

```
ExperiencesService/
├── ExperiencesService.csproj
├── Program.cs
├── appsettings.json
├── Controllers/
│   └── ExperiencesController.cs   ← api/experiences
├── Dto/
│   └── ExperienceDtos.cs
├── Entities/
│   └── Experience.cs
├── Data/
│   ├── ExperiencesDbContext.cs
│   └── DatabaseBootstrap.cs
├── Repositories/
│   ├── IExperienceRepository.cs
│   └── ExperienceRepository.cs
├── Services/
│   └── ExperienceAppService.cs
├── Messaging/
│   └── UsersApiClient.cs
└── Properties/
    └── launchSettings.json
```

### ResearchWorksService — `5016` → `ResearchWorksDb`

Công trình nghiên cứu gắn nhân sự.

```
ResearchWorksService/
├── ResearchWorksService.csproj
├── Program.cs
├── appsettings.json
├── Controllers/
│   └── ResearchWorksController.cs ← api/research-works
├── Dto/
│   └── ResearchWorkDtos.cs
├── Entities/
│   └── ResearchWork.cs
├── Data/
│   ├── ResearchWorksDbContext.cs
│   └── DatabaseBootstrap.cs
├── Repositories/
│   ├── IResearchWorkRepository.cs
│   └── ResearchWorkRepository.cs
├── Services/
│   └── ResearchWorkAppService.cs
├── Messaging/
│   └── UsersApiClient.cs
└── Properties/
    └── launchSettings.json
```

### StudentService — `5001` → `StudentDb`

Học viên + đồng bộ lớp qua RabbitMQ + Redis cache.

```
StudentService/
├── StudentService.csproj
├── Program.cs
├── appsettings.json
├── Controllers/
│   └── StudentsController.cs      ← api/Students
├── Dto/
│   └── StudentDtos.cs
├── Entities/
│   └── Student.cs
├── Data/
│   ├── StudentDbContext.cs
│   └── DatabaseBootstrap.cs
├── Repositories/
│   ├── IStudentRepository.cs
│   └── StudentRepository.cs
├── Services/
│   ├── IStudentAppService.cs
│   ├── StudentAppService.cs
│   └── StudentCodeGenerator.cs    ← Mã HV001, HV002, …
├── Messaging/
│   └── Messaging.cs               ← ClassApiClient + MassTransit consumers
│                                  ← (Enrolled / Unenrolled / ClassUpdated / ClassDeleted)
└── Properties/
    └── launchSettings.json
```

### ClassService — `5003` → `ClassDb`

Lớp học, ghi danh, sync với Student qua RabbitMQ + Redis.

```
ClassService/
├── ClassService.csproj
├── Program.cs
├── appsettings.json
├── Controllers/
│   └── ClassesController.cs       ← api/Classes (+ POST {id}/students)
├── Dto/
│   └── ClassDtos.cs
├── Entities/
│   └── ClassRoom.cs               ← gồm ClassRoom + ClassEnrollment
├── Data/
│   ├── ClassDbContext.cs
│   └── DatabaseBootstrap.cs
├── Repositories/
│   ├── IClassRepository.cs
│   └── ClassRepository.cs
├── Services/
│   ├── IClassAppService.cs
│   └── ClassAppService.cs
├── Messaging/
│   └── Messaging.cs               ← StudentApiClient + consumers
│                                  ← (StudentClassChanged, StudentDeleted)
└── Properties/
    └── launchSettings.json
```

### NotificationService — `5002` → `NotificationDb`

Audit log từ event RabbitMQ.

```
NotificationService/
├── NotificationService.csproj
├── Program.cs
├── appsettings.json
├── Controllers/
│   └── AuditLogsController.cs     ← api/AuditLogs
├── Dto/
│   └── AuditLogDtos.cs
├── Entities/
│   └── AuditLog.cs
├── Data/
│   ├── NotificationDbContext.cs
│   └── DatabaseBootstrap.cs
├── Repositories/
│   ├── IAuditLogRepository.cs
│   └── AuditLogRepository.cs
├── Services/
│   ├── IAuditLogService.cs
│   └── AuditLogService.cs
├── Messaging/
│   └── Messaging.cs               ← MassTransit consumers ghi nhật ký
│                                  ← (Class* / Student* events)
└── Properties/
    └── launchSettings.json
```

---

## Messaging — tóm tắt

| Loại | Service |
|------|---------|
| **Chỉ HttpClient** | Auth, Users, Roles, UserProfiles, Positions, Contracts, Insurance, Certificates, Experiences, ResearchWorks |
| **MassTransit (RabbitMQ)** | Student, Class, Notification |
| **Không có `Messaging/`** | Permissions, Departments, Types, Gateway |

Gọi chéo service luôn kèm `INTERNAL_SERVICE_KEY` (handler Shared). Không join SQL chéo database.

---

## Port & database

| Port | Service | Database |
|------|---------|----------|
| 5080 | Gateway | — |
| 5001 | StudentService | StudentDb |
| 5002 | NotificationService | NotificationDb |
| 5003 | ClassService | ClassDb |
| 5004 | AuthService | AuthDb |
| 5005 | UsersService | UsersDb |
| 5006 | RolesService | RolesDb |
| 5007 | UserProfilesService | UserProfilesDb |
| 5008 | PermissionsService | PermissionsDb |
| 5009 | PositionsService | PositionsDb |
| 5010 | DepartmentsService | DepartmentsDb |
| 5011 | TypesService | TypesDb |
| 5012 | ContractsService | ContractsDb |
| 5013 | InsuranceService | InsuranceDb |
| 5014 | CertificatesService | CertificatesDb |
| 5015 | ExperiencesService | ExperiencesDb |
| 5016 | ResearchWorksService | ResearchWorksDb |

---

## Biến môi trường (`.env` ở gốc repo)

Mỗi service gọi `EnvLoader.Load()` → đọc `.env` gốc. Mẫu: `cp .env.example .env`.

| Nhóm | Biến quan trọng |
|------|-----------------|
| Runtime | `ASPNETCORE_ENVIRONMENT`, `FRONTEND_URL`, `GATEWAY_URL`, `VITE_API_URL` |
| SQL | `SQL_SERVER`, `SQL_USER`, `SQL_PASSWORD`, `*_DATABASE` |
| JWT | `JWT_SECRET`, `JWT_ISSUER`, `JWT_AUDIENCE`, `JWT_EXPIRY_MINUTES`, `JWT_REFRESH_EXPIRY_DAYS` |
| Nội bộ | `INTERNAL_SERVICE_KEY` |
| Seed users | `SEED_ADMIN_*`, `SEED_TEACHER_*`, `SEED_STUDENT_*` |
| RabbitMQ | `RABBITMQ_*`, `RabbitMQ__Host`, `RabbitMQ__Username`, … |
| Redis | `REDIS_HOST`, `REDIS_PORT`, `REDIS_CONNECTION` |
| Service URL | `*_SERVICE_URL` (HttpClient giữa services) |

Tổng quan project (cây thư mục gốc, chạy app): [`../README.md`](../README.md).
