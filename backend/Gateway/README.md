# Gateway

API Gateway (YARP reverse proxy). Port **5080**. Không có database / Controllers nghiệp vụ.

Frontend chỉ gọi Gateway; Gateway forward sang từng microservice theo path.

## Cấu trúc thư mục

```
Gateway/
├── Gateway.csproj
├── Program.cs                     ← YARP + CORS + /health
├── appsettings.json               ← ReverseProxy: Routes + Clusters
└── Properties/
    └── launchSettings.json        ← http://localhost:5080
```

---

## Nguyên lý hoạt động chi tiết

### Gateway làm gì / không làm gì

| Có làm | Không làm |
|--------|-----------|
| Nhận HTTP từ frontend (`:5173` → `:5080`) | Không chứa Controllers nghiệp vụ |
| Match URL → chọn cluster (service đích) | Không có database riêng |
| Forward request **nguyên method, path, header, body** | Không validate JWT (để service đích làm) |
| Trả lại response của service về client | Không chứa logic CRUD |
| Bật CORS cho browser | Không gọi RabbitMQ / Redis |

Gateway là **cổng vào duy nhất** phía public; service↔service vẫn gọi thẳng port nội bộ (không bắt buộc qua Gateway).

### Startup (`Program.cs`)

```
1. EnvLoader.Load()              ← đọc .env gốc (Shared)
2. AddReverseProxy()
     .LoadFromConfig("ReverseProxy")   ← Routes + Clusters từ appsettings.json
3. AddFrontendCors()             ← Allow FRONTEND_URL
4. UseCors("AllowFrontend")
5. MapReverseProxy()             ← mọi request API đi qua đây
6. MapGet("/health")             ← health riêng của Gateway
7. Run()                         ← lắng nghe :5080
```

### Cơ chế YARP: Route → Cluster → Destination

```
Request:  GET http://localhost:5080/api/contracts/paged?page=1
                │
                ▼
         Match Routes trong appsettings.json
                │  Path = /api/contracts/{**catch-all}
                │  → ClusterId = "contracts-cluster"
                ▼
         Clusters["contracts-cluster"]
                │  Destinations.Address = http://localhost:5012/
                ▼
         Forward tới ContractsService:5012
                │  giữ nguyên path /api/contracts/paged?page=1
                ▼
         Response ContractsService → trả về browser
```

**Hai khái niệm trong `appsettings.json`:**

| Khái niệm | Ý nghĩa |
|-----------|---------|
| **Route** | Điều kiện match (chủ yếu `Path`) + `ClusterId` đích |
| **Cluster** | Nhóm destination (ở đây mỗi cluster **1** service URL) |

Mỗi API thường có **2 route**:

```json
"contracts-root-route": {
  "ClusterId": "contracts-cluster",
  "Match": { "Path": "/api/contracts" }
},
"contracts-route": {
  "ClusterId": "contracts-cluster",
  "Match": { "Path": "/api/contracts/{**catch-all}" }
}
```

- Path gốc: `/api/contracts`
- Path con: `/api/contracts/paged`, `/api/contracts/{id}`, …

`{**catch-all}` = mọi đoạn path còn lại.

### Header & auth đi qua Gateway thế nào

```
Browser
  Authorization: Bearer <jwt>
  Content-Type: application/json
        │
        ▼  YARP forward (giữ header)
ContractsService
  UseAuthentication → SmartAuth (JWT)
  [Authorize] trên Controller
```

- Gateway **không** strip JWT.
- Gateway **không** thêm `X-Internal-Service-Key` (key đó chỉ dùng khi service gọi service).
- Cookie / CORS: browser gọi từ `http://localhost:5173` → cần `UseCors` trên Gateway trước khi proxy.

### CORS

```
Frontend origin (FRONTEND_URL, mặc định http://localhost:5173)
        │
        ▼
Gateway AddFrontendCors / UseCors("AllowFrontend")
        │
        ▼  preflight OPTIONS + Allow-Origin
Browser được phép gọi :5080
```

Nếu tắt CORS trên Gateway, trình duyệt chặn gọi API dù service đích vẫn chạy.

### Ví dụ end-to-end

**Đăng nhập**

```
POST /api/auth/login
  → Gateway match auth-cluster → AuthService:5004
  → AuthService trả accessToken + refreshToken
  → Frontend lưu token, gắn Bearer các request sau
```

**Lấy danh sách hợp đồng**

```
GET /api/contracts/paged?page=1
  Header: Authorization: Bearer …
  → Gateway → ContractsService:5012
  → JWT hợp lệ → ContractAppService → ContractsDb
  → JSON paged → Gateway → Frontend
```

**Avatar**

```
GET /uploads/avatars/xxx.webp
  → Gateway match userprofiles-uploads-route
  → UserProfilesService:5007 (static wwwroot)
```

### Health

- `GET http://localhost:5080/health` → `{ status: "healthy", service: "Gateway" }`
- Không kiểm tra SQL (Gateway không có DB).
- `start.sh` dùng `wait-on tcp:5080` trước khi mở frontend.

### Lỗi thường gặp

| Triệu chứng | Nguyên nhân thường gặp |
|-------------|------------------------|
| 404 từ Gateway | Path chưa khai báo trong Routes |
| 502 / connection refused | Service đích chưa chạy / sai port trong Clusters |
| CORS error trên browser | Thiếu CORS Gateway hoặc `FRONTEND_URL` sai |
| 401 từ service | Token thiếu/hết hạn — không phải lỗi proxy |

---

## Route chính (`appsettings.json`)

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
| `/api/courses` | CoursesService | 5017 |
| `/api/chapters` | ChaptersService | 5018 |
| `/api/lessons` | LessonsService | 5019 |
| `/api/articles` | ArticlesService | 5020 |
| `/api/qa` | QaService | 5021 |

Mỗi route thường có cặp path gốc + `{**catch-all}`. Chi tiết use case định tuyến: mục **Sơ đồ Use Case §7**.

---

## Chi tiết từng file & biến cấu hình

### `Program.cs`
| Bước / API | Việc |
|------------|------|
| `EnvLoader.Load()` | Đọc `.env` gốc → env vars |
| `AddReverseProxy().LoadFromConfig("ReverseProxy")` | Nạp Routes + Clusters |
| `AddFrontendCors` / `UseCors("AllowFrontend")` | CORS theo `FRONTEND_URL` |
| `MapReverseProxy()` | Mọi path API đi qua YARP |
| `MapGet("/health")` | `{ status, service: "Gateway" }` — không check SQL |

### `appsettings.json` — section `ReverseProxy`
| Khóa | Ý nghĩa |
|------|---------|
| `Routes.*.ClusterId` | Tên cluster đích |
| `Routes.*.Match.Path` | Pattern URL (`/api/xxx` hoặc `/api/xxx/{**catch-all}`) |
| `Clusters.*.Destinations.*.Address` | URL service (`http://localhost:50xx/`) |

Ví dụ: `student-cluster` → `http://localhost:5001/`; route match `/api/students/{**catch-all}`.

### `Properties/launchSettings.json`
`applicationUrl` = `http://localhost:5080`.

### `Gateway.csproj`
Reference YARP + project `Shared` (Config/CORS).

Chi tiết kiến trúc chung: [`../README.md`](../README.md) · Shared: [`../Shared/README.md`](../Shared/README.md).

---

## Sơ đồ Use Case — Use Case Diagram

**Hệ thống:** Gateway (YARP reverse proxy, port **5080**)  
**Actors chính:** Frontend / Browser, Ops / start.sh.  
**Actors phụ (supporting):** Các microservice đích (Auth, Users, Contracts, …).

> Gateway **không** có use case nghiệp vụ CRUD. Use case dưới đây là trách nhiệm **cổng vào**: CORS, match route, forward HTTP, health, proxy avatar.

### 1. Sơ đồ tổng quan

```mermaid
flowchart TB
    subgraph Actors["Actors"]
        FE(["«actor»<br/>Frontend / Browser"])
        Ops(["«actor»<br/>Ops / start.sh"])
        MS(["«actor»<br/>Microservices đích"])
    end

    subgraph System["«system» Gateway :5080"]
        UC01(["UC-01 Cho phép CORS từ Frontend"])
        UC02(["UC-02 Định tuyến request API theo path"])
        UC03(["UC-03 Forward method / header / body"])
        UC04(["UC-04 Trả response service về client"])
        UC05(["UC-05 Proxy file avatar tĩnh"])
        UC06(["UC-06 Kiểm tra sức khỏe Gateway"])
    end

    FE --> UC01
    FE --> UC02
    FE --> UC05
    Ops --> UC06

    UC02 -.->|«include»| UC03
    UC03 -.->|«include»| UC04
    UC02 -.->|«include» match Route → Cluster| MS
    UC05 -.->|«include»| MS
    UC03 -.->|«extend» giữ Authorization Bearer| UC03
```

> Mermaid không có kiểu `usecaseDiagram` chuẩn UML; sơ đồ trên dùng flowchart với stereotype «actor» / «system» / quan hệ `include` / `extend`.

### 2. Sơ đồ theo gói chức năng

```mermaid
flowchart LR
    FE(["Frontend"])
    Ops(["Ops"])

    subgraph Edge["Gói: Edge / Browser"]
        E1([CORS preflight OPTIONS])
        E2([Allow FRONTEND_URL])
        E3([Single public entry :5080])
    end

    subgraph Proxy["Gói: Reverse proxy"]
        P1([Match Path → Cluster])
        P2([Forward nguyên vẹn])
        P3([Trả response về])
        P4([502 nếu service down])
    end

    subgraph Static["Gói: Static / Health"]
        S1([Proxy /uploads/avatars])
        S2([GET /health])
    end

    FE --> Edge
    FE --> Proxy
    FE --> S1
    Ops --> S2
```

### 3. Actors

| Actor | Loại | Mô tả |
|-------|------|--------|
| **Frontend / Browser** | Primary | SPA (`FRONTEND_URL`, mặc định `:5173`); mọi gọi API public đi qua `:5080` |
| **Ops / start.sh** | Primary | Kiểm tra `tcp:5080` / `GET /health` trước khi mở frontend |
| **Microservices đích** | Supporting | Auth `:5004`, Users `:5005`, … — nhận request đã forward; tự validate JWT |
| **Service↔Service** *(ngoài biên)* | — | Gọi thẳng port nội bộ + Internal Key; **không** bắt buộc qua Gateway |

### 4. Danh sách Use Case

| ID | Use Case | Actor chính | Include / Extend | API / cơ chế |
|----|----------|-------------|------------------|--------------|
| UC-01 | Cho phép CORS từ Frontend | Frontend | preflight OPTIONS; `AllowFrontend` theo `FRONTEND_URL` | Middleware `UseCors` |
| UC-02 | Định tuyến request API theo path | Frontend | include → match `Routes` → `ClusterId` → Destination | YARP `MapReverseProxy` |
| UC-03 | Forward method / header / body | Frontend | include từ UC-02; giữ `Authorization`, Content-Type, query | YARP forward |
| UC-04 | Trả response service về client | Frontend | include từ UC-03; status/body từ service đích | YARP response |
| UC-05 | Proxy file avatar tĩnh | Frontend | forward `/uploads/avatars/**` → UserProfiles `:5007` | Route `userprofiles-uploads-route` |
| UC-06 | Kiểm tra sức khỏe Gateway | Ops | không check SQL (không có DB) | `GET /health` |

### 5. Quan hệ Include / Extend

| Quan hệ | Từ → Đến | Ý nghĩa |
|---------|----------|---------|
| «include» | UC-02 → UC-03 → UC-04 | Mọi request API thành công: match → forward → trả response |
| «include» | UC-02 → Microservices | Cluster Destination = `http://localhost:50xx/` |
| «include» | UC-05 → UserProfilesService | Static avatar cùng cluster `userprofiles-cluster` |
| «extend» | UC-03 ← giữ Bearer JWT | Gateway **không** strip / validate JWT; service đích `[Authorize]` |
| «extend» | *(không)* Internal Key | Gateway **không** gắn `X-Internal-Service-Key` |

### 6. Ràng buộc & phạm vi Gateway

```text
«precondition» UC-02…UC-05
  └─ Path phải khai báo trong ReverseProxy:Routes
     (gốc /api/xxx + /api/xxx/{**catch-all})

UC-01 CORS
  └─ Origin = FRONTEND_URL; thiếu CORS → browser chặn dù service chạy

UC-02 Match
  ├─ Path chưa có route → 404 từ Gateway
  └─ Service đích down / sai port → 502 / connection refused

UC-03 Auth
  ├─ Gateway không validate JWT
  └─ 401/403 do service đích — không phải lỗi proxy

UC-06 Health
  └─ { status: "healthy", service: "Gateway" } — luôn healthy nếu process sống

Ngoài phạm vi Gateway
  ├─ Logic CRUD / BCrypt / EF / RabbitMQ / Redis
  └─ Gọi chéo service↔service (bypass Gateway)
```

### 7. Bản đồ path → use case định tuyến (UC-02)

| Path prefix | Cluster / Service | Port |
|-------------|-------------------|------|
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
| `/api/courses` | CoursesService | 5017 |
| `/api/chapters` | ChaptersService | 5018 |
| `/api/lessons` | LessonsService | 5019 |
| `/api/articles` | ArticlesService | 5020 |
| `/api/qa` | QaService | 5021 |

Mỗi API thường có **2 route** YARP: path gốc + `{**catch-all}`.

### 8. User Story Mapping (Gateway)

**Persona:** Frontend developer, Ops, end user (gián tiếp qua SPA).

```text
EPIC: Cổng vào duy nhất phía public (Gateway)
│
├─ ACTIVITY: Truy cập từ browser
│   ├─ US-01  SPA gọi API qua :5080 thay vì từng port service.
│   ├─ US-02  CORS cho phép origin FRONTEND_URL.
│   └─ US-03  Bearer JWT đi kèm request được forward nguyên vẹn.
│
├─ ACTIVITY: Định tuyến
│   ├─ US-04  Path /api/{resource} tới đúng microservice.
│   └─ US-05  Avatar /uploads/avatars proxy về UserProfiles.
│
└─ ACTIVITY: Vận hành
    ├─ US-06  GET /health để wait-on / readiness.
    └─ US-07  404/502 phản ánh cấu hình route hoặc service down.
```

| ID | Story | Priority | Cơ chế |
|----|-------|----------|--------|
| US-01 | Single entry | Must | `MapReverseProxy` `:5080` |
| US-02 | CORS | Must | `AddFrontendCors` |
| US-03 | Forward JWT | Must | YARP giữ header |
| US-04 | Path → cluster | Must | `appsettings.json` Routes |
| US-05 | Avatar proxy | Must | `userprofiles-uploads-route` |
| US-06 | Health | Must | `GET /health` |
| US-07 | Lỗi cấu hình | Should | 404 / 502 |
