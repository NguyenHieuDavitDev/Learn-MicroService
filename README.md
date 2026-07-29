# Quản lý Học viên & Nhân sự - Microservice

Project học microservice: quản lý học viên/lớp, tài khoản (auth, roles, permissions), hồ sơ nhân sự (CV), hợp đồng, bảo hiểm, chứng chỉ, kinh nghiệm, NCKH, khoá học (chương/bài), bài viết, hỏi đáp. Tech stack: ASP.NET, SQL Server, Redis, RabbitMQ, React TypeScript.

> **Kế hoạch thực hiện tiếp theo:** xem [Kế hoạch công việc (chi tiết)](#kế-hoạch-công-việc-chi-tiết) — inventory hiện trạng, 6 phase, checklist và Definition of Done.

---

## Trong folder có gì?

```
bai1/
├── .env / .env.example          # Cấu hình SQL, JWT, Redis, RabbitMQ, URL service
├── StudentManagement.slnx       # Solution .NET (tất cả service)
├── docker-compose.yml           # SQL Server + Redis + RabbitMQ
├── start.sh / stop.sh           # Chạy / dừng toàn bộ
├── package.json                 # npm start | stop | db:init | db:info
│
├── docker/
│   └── sql/                     # Script SQL hỗ trợ (init)
│
├── scripts/
│   ├── init-databases.sh        # Tạo DB cho từng service
│   ├── db-info.sh               # In thông tin kết nối SQL
│   └── port-utils.sh            # Kiểm tra / giải phóng port
│
├── tools/
│   └── DbInit/                  # Tool .NET tạo database (thay sqlcmd)
│
├── backend/                     # ASP.NET microservices
│   ├── Gateway/                 # API Gateway (YARP), port 5080
│   ├── Shared/                  # Thư viện dùng chung
│   │   ├── Auth/                # JWT, claims
│   │   ├── Cache/               # Redis
│   │   ├── Config/              # EnvLoader (.env)
│   │   ├── Database/            # Kết nối SQL
│   │   ├── Events/              # Message RabbitMQ
│   │   ├── ImportExport/        # Import/export
│   │   ├── Pagination/          # Phân trang
│   │   └── Search/              # Tìm kiếm
│   │
│   ├── AuthService/             # Đăng nhập / JWT / refresh token
│   ├── UsersService/            # Tài khoản người dùng
│   ├── RolesService/            # Vai trò
│   ├── PermissionsService/      # Quyền
│   ├── UserProfilesService/     # Hồ sơ nhân sự + CV + avatar
│   ├── PositionsService/        # Chức vụ
│   ├── DepartmentsService/      # Phòng ban
│   ├── TypesService/            # Danh mục loại (HĐ, BH, …)
│   ├── ContractsService/        # Hợp đồng lao động
│   ├── InsuranceService/        # Bảo hiểm
│   ├── CertificatesService/     # Chứng chỉ
│   ├── ExperiencesService/      # Kinh nghiệm làm việc
│   ├── ResearchWorksService/    # Công trình nghiên cứu
│   ├── CoursesService/          # Khoá học / bồi dưỡng
│   ├── ChaptersService/         # Chương học
│   ├── LessonsService/          # Bài học
│   ├── ArticlesService/         # Bài viết / tin tức
│   ├── QaService/               # Hỏi đáp
│   ├── StudentService/          # Học viên
│   ├── ClassService/            # Lớp học + ghi danh
│   └── NotificationService/     # Audit log từ RabbitMQ
│
└── frontend/                    # React + TypeScript (Vite), port 5173
    ├── public/
    ├── index.html
    ├── vite.config.ts
    └── src/
        ├── App.tsx              # Tab / routing theo quyền
        ├── main.tsx
        ├── index.css            # Style toàn app + CV resume
        ├── context/             # AuthContext
        ├── hooks/               # useStudents, useClasses, …
        ├── types/               # Kiểu TS (auth, userProfile, …)
        ├── services/            # API client gọi Gateway
        └── components/          # Màn hình quản lý + CV
            ├── layout/          # Sidebar
            ├── ui/              # Modal, Pagination, …
            ├── ProfileCvView.tsx
            ├── ProfileManagement.tsx
            └── …Management.tsx  # User, Role, Contract, …
```

### Mỗi service làm việc gì?

| Thư mục | Nhiệm vụ | Port | Database |
|---------|----------|------|----------|
| `Gateway` | Nhận request từ web, route sang service đúng | 5080 | — |
| `StudentService` | CRUD học viên | 5001 | `StudentDb` |
| `NotificationService` | Nghe RabbitMQ, lưu nhật ký (audit log) | 5002 | `NotificationDb` |
| `ClassService` | CRUD lớp, ghi danh / hủy ghi danh | 5003 | `ClassDb` |
| `AuthService` | Đăng nhập, JWT, refresh token | 5004 | `AuthDb` |
| `UsersService` | Quản lý tài khoản | 5005 | `UsersDb` |
| `RolesService` | Vai trò | 5006 | `RolesDb` |
| `UserProfilesService` | Hồ sơ nhân sự, CV layout/content, avatar | 5007 | `UserProfilesDb` |
| `PermissionsService` | Quyền truy cập | 5008 | `PermissionsDb` |
| `PositionsService` | Chức vụ | 5009 | `PositionsDb` |
| `DepartmentsService` | Phòng ban | 5010 | `DepartmentsDb` |
| `TypesService` | Danh mục loại (catalog) | 5011 | `TypesDb` |
| `ContractsService` | Hợp đồng lao động | 5012 | `ContractsDb` |
| `InsuranceService` | Bảo hiểm | 5013 | `InsuranceDb` |
| `CertificatesService` | Chứng chỉ | 5014 | `CertificatesDb` |
| `ExperiencesService` | Kinh nghiệm làm việc | 5015 | `ExperiencesDb` |
| `ResearchWorksService` | Công trình nghiên cứu | 5016 | `ResearchWorksDb` |
| `CoursesService` | Khoá học / bồi dưỡng | 5017 | `CoursesDb` |
| `ChaptersService` | Chương học | 5018 | `ChaptersDb` |
| `LessonsService` | Bài học | 5019 | `LessonsDb` |
| `ArticlesService` | Bài viết / tin tức | 5020 | `ArticlesDb` |
| `QaService` | Hỏi đáp | 5021 | `QaDb` |
| `Shared` | Auth, Config, Cache, Events, Database… | — | — |

### Cấu trúc mỗi service domain (giống nhau)

```
XxxService/
├── Program.cs
├── Controllers/     ← API HTTP
├── Dto/             ← Request/response
├── Entities/        ← Bảng database
├── Repositories/    ← Truy vấn SQL
├── Services/        ← Logic nghiệp vụ
├── Data/            ← DbContext + bootstrap DB
├── Messaging/       ← HTTP client / RabbitMQ (nếu có)
└── Properties/      ← launchSettings (port)
```

Chi tiết: [`backend/README.md`](backend/README.md)

Mỗi học viên có `ClassRoomId` (có thể null) để biết đang thuộc lớp nào. Đây là **khóa ngoại logic** trỏ sang `ClassDb` — không có FK SQL vì mỗi service sở hữu database riêng. Chi tiết: [Database per service](#database-per-service--1-service--1-database).

---

## Kiến trúc hệ thống

Hệ thống theo mô hình **API Gateway + Database-per-Service**: Frontend chỉ nói chuyện với Gateway; mỗi microservice sở hữu database riêng; đồng bộ chéo qua **HTTP nội bộ** (Internal Key) hoặc **RabbitMQ** (MassTransit).

### 1. Tổng quan kiến trúc (các tầng)

```mermaid
flowchart TB
    subgraph Client["Client"]
        FE["Frontend React :5173"]
        Browser["Browser"]
    end

    subgraph Edge["Edge"]
        GW["Gateway YARP :5080"]
    end

    subgraph Domain["Microservices :5001–5021"]
        IAM["IAM<br/>Auth · Users · Roles · Permissions · Positions"]
        HR["Nhân sự / CV<br/>Profiles · Depts · Types · Contracts · Insurance<br/>Certificates · Experiences · Research"]
        EDU["Đào tạo<br/>Students · Classes · Courses · Chapters · Lessons"]
        CMS["Nội dung<br/>Articles · Qa"]
        AUD["Notification<br/>AuditLogs"]
    end

    subgraph SharedLib["Shared.dll"]
        SH["Auth · Config · Database · Cache · Events · Pagination · ImportExport"]
    end

    subgraph Infra["Infrastructure Docker"]
        SQL[("SQL Server :14333<br/>21 databases")]
        Redis[("Redis :6379")]
        MQ[["RabbitMQ :5672 / UI :15672"]]
    end

    Browser --> FE
    FE -->|HTTP + JWT| GW
    GW --> IAM
    GW --> HR
    GW --> EDU
    GW --> CMS
    GW --> AUD

    IAM -.-> SharedLib
    HR -.-> SharedLib
    EDU -.-> SharedLib
    CMS -.-> SharedLib
    AUD -.-> SharedLib

    IAM --> SQL
    HR --> SQL
    EDU --> SQL
    CMS --> SQL
    AUD --> SQL

    IAM --> Redis
    EDU --> Redis
    EDU <--> MQ
    AUD <-- MQ
```

### 2. Bản đồ service theo domain

```mermaid
flowchart LR
    GW["Gateway :5080"]

    subgraph IAM["Identity & Access"]
        A4["Auth :5004"]
        A5["Users :5005"]
        A6["Roles :5006"]
        A8["Permissions :5008"]
        A9["Positions :5009"]
    end

    subgraph Org["Tổ chức & hồ sơ"]
        P7["Profiles :5007"]
        D10["Departments :5010"]
        T11["Types :5011"]
    end

    subgraph Staff["Hồ sơ nhân sự nghiệp vụ"]
        C12["Contracts :5012"]
        I13["Insurance :5013"]
        Ce14["Certificates :5014"]
        E15["Experiences :5015"]
        R16["Research :5016"]
    end

    subgraph Learn["Học viên & lớp"]
        S1["Students :5001"]
        Cl3["Classes :5003"]
        N2["Notification :5002"]
    end

    subgraph Course["Khóa học"]
        Co17["Courses :5017"]
        Ch18["Chapters :5018"]
        L19["Lessons :5019"]
    end

    subgraph Content["Nội dung"]
        Ar20["Articles :5020"]
        Q21["Qa :5021"]
    end

    GW --> IAM
    GW --> Org
    GW --> Staff
    GW --> Learn
    GW --> Course
    GW --> Content
```

### 3. Phụ thuộc liên service (HTTP sync)

```mermaid
flowchart TB
    Auth["AuthService"] -->|verify / profile / đổi MK| Users["UsersService"]
    Users -->|role + permissions| Roles["RolesService"]
    Users -->|positions + permissions| Positions["PositionsService"]
    Roles -->|validate PermissionIds| Perms["PermissionsService"]
    Positions -->|validate PermissionIds| Perms
    Users -->|ensure / sync-basic| Profiles["UserProfilesService"]
    Profiles -->|sync display| Users

    Contracts["ContractsService"] -->|TypeItemId| Types["TypesService"]
    Contracts -->|StaffId| Users
    Insurance["InsuranceService"] -->|StaffId| Users
    Certificates["CertificatesService"] -->|StaffId| Users
    Experiences["ExperiencesService"] -->|StaffId| Users
    Research["ResearchWorksService"] -->|StaffId| Users
    Courses["CoursesService"] -->|StaffId| Users
    Articles["ArticlesService"] -->|AuthorId| Users
    Qa["QaService"] -->|Asker / Responder| Users

    Chapters["ChaptersService"] -->|CourseId| Courses
    Lessons["LessonsService"] -->|ChapterId| Chapters

    Classes["ClassService"] <-->|HTTP enrich + RabbitMQ| Students["StudentService"]
    Classes -->|events| Notif["NotificationService"]
    Students -->|events| Notif
```

> Chi tiết port/DB/API: [`backend/README.md`](backend/README.md).

---

## Nguyên lý hoạt động

### 1. Luồng request từ trình duyệt

```mermaid
sequenceDiagram
    autonumber
    actor U as Người dùng
    participant FE as Frontend :5173
    participant GW as Gateway :5080
    participant Svc as XxxService :50xx
    participant DB as XxxDb SQL
    participant Ext as Service khác optional
    participant MQ as RabbitMQ optional

    U->>FE: Thao tác UI
    FE->>GW: HTTP + Bearer JWT
    GW->>GW: Match Path → Cluster
    GW->>Svc: Forward nguyên method/header/body
    Svc->>Svc: SmartAuth JWT hoặc Internal Key
    Svc->>Svc: Controller → AppService → Repository
    Svc->>DB: Đọc/ghi DB của chính nó
    opt Cần dữ liệu ngoài
        Svc->>Ext: HttpClient + X-Internal-Service-Key
    end
    opt Cần đồng bộ sau ghi
        Svc->>MQ: Publish event MassTransit
    end
    Svc-->>GW: Response JSON / file
    GW-->>FE: Trả về browser
```

### 2. Ba quy tắc cốt lõi

```mermaid
flowchart LR
    subgraph R1["① Database-per-service"]
        S1["Service A"] --> DB1[("DbA")]
        S2["Service B"] --> DB2[("DbB")]
        S1 -.->|KHÔNG JOIN| DB2
    end

    subgraph R2["② Giao tiếp"]
        HTTP["HTTP sync<br/>Internal Key"]
        EVT["RabbitMQ async<br/>eventual consistency"]
    end

    subgraph R3["③ Cổng vào duy nhất"]
        FE2["Frontend"] --> GW2["Gateway"]
        GW2 --> Many["21 domain services"]
        SVC2["Service ↔ Service"] -->|bypass Gateway| Direct["Port nội bộ"]
    end
```

| Quy tắc | Ý nghĩa thực tế trong project |
|---------|--------------------------------|
| **1 service = 1 DB** | `StudentService` chỉ dùng `StudentDb`; không query `ClassDb` |
| **HTTP sync** | Contracts → Types/Users; Chapters → Courses; Auth → Users verify |
| **Event async** | Class ↔ Student đồng bộ enrollment; Notification ghi AuditLog |
| **Gateway public** | Browser chỉ gọi `:5080`; CORS ở Gateway |
| **Shared.dll** | JWT SmartAuth, EnvLoader, EF bootstrap, Redis, TabularIO dùng chung |

### 3. Đăng nhập & gọi API có bảo vệ

```mermaid
flowchart TD
    A[POST /api/auth/login] --> B[AuthService]
    B --> C[UsersService verify password]
    C --> D[Phát JWT + lưu AuthToken]
    D --> E[Frontend lưu accessToken]
    E --> F[Request sau: Authorization Bearer]
    F --> G[Gateway forward]
    G --> H{SmartAuth}
    H -->|JWT hợp lệ + jti chưa revoke| I[Authorize theo Role/permission]
    H -->|X-Internal-Service-Key| J[Principal internal Admin]
    I --> K[Controller nghiệp vụ]
    J --> K
```

### 4. Ví dụ đồng bộ lớp ↔ học viên (event)

```mermaid
sequenceDiagram
    autonumber
    participant FE as Frontend
    participant Cl as ClassService
    participant MQ as RabbitMQ
    participant St as StudentService
    participant N as NotificationService

    FE->>Cl: POST /api/classes/{id}/students
    Cl->>Cl: Lưu ClassEnrollment + ClassDb
    Cl->>MQ: StudentEnrolledEvent
    MQ->>St: Consumer cập nhật ClassRoomId / Code / Name
    MQ->>N: Consumer ghi AuditLog
    Cl-->>FE: 200 ClassRoomDetailDto
```

Đây là **eventual consistency**: hai DB độc lập, đồng bộ sau vài trăm ms qua message bus.

---

## Database per service — 1 service = 1 database

Nguyên tắc microservice: **mỗi service chỉ được đọc/ghi database của chính nó**. Service khác trao đổi dữ liệu qua **API** hoặc **event RabbitMQ**, không join bảng chéo database.

### Ánh xạ service → database

| Service | Database | Login SQL | Bảng chính (ví dụ) | Port |
|---------|----------|-----------|--------------------|------|
| **StudentService** | `StudentDb` | `sa` | `Students` | 5001 |
| **NotificationService** | `NotificationDb` | `sa` | `AuditLogs` | 5002 |
| **ClassService** | `ClassDb` | `sa` | `ClassRooms`, `ClassEnrollments` | 5003 |
| **AuthService** | `AuthDb` | `sa` | Token / phiên đăng nhập | 5004 |
| **UsersService** | `UsersDb` | `sa` | Users | 5005 |
| **RolesService** | `RolesDb` | `sa` | Roles | 5006 |
| **UserProfilesService** | `UserProfilesDb` | `sa` | UserProfiles (CV JSON, avatar) | 5007 |
| **PermissionsService** | `PermissionsDb` | `sa` | Permissions | 5008 |
| **PositionsService** | `PositionsDb` | `sa` | Positions | 5009 |
| **DepartmentsService** | `DepartmentsDb` | `sa` | Departments | 5010 |
| **TypesService** | `TypesDb` | `sa` | Catalog types | 5011 |
| **ContractsService** | `ContractsDb` | `sa` | Contracts | 5012 |
| **InsuranceService** | `InsuranceDb` | `sa` | Insurances | 5013 |
| **CertificatesService** | `CertificatesDb` | `sa` | Certificates | 5014 |
| **ExperiencesService** | `ExperiencesDb` | `sa` | Experiences | 5015 |
| **ResearchWorksService** | `ResearchWorksDb` | `sa` | ResearchWorks | 5016 |
| **CoursesService** | `CoursesDb` | `sa` | Courses | 5017 |
| **ChaptersService** | `ChaptersDb` | `sa` | Chapters | 5018 |
| **LessonsService** | `LessonsDb` | `sa` | Lessons | 5019 |
| **ArticlesService** | `ArticlesDb` | `sa` | Articles | 5020 |
| **QaService** | `QaDb` | `sa` | QaItems | 5021 |
| **Gateway** | *(không có)* | — | — | 5080 |

Tất cả database chạy trên **một container SQL Server** (`localhost:14333`). Mọi kết nối dùng **một tài khoản SA** — cấu hình trong file **`.env`** ở thư mục gốc project.

### Sơ đồ (rút gọn — 2 pattern chính)

```
┌─────────────┐     HTTP API      ┌─────────────┐
│ StudentSvc  │◄─────────────────►│  ClassSvc   │
│  StudentDb  │                   │   ClassDb   │
└──────┬──────┘                   └──────┬──────┘
       │         RabbitMQ events         │
       └──────────────┬──────────────────┘
                      ▼
            ┌──────────────────┐
            │ NotificationSvc  │  ← audit log (MassTransit)
            │ NotificationDb   │
            └──────────────────┘

Các domain khác (Auth, Users, HR, Courses→Qa…):
  Frontend → Gateway → XxxService → XxxDb
  (+ HttpClient sang service phụ thuộc, ví dụ Chapters → Courses)
```

> Sơ đồ đầy đủ port/DB: [`backend/README.md`](backend/README.md). Kế hoạch mở rộng event cho domain còn lại: [Phase 3](#phase-3--messaging--resilience-1-tuần).

### Quy tắc đã áp dụng trong code

| Được phép | Không được phép |
|-----------|-----------------|
| StudentService chỉ dùng `StudentDbContext` → `StudentDb` | StudentService query trực tiếp `ClassDb` |
| ClassService chỉ dùng `ClassDbContext` → `ClassDb` | ClassService query trực tiếp `StudentDb` |
| `ClassEnrollment.StudentId` lưu **id tham chiếu** (không FK SQL) | Tạo FK `StudentId` → bảng `Students` ở DB khác |
| Đồng bộ `ClassCode`/`ClassName` trên `Students` qua event | JOIN `Students` với `ClassRooms` trong SQL |
| Gọi HTTP `GET /api/students/{id}` khi cần tên HV trong lớp | JOIN `Students` với `ClassRooms` trong SQL |

### File `.env` — một kết nối SQL, nhiều database

**Một instance SQL Server + một login SA** (cấu hình chung). Mỗi microservice kết nối tới **database riêng** của nó:

| Service | Database | Biến `.env` |
|---------|----------|-------------|
| StudentService | `StudentDb` | `STUDENT_DATABASE` |
| ClassService | `ClassDb` | `CLASS_DATABASE` |
| NotificationService | `NotificationDb` | `NOTIFICATION_DATABASE` |
| AuthService | `AuthDb` | `AUTH_DATABASE` |
| UsersService | `UsersDb` | `USERS_DATABASE` |
| RolesService | `RolesDb` | `ROLES_DATABASE` |
| UserProfilesService | `UserProfilesDb` | `USERPROFILES_DATABASE` |
| PermissionsService | `PermissionsDb` | `PERMISSIONS_DATABASE` |
| PositionsService | `PositionsDb` | `POSITIONS_DATABASE` |
| DepartmentsService | `DepartmentsDb` | `DEPARTMENTS_DATABASE` |
| TypesService | `TypesDb` | `TYPES_DATABASE` |
| ContractsService | `ContractsDb` | `CONTRACTS_DATABASE` |
| InsuranceService | `InsuranceDb` | `INSURANCE_DATABASE` |
| CertificatesService | `CertificatesDb` | `CERTIFICATES_DATABASE` |
| ExperiencesService | `ExperiencesDb` | `EXPERIENCES_DATABASE` |
| ResearchWorksService | `ResearchWorksDb` | `RESEARCH_WORKS_DATABASE` |
| CoursesService | `CoursesDb` | `COURSES_DATABASE` |
| ChaptersService | `ChaptersDb` | `CHAPTERS_DATABASE` |
| LessonsService | `LessonsDb` | `LESSONS_DATABASE` |
| ArticlesService | `ArticlesDb` | `ARTICLES_DATABASE` |
| QaService | `QaDb` | `QA_DATABASE` |

Tất cả đọc từ **`.env`** (sao chép từ `.env.example` nếu chưa có). Ngoài SQL, các nhóm quan trọng:

| Nhóm | Biến |
|------|------|
| Runtime / CORS | `ASPNETCORE_ENVIRONMENT`, `FRONTEND_URL`, `GATEWAY_URL`, `VITE_API_URL` |
| JWT | `JWT_SECRET`, `JWT_ISSUER`, `JWT_AUDIENCE`, `JWT_EXPIRY_MINUTES`, `JWT_REFRESH_EXPIRY_DAYS` |
| Nội bộ | `INTERNAL_SERVICE_KEY` |
| Seed users | `SEED_ADMIN_*`, `SEED_TEACHER_*`, `SEED_STUDENT_*` |
| RabbitMQ / Redis | `RabbitMQ__*`, `RABBITMQ_*`, `REDIS_*` |
| Service URL | `*_SERVICE_URL` |

Logic tập trung trong `backend/Shared/` (`Events/`, `Config/`, `Database/`, `Cache/`). Docker Compose, backend .NET, frontend Vite và `tools/DbInit` đều dùng file `.env`.

> **Đổi mật khẩu SA:** sửa `SQL_PASSWORD` trong `.env`, rồi reset Docker volume: `docker compose down -v && npm start` (mật khẩu SA chỉ áp dụng lần tạo container đầu tiên).

### Kết nối bằng Azure Data Studio / VS Code SQL / DBeaver

Project chạy SQL Server trong **Docker**, map cổng **`14333`** ra ngoài (không phải `1433` mặc định).

| Ô nhập liệu | Giá trị |
|-------------|---------|
| **Server / Host** | `localhost,14333` |
| **Authentication** | SQL Login |
| **User** | `sa` |
| **Password** | Giá trị `SQL_PASSWORD` trong `.env` (mặc định `123456Aa@`) |
| **Trust server certificate** | Bật (nếu có) |

Sau khi kết nối, bạn sẽ thấy **21 database** (từ `StudentDb` … `QaDb`) — xem bảng [Ánh xạ service → database](#ánh-xạ-service--database).

> **Sai cổng là lỗi phổ biến nhất:** Nếu bạn kết nối `localhost:1433`, đó thường là **SQL Server khác** trên máy (ví dụ `ExamDB`, `hospital_db`…) — **không phải** database của project này.

Kiểm tra nhanh từ terminal:

```bash
npm run db:info
```

Lệnh trên in server/user và liệt kê database trên instance Docker.

### Khởi tạo database

Khi chạy `npm start`, script `scripts/init-databases.sh` (dùng `tools/DbInit` + `docker/sql/init-databases.sql`) sẽ tạo **đủ 21 database** (một DB / service).

Chạy tay:

```bash
docker compose up -d --wait
npm run db:init
# hoặc: bash scripts/init-databases.sh
```

> **Lưu ý:** Image Azure SQL Edge không có `sqlcmd`, nên project dùng tool .NET `tools/DbInit` thay thế.

Mỗi service khởi động sẽ gọi `EnsureCreated()` để tạo bảng trong **database của riêng nó** (kết nối bằng SA từ `.env`).

Kiểm tra health (có tên database):

```bash
curl http://localhost:5001/health   # → database: "StudentDb"
curl http://localhost:5003/health   # → database: "ClassDb"
curl http://localhost:5002/health   # → database: "NotificationDb"
curl http://localhost:5021/health   # → database: "QaDb"
```

### Đồng bộ dữ liệu giữa các DB

Vì không có FK chéo database, project dùng **event-driven sync**:

| Hành động | Event | Service nhận cập nhật |
|-----------|-------|------------------------|
| Ghi danh lớp | `StudentEnrolledEvent` | StudentService → `ClassRoomId` |
| Hủy ghi danh | `StudentUnenrolledEvent` | StudentService → xóa `ClassRoomId` |
| Chọn lớp ở form HV | `StudentClassChangedEvent` | ClassService → `ClassEnrollments` |
| Đổi tên lớp | `ClassUpdatedEvent` | StudentService → `ClassCode`, `ClassName` |
| Xóa lớp | `ClassDeletedEvent` | StudentService → clear lớp cho HV liên quan |
| Xóa học viên | `StudentDeletedEvent` | ClassService → xóa enrollment |

Đây là pattern **eventual consistency** — chấp nhận độ trễ nhỏ để giữ độc lập database.

---

## Hệ thống chạy như thế nào?

Xem sơ đồ đầy đủ: **[Kiến trúc hệ thống](#kiến-trúc-hệ-thống)** · **[Nguyên lý hoạt động](#nguyên-lý-hoạt-động)**.

Tóm tắt ngắn:

1. Thao tác trên web (React `:5173`).
2. Frontend gọi API qua **Gateway** (`:5080`) kèm JWT.
3. Gateway route theo path sang đúng microservice (`:5001–5021`).
4. Service chỉ đọc/ghi **database của mình**; cần dữ liệu ngoài → HTTP nội bộ hoặc RabbitMQ.
5. **NotificationService** nghe event lớp/học viên → ghi audit log.

**Ví dụ thêm học viên:** Gateway → StudentService → `StudentDb` → publish `StudentCreated` → Notification ghi log.

**Ví dụ ghi danh vào lớp:** Gateway → ClassService → `ClassDb` → `StudentEnrolled` → StudentService cập nhật `ClassRoomId` + Notification ghi log.

---

## Cách chạy project

### Cách 1: Một lệnh (khuyên dùng)

```bash
npm start
```

Hoặc:

```bash
chmod +x start.sh stop.sh   # làm 1 lần đầu thôi
./start.sh
```

Script sẽ tự làm các bước sau:
1. Tắt process cũ trên port `5080`, `5001–5021`, `5173` (nếu còn chạy)
2. Bật Docker (SQL Server + Redis + RabbitMQ)
3. Chờ Docker sẵn sàng
4. Build backend một lần (tránh lỗi khi chạy song song)
5. Init **21 database**, rồi chạy cùng lúc: 21 domain service + Gateway + Frontend

| Link | Dùng để |
|------|---------|
| http://localhost:5173 | Mở giao diện web |
| http://localhost:5080 | Gọi API (Gateway) |
| http://localhost:15672 | RabbitMQ Management UI — xem [Đăng nhập RabbitMQ](#đăng-nhập-rabbitmq-management) |

**Muốn dừng:** nhấn `Ctrl+C` hoặc chạy `npm run stop`

**Muốn tắt Docker:** `docker compose down`

---

### Cách 2: Chạy tay từng phần

**Bước 1 - Docker:**

```bash
docker compose up -d
```

| Service | Port |
|---------|------|
| SQL Server | 14333 (chứa **21 DB** — xem bảng ánh xạ ở trên) |
| Redis | 6379 (cache truy vấn) |
| RabbitMQ (AMQP) | 5672 |
| RabbitMQ Management UI | 15672 — xem [Đăng nhập RabbitMQ](#đăng-nhập-rabbitmq-management) |

**Bước 2 - Backend:**

Khuyến nghị dùng `npm start` (chạy đủ 21 service + Gateway). Nếu chạy tay, cần mở nhiều terminal theo port `5001–5021` + Gateway `5080`, hoặc chạy từng project:

```bash
dotnet run --project backend/NotificationService
dotnet run --project backend/StudentService
dotnet run --project backend/ClassService
# … các service còn lại (Auth, Users, Roles, … Qa)
dotnet run --project backend/Gateway
```

Thứ tự phụ thuộc (khi không dùng `wait-on` trong `start.sh`): Permissions → Roles/Positions; Types + Users → Contracts; Users → Auth / HR services; Courses → Chapters → Lessons.

**Bước 3 - Frontend:**

```bash
cd frontend
npm install
npm run dev
```

Rồi mở trình duyệt: **http://localhost:5173**

---

## Đăng nhập RabbitMQ Management

RabbitMQ chạy trong Docker (`docker-compose.yml`). Có **hai cổng** cần nhớ:

| Cổng | Mục đích |
|------|----------|
| **5672** | AMQP — backend (.NET) kết nối gửi/nhận message |
| **15672** | Giao diện web quản trị (Management UI) — bạn mở bằng trình duyệt |

### Điều kiện trước khi đăng nhập

Container RabbitMQ phải đang chạy:

```bash
docker compose up -d
# hoặc
docker ps   # thấy container student-rabbitmq
```

Nếu `npm start` / `./start.sh` đã chạy thì bước Docker thường đã được bật sẵn.

### Các bước đăng nhập

1. Mở trình duyệt (Chrome, Edge, Firefox…).
2. Truy cập: **http://localhost:15672**
3. Điền thông tin đăng nhập (cấu hình trong `docker-compose.yml`):

| Ô | Giá trị |
|---|---------|
| **Username** | `guest` |
| **Password** | `guest` |

4. Nhấn **Login**.

Sau khi vào được, bạn sẽ thấy dashboard RabbitMQ Management.

### Nên xem gì trên UI?

Khi thêm/sửa/xóa học viên hoặc lớp trên web, các service publish event lên RabbitMQ. Trên Management UI có thể kiểm tra:

| Tab / mục | Dùng để |
|-----------|---------|
| **Overview** | Tổng quan node, số connection, message rate |
| **Connections** | Các service .NET đang kết nối (Student, Class, Notification) |
| **Queues** | Hàng đợi message — xem message đang chờ / đã xử lý |
| **Exchanges** | Nơi publish event (MassTransit thường tạo exchange tự động) |

Nhật ký hiển thị trên **frontend** (mục Nhật ký sự kiện) đến từ **NotificationService** sau khi consume message — không phải đọc trực tiếp trên RabbitMQ UI, nhưng UI giúp debug khi message không chạy.

### Backend dùng cùng tài khoản

Các service đọc cấu hình trong `appsettings.json` (mặc định trùng Docker):

```json
"RabbitMQ": {
  "Host": "localhost",
  "VirtualHost": "/",
  "Username": "guest",
  "Password": "guest"
}
```

- **Host:** `localhost` (khi chạy service trên máy, Docker map cổng `5672` ra ngoài).
- **Virtual host:** `/` (mặc định).

Không cần đổi user/pass trừ khi bạn sửa `RABBITMQ_DEFAULT_USER` / `RABBITMQ_DEFAULT_PASS` trong `docker-compose.yml` — khi đó phải sửa luôn `appsettings` cho khớp.

### Lỗi thường gặp

| Triệu chứng | Cách xử lý |
|-------------|------------|
| Trang `localhost:15672` không mở được | Chạy `docker compose up -d`, đợi ~20s, kiểm tra `docker ps` có `student-rabbitmq` |
| Đăng nhập báo sai user/password | Dùng đúng `guest` / `guest` (chữ thường, không khoảng trắng) |
| UI vào được nhưng không thấy connection | Chạy đủ backend: NotificationService, StudentService, ClassService (cần có consumer/publisher) |
| Audit log trên web trống | Kiểm tra **NotificationService** (port 5002) đang chạy và tab Queues trên RabbitMQ có consumer |
| Login failed for user `sa` | Kiểm tra `SQL_PASSWORD` trong `.env` khớp Docker; reset: `docker compose down -v && npm start` |
| `set: invalid option` khi chạy script `.sh` | File bị CRLF — chạy `sed -i '' $'s/\\r$//' scripts/*.sh start.sh stop.sh` hoặc pull lại code mới |

### Đổi mật khẩu RabbitMQ (tùy chọn)

Trong `docker-compose.yml`, sửa:

```yaml
environment:
  RABBITMQ_DEFAULT_USER: admin
  RABBITMQ_DEFAULT_PASS: mat_khau_moi
```

Sau đó cập nhật `Username` / `Password` trong `appsettings.json` (hoặc `appsettings.Development.json`) của **StudentService**, **ClassService**, **NotificationService**, rồi:

```bash
docker compose down
docker compose up -d
```

Đăng nhập UI bằng user/pass mới tại **http://localhost:15672**.

---

## Danh sách API (qua Gateway port 5080)

Frontend nên gọi qua `http://localhost:5080`, không gọi thẳng từng service.

> **macOS:** Port 5000 thường bị **AirPlay Receiver** (Control Center) chiếm. Gateway dùng **5080** để tránh xung đột.

### Học viên

| Method | URL | Ghi chú |
|--------|-----|---------|
| GET | `/api/students?page=1&pageSize=20` | Lấy danh sách, có phân trang |
| GET | `/api/students/next-code` | Lấy mã HV tiếp theo (HV001, HV002, …) |
| POST | `/api/students` | Thêm học viên mới (mã tự sinh nếu không gửi) |
| PUT | `/api/students/{id}` | Sửa thông tin |
| DELETE | `/api/students/{id}` | Xóa học viên |

### Lớp học

| Method | URL | Ghi chú |
|--------|-----|---------|
| GET | `/api/classes` | Lấy danh sách lớp |
| POST | `/api/classes` | Tạo lớp mới |
| GET | `/api/classes/{id}` | Xem chi tiết lớp + học viên trong lớp |
| PUT | `/api/classes/{id}` | Sửa thông tin lớp |
| DELETE | `/api/classes/{id}` | Xóa lớp |
| POST | `/api/classes/{id}/students` | Ghi danh, body: `{ "studentIds": [1, 2] }` |
| DELETE | `/api/classes/{id}/students/{studentId}` | Hủy ghi danh |

### Khác

| Method | URL | Ghi chú |
|--------|-----|---------|
| GET | `/api/auditlogs` | Xem nhật ký sự kiện RabbitMQ |

---

## Nên đọc code theo thứ tự nào?

Nếu mới vào project, đọc lần lượt:

1. [`backend/README.md`](backend/README.md) — tổng quan port / DB
2. `backend/Gateway/` — route request (`appsettings.json`)
3. `backend/Shared/` — Auth, Config, Events, Cache, Database
4. Một service domain bất kỳ (ví dụ `UserProfilesService` hoặc `StudentService`) → Controllers → Services → Repositories → Entities
5. `frontend/src/` — `App.tsx`, `services/`, `components/`

---

## Phần tối ưu (đã làm sẵn trong project)

Project tuân thủ **database per service** và có vài chỗ tối ưu thêm:

| Cách làm | Tại sao cần |
|----------|-------------|
| Mỗi service 1 DB, kết nối SA chung từ `.env` | Đúng nguyên tắc tách database, cấu hình đơn giản khi dev |
| **Redis cache** (`IDistributedCache`) | Tăng tốc danh sách HV/lớp, API chéo service, audit log |
| Lưu thêm `ClassCode`, `ClassName` trên bảng Student | Đọc danh sách học viên không phải gọi sang ClassService |
| Cache Redis thay RAM (`IMemoryCache`) | Cache chia sẻ giữa các instance, TTL + invalidate khi ghi |
| Phân trang API học viên | Không load hết cả nghìn record một lần |
| Đồng bộ lớp - học viên qua RabbitMQ | Không join DB chéo service, ghi nhanh hơn |

**Đồng bộ giữa học viên và lớp hoạt động thế nào:**

- Chọn lớp ở form học viên: StudentService bắn `StudentClassChangedEvent`, ClassService cập nhật bảng ghi danh.
- Ghi danh ở tab Lớp học: ClassService bắn `StudentEnrolledEvent`, StudentService cập nhật `ClassRoomId`.
- Đổi tên lớp: ClassService bắn `ClassUpdatedEvent`, StudentService cập nhật tên lớp cho các học viên liên quan.

---

## Kế hoạch công việc (chi tiết)

Kế hoạch dựa trên **hiện trạng toàn monorepo** (21 domain service + Gateway + Shared + React admin). Mục tiêu: hoàn thiện theo đúng pattern microservice học tập → gần production, **không rewrite** phần đã ổn.

### Hiện trạng nhanh (inventory)

| Hạng mục | Trạng thái |
|----------|------------|
| Domain services `5001–5021` + Gateway YARP `5080` | Đã có đủ CRUD, route Gateway khớp FE |
| Database-per-service (21 DB trên 1 SQL Edge) | Đã có; init qua `tools/DbInit` + `EnsureCreated` |
| Auth JWT / Internal key / seed Admin-Teacher-Student | Đã có trên domain services |
| FE admin (tab theo domain) + Login | Đã wire hầu hết Management + `*Api.ts` |
| RabbitMQ + MassTransit | **Chỉ** Student ↔ Class ↔ Notification (audit) |
| Redis cache | **Hẹp** (Students / Classes / Audit + JWT revoke) |
| Permissions catalog (`AppPermissions`) | Thiếu resource Course / Chapter / Lesson / Article / Qa |
| Tests / CI / Docker app / EF Migrations / OTel | **Chưa có** |
| Gateway auth / rate-limit / Swagger UI thống nhất | **Chưa có** (Gateway pass-through) |

**Ưu tiên thực hiện:** Phase 0 → 1 → 2 trước; Phase 3–5 khi cần sâu hơn về messaging / production.

---

### Phase 0 — Đồng bộ tài liệu & inventory *(0.5–1 ngày)*

**Mục tiêu:** README / script / sơ đồ khớp thực tế 21 service, tránh lệch “3 DB”.

| # | Việc cụ thể | File / vị trí | Tiêu chí xong |
|---|-------------|---------------|---------------|
| 0.1 | Sửa chỗ còn nói “3 database” / sơ đồ 3 service | `README.md` (ADS, init, docker port) | Không còn text “3 DB” sai ngữ cảnh |
| 0.2 | Cập nhật comment/echo init DB | `scripts/init-databases.sh` | Echo nói rõ 21 DB |
| 0.3 | Bổ sung Courses→Qa (5017–5021) vào sơ đồ backend | `backend/README.md` | Bảng port/DB đủ 21 service |
| 0.4 | Kiểm tra `.env.example` đủ biến `*_DATABASE`, `*_SERVICE_URL` | `.env.example` | Khớp `start.sh` + Shared `ServiceDatabase` |
| 0.5 | Liệt kê API còn thiếu trong README (Auth, Users, Courses…) | `README.md` § Danh sách API | Ít nhất link sang README từng service |

**Deliverable:** Docs = source of truth cho người mới clone repo.

---

### Phase 1 — RBAC & nhất quán FE/BE *(2–4 ngày)*

**Mục tiêu:** Quyền theo resource codes; sidebar không chỉ “Admin = thấy hết”.

| # | Việc cụ thể | File / vị trí | Tiêu chí xong |
|---|-------------|---------------|---------------|
| 1.1 | Thêm resource `COURSE`, `CHAPTER`, `LESSON`, `ARTICLE`, `QA` (+ action CRUD/Import/Export nếu có) | `backend/Shared/Auth/AppPermissions.cs` | Build Shared OK; constant dùng được |
| 1.2 | Seed permission mới + gán Role/Position mặc định | `PermissionsService` seed, `RolePositionDefaults` | Sau `npm start`, GET permissions thấy resource mới |
| 1.3 | `[Authorize(Policy=…)]` trên Controllers Courses→Qa (nếu chưa) | `CoursesService` … `QaService` Controllers | 403 khi token thiếu permission |
| 1.4 | FE: filter Sidebar bằng `hasPermission()` (không chỉ `canManageUsers`) | `frontend/src/components/layout/Sidebar.tsx`, `App.tsx` | Teacher/Student chỉ thấy tab được phép |
| 1.5 | Chuẩn hóa types TS cho domain còn thiếu (hoặc tách từ inline) | `frontend/src/types/` | Ít nhất Course/Chapter/Lesson/Article/Qa |
| 1.6 | Thêm `appsettings.json` parity cho Roles/Users (nếu thiếu) | `backend/RolesService`, `UsersService` | Convention giống service khác |
| 1.7 | Smoke test 3 role (Admin / Teacher / Student) trên UI | Manual checklist | Mỗi role login → nav + CRUD đúng kỳ vọng |

**Deliverable:** RBAC fine-grained theo kịp domain LMS (Courses→Qa).

---

### Phase 2 — Chất lượng cắt ngang (Gateway, cache, schema, demo data) *(~1 tuần)*

**Mục tiêu:** Học đúng “cổng vào”, schema evolve được, demo chạy được ngay sau start.

| # | Việc cụ thể | File / vị trí | Tiêu chí xong |
|---|-------------|---------------|---------------|
| 2.1 | JWT validation ở Gateway (reject sớm request không token / token sai) | `backend/Gateway/Program.cs` | Gọi `/api/students` không Bearer → 401 từ Gateway |
| 2.2 | (Tuỳ chọn) Rate limit cơ bản trên Gateway | Gateway | Burst vượt ngưỡng → 429 |
| 2.3 | Swagger UI / Scalar: link docs từ Gateway hoặc UI aggregate | Gateway + từng service `MapOpenApi` | Dev mở được docs ít nhất 1 chỗ tập trung |
| 2.4 | Pilot EF Migrations (thay `EnsureCreated`) cho 1–2 service | Ví dụ `StudentService`, `ClassService` | `dotnet ef migrations add` + apply khi start |
| 2.5 | Rollout Migrations dần các service còn lại | Từng `*Service/Data` | Không mất data khi đổi cột (có migration) |
| 2.6 | Mở rộng Redis: `CacheKeys` + cache list Users/Roles/Courses | `Shared/Cache`, AppServices | Invalidate khi Create/Update/Delete |
| 2.7 | Seed demo nghiệp vụ: vài Student, Class, Course→Chapter→Lesson, 1 Article | Seed services hoặc script SQL | UI có dữ liệu mẫu sau start sạch |
| 2.8 | Health check sâu (SQL / Redis / Rabbit dependency) | `/health` từng service | Unhealthy khi SQL down |

**Deliverable:** Gateway có “cổng bảo vệ”; schema có migration; demo data sẵn.

---

### Phase 3 — Messaging & resilience *(~1 tuần)*

**Mục tiêu:** Event-driven không chỉ Student/Class; HTTP chéo service chịu lỗi tốt hơn.

| # | Việc cụ thể | File / vị trí | Tiêu chí xong |
|---|-------------|---------------|---------------|
| 3.1 | Thêm event domain: `UserCreated/Deleted`, `CourseUpdated`, CRUD HR quan trọng | `backend/Shared/Events/Events.cs` | Event types compile + publish được |
| 3.2 | Publish từ AppService khi ghi thành công | Users, Courses, Contracts… | Message xuất hiện trên RabbitMQ UI |
| 3.3 | NotificationService consume → ghi `AuditLogs` thống nhất | `NotificationService` Consumers | Tab Nhật ký thấy event mới |
| 3.4 | (Tuỳ chọn) Sync nhẹ: xóa User → soft-clean profile refs qua event | Users ↔ UserProfiles / Contracts | Không còn orphan rõ ràng sau delete |
| 3.5 | HttpClient + Polly: timeout, retry, circuit breaker | Messaging `*ApiClient` | Service phụ down không treo request mãi |
| 3.6 | Chuẩn hóa header `INTERNAL_SERVICE_KEY` mọi call nội bộ | Shared InternalService + clients | Call thiếu key → 401 |
| 3.7 | (Nâng cao) Outbox pattern cho publish đáng tin | Pilot 1 service | Restart giữa chừng không mất event |

**Deliverable:** Audit bao phủ nhiều domain; HTTP sync có resilience.

---

### Phase 4 — Production hygiene *(1–2 tuần)*

**Mục tiêu:** Build/test tự động; chạy được bằng Docker; quan sát được hệ thống.

| # | Việc cụ thể | File / vị trí | Tiêu chí xong |
|---|-------------|---------------|---------------|
| 4.1 | Unit test Shared (permissions, search, pagination) | `tests/Shared.Tests` | `dotnet test` xanh |
| 4.2 | Unit/integration AppService (Student enroll flow) | `tests/StudentService.Tests` (+ Testcontainers nếu cần) | Cover sync event chính |
| 4.3 | FE lint + typecheck trong CI | `frontend` + workflow | PR fail nếu lint/type lỗi |
| 4.4 | GitHub Actions: restore → build → test → (optional) FE build | `.github/workflows/ci.yml` | CI chạy trên push/PR |
| 4.5 | Dockerfile multi-stage từng service (hoặc generic) | `backend/*/Dockerfile` hoặc template | `docker build` thành công |
| 4.6 | `docker-compose.apps.yml` (profile) chạy Gateway + subset service | Compose | `docker compose --profile apps up` chạy được demo |
| 4.7 | Structured logging + OpenTelemetry (traces/metrics) | Shared + Program.cs | Trace request Gateway → service trên collector/Jaeger |
| 4.8 | Secrets: không commit `.env`; document rotate JWT/SQL | `.gitignore`, README | Checklist bảo mật tối thiểu |

**Deliverable:** CI xanh; có đường chạy container hóa; có observability cơ bản.

---

### Phase 5 — Learning polish & mở rộng nghiệp vụ *(tuỳ chọn)*

| # | Việc cụ thể | Ghi chú |
|---|-------------|---------|
| 5.1 | ADR ngắn (vì sao DB-per-service, vì sao YARP, vì sao MassTransit) | `docs/adr/` |
| 5.2 | Sequence diagram: Login, Ghi danh lớp, Tạo Course hierarchy | Mermaid trong README hoặc `docs/` |
| 5.3 | Demo chaos: kill ClassService → quan sát eventual consistency / retry | Script hoặc checklist |
| 5.4 | Nghiệp vụ sâu hơn: ghi danh khoá học, tiến độ bài học, chấm điểm Qa | Chỉ khi mục tiêu thesis/production |
| 5.5 | API versioning (`/api/v1/...`) nếu có client bên ngoài | Không bắt buộc cho đồ án |

---

### Thứ tự làm việc đề xuất (checklist thực thi)

```text
[ ] Phase 0 — Docs khớp 21 DB/service
[ ] Phase 1.1–1.3 — Permissions Course→Qa + Authorize
[ ] Phase 1.4–1.7 — Sidebar RBAC + smoke 3 role
[ ] Phase 2.1–2.3 — Gateway JWT (+ docs UI)
[ ] Phase 2.4–2.5 — EF Migrations pilot → rollout
[ ] Phase 2.6–2.8 — Redis rộng + seed demo + health sâu
[ ] Phase 3 — Events audit + Polly
[ ] Phase 4 — Tests + CI + Docker + OTel
[ ] Phase 5 — ADR / diagram / chaos (optional)
```

### Definition of Done (toàn project học microservice)

1. Clone → copy `.env.example` → `npm start` → login 3 role → thao tác đủ domain chính không lỗi cổng/DB.
2. Mọi domain service chỉ đụng DB của mình; sync chéo qua HTTP và/hoặc RabbitMQ.
3. Gateway là điểm vào duy nhất của FE; có xác thực tối thiểu ở cổng.
4. Có tests + CI cho phần core; docs (README gốc + `backend/README.md` + README từng service) không mâu thuẫn.
5. Có thể giải thích được (trong báo cáo): database-per-service, eventual consistency Student/Class, JWT + permission, vai trò Gateway/Shared.

### Phân công gợi ý (1–3 người)

| Vai trò | Phụ trách phase |
|---------|-----------------|
| Backend platform | 1.1–1.3, 2.1–2.6, 3.*, 4.1–4.2, 4.5–4.7 |
| Frontend | 1.4–1.5, 1.7, 2.3 (consumer docs), smoke UI |
| Docs / DevOps | 0.*, 4.3–4.4, 4.6, 4.8, 5.1–5.2 |

> Cập nhật checklist trong section này khi hoàn thành từng mục (đánh dấu `[x]`), để README vừa là tài liệu chạy hệ thống vừa là **bảng tiến độ** của nhóm.

---

## Tắt hẳn project

```bash
docker compose down
```

Nếu gặp lỗi schema database cũ, thử reset:

```bash
docker compose down -v
npm start
```

