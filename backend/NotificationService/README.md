# NotificationService

Audit log sự kiện Student/Class từ RabbitMQ, lưu SQL và đọc qua Redis. Port **5002** → **NotificationDb**. Gateway: `/api/auditlogs`.

## Cấu trúc thư mục

```
NotificationService/
├── NotificationService.csproj
├── Program.cs
├── appsettings.json
├── README.md
├── Controllers/
│   └── AuditLogsController.cs      ← GET api/auditlogs?limit=
├── Dto/
│   └── AuditLogDtos.cs             ← AuditLogItem
├── Entities/
│   └── AuditLog.cs                 ← snapshot sự kiện
├── Data/
│   ├── NotificationDbContext.cs
│   └── DatabaseBootstrap.cs        ← NotificationDb, EnsureCreated
├── Repositories/
│   ├── IAuditLogRepository.cs
│   └── AuditLogRepository.cs       ← recent + insert
├── Services/
│   ├── IAuditLogService.cs         ← query/writer contracts
│   └── AuditLogService.cs          ← Redis read-through + DB writer
├── Messaging/
│   └── Messaging.cs                ← 8 consumers + RabbitMQ + cache invalidator
└── Properties/
    └── launchSettings.json         ← Port 5002
```

## Luồng tổng

**Ghi:** StudentService/ClassService → RabbitMQ → consumer → `AuditLogWriter` → `NotificationDb` → xóa cache.  
**Đọc:** Gateway → Controller → `AuditLogQueryService` → Redis → DB khi cache miss.

---

## Phân tích Class Diagram

Ký hiệu visibility: `+` public · `-` private · `#` protected · «interface» / «record» / «static» / «consumer». `$` = static, `*` = extension method.

### Sơ đồ tổng quan

```mermaid
classDiagram
    direction TB

    class AuditLogsController {
        -IAuditLogQueryService _auditLogs
        +GetAll(int limit) IActionResult
    }

    class IAuditLogQueryService {
        <<interface>>
        +GetRecentAsync(int) IReadOnlyList~AuditLogItem~
    }

    class AuditLogQueryService {
        -IAuditLogRepository _repository
        -IDistributedCache _cache
        +GetRecentAsync(int) IReadOnlyList~AuditLogItem~
    }

    class IAuditLogWriter {
        <<interface>>
        +WriteAsync(AuditLog) Task
    }

    class AuditLogWriter {
        -IAuditLogRepository _repository
        -IAuditCacheInvalidator _cacheInvalidator
        +WriteAsync(AuditLog) Task
    }

    class IAuditLogRepository {
        <<interface>>
        +GetRecentAsync(int)
        +AddAsync(AuditLog)
    }

    class AuditLogRepository {
        -NotificationDbContext _db
        +GetRecentAsync(int)
        +AddAsync(AuditLog)
    }

    class AuditLog {
        +int Id
        +string EventType
        +int StudentId
        +string StudentCode
        +string FullName
        +string Message
        +DateTime OccurredAt
        +DateTime CreatedAt
    }

    class AuditLogItem {
        <<record>>
        +int Id
        +string EventType
        +int StudentId
        +string StudentCode
        +string FullName
        +string Message
        +DateTime OccurredAt
        +DateTime CreatedAt
    }

    class NotificationDbContext {
        +DbSet~AuditLog~ AuditLogs
        #OnModelCreating(ModelBuilder)
    }

    class DatabaseBootstrap {
        <<static>>
        +ServiceDatabase Database$
        +string DatabaseName$
        +AddNotificationDatabase()*
        +InitializeNotificationDatabaseAsync()*
    }

    class IAuditCacheInvalidator {
        <<interface>>
        +InvalidateAsync() Task
    }

    class AuditCacheInvalidator {
        -CommonLimits int[]$
        -IDistributedCache _cache
        +InvalidateAsync() Task
    }

    class RabbitMqSetup {
        <<static>>
        +AddNotificationMessaging()*
    }

    class StudentCreatedConsumer {
        <<consumer>>
        -IAuditLogWriter _writer
        -ILogger _logger
        +Consume(ConsumeContext) Task
    }

    class StudentUpdatedConsumer {
        <<consumer>>
        -IAuditLogWriter _writer
        -ILogger _logger
        +Consume(ConsumeContext) Task
    }

    class StudentDeletedConsumer {
        <<consumer>>
        -IAuditLogWriter _writer
        -ILogger _logger
        +Consume(ConsumeContext) Task
    }

    class ClassCreatedConsumer {
        <<consumer>>
        -IAuditLogWriter _writer
        +Consume(ConsumeContext) Task
    }

    class ClassUpdatedConsumer {
        <<consumer>>
        -IAuditLogWriter _writer
        +Consume(ConsumeContext) Task
    }

    class ClassDeletedConsumer {
        <<consumer>>
        -IAuditLogWriter _writer
        +Consume(ConsumeContext) Task
    }

    class StudentEnrolledConsumer {
        <<consumer>>
        -IAuditLogWriter _writer
        +Consume(ConsumeContext) Task
    }

    class StudentUnenrolledConsumer {
        <<consumer>>
        -IAuditLogWriter _writer
        +Consume(ConsumeContext) Task
    }

    AuditLogsController --> IAuditLogQueryService : dependency
    IAuditLogQueryService <|.. AuditLogQueryService : realization
    IAuditLogWriter <|.. AuditLogWriter : realization
    AuditLogQueryService --> IAuditLogRepository : reads
    AuditLogQueryService ..> AuditLogItem : maps
    AuditLogWriter --> IAuditLogRepository : writes
    AuditLogWriter --> IAuditCacheInvalidator : invalidates
    IAuditCacheInvalidator <|.. AuditCacheInvalidator : realization
    IAuditLogRepository <|.. AuditLogRepository : realization
    AuditLogRepository --> NotificationDbContext : uses
    NotificationDbContext "1" --> "*" AuditLog : manages
    DatabaseBootstrap ..> NotificationDbContext : configures
    StudentCreatedConsumer --> IAuditLogWriter : uses
    StudentUpdatedConsumer --> IAuditLogWriter : uses
    StudentDeletedConsumer --> IAuditLogWriter : uses
    ClassCreatedConsumer --> IAuditLogWriter : uses
    ClassUpdatedConsumer --> IAuditLogWriter : uses
    ClassDeletedConsumer --> IAuditLogWriter : uses
    StudentEnrolledConsumer --> IAuditLogWriter : uses
    StudentUnenrolledConsumer --> IAuditLogWriter : uses
    RabbitMqSetup ..> StudentCreatedConsumer : registers
    RabbitMqSetup ..> ClassCreatedConsumer : registers
```

### Quan hệ tổng hợp

| Quan hệ | Từ → Đến | Ý nghĩa |
|---------|----------|---------|
| **Dependency** | `AuditLogsController` → `IAuditLogQueryService` | Chỉ một action đọc |
| **Realization** | `AuditLogQueryService` → `IAuditLogQueryService` | Redis read-through |
| **Realization** | `AuditLogWriter` → `IAuditLogWriter` | Ghi DB + invalidate |
| **Realization** | `AuditLogRepository` → `IAuditLogRepository` | Truy vấn recent, insert |
| **Realization** | `AuditCacheInvalidator` → `IAuditCacheInvalidator` | Xóa key 50/100/200 |
| **Dependency** | 8 consumer → `IAuditLogWriter` | Điểm ghi duy nhất |
| **Association (EF)** | `NotificationDbContext` → `AuditLog` | Một bảng duy nhất |
| **Dependency** | Query service → `AuditLogItem` | Entity → DTO |
| **Uses (Shared)** | Consumers → `Shared.Events.*` | Hợp đồng event dùng chung |
| **Uses (Shared)** | Cache → `CacheKeys.Audit.Recent`, `CacheTtl.AuditLog` | Key `audit:recent:{limit}`, TTL 30 giây |
| **Uses (Shared)** | Controller → `AppRoles.AdminOrTeacher` | Phân quyền đọc |
| **Generalization** | Controller → `ControllerBase`; DbContext → `DbContext`; consumer → `IConsumer<T>` | ASP.NET / EF / MassTransit |

Điểm khác biệt kiến trúc so với các service khác: **CQRS nhẹ** — đường đọc (`IAuditLogQueryService`) và đường ghi (`IAuditLogWriter`) là hai interface tách rời, ghi chỉ đến từ message broker chứ không có endpoint HTTP.

---

### 1. `AuditLogsController` — Presentation

| Mục | Nội dung |
|-----|----------|
| **Tên lớp** | `AuditLogsController` |
| **Namespace** | `NotificationService.Controllers` |
| **Kế thừa / stereotype** | `ControllerBase`; `[ApiController]`, `[Route("api/[controller]")]`, `[Authorize(Roles = AppRoles.AdminOrTeacher)]` |

**Thuộc tính**

| Visibility | Tên | Kiểu |
|------------|-----|------|
| `-` private readonly | `_auditLogs` | `IAuditLogQueryService` |

**Phương thức**

| Visibility | Signature | Vai trò |
|------------|-----------|---------|
| `+` | `GetAll(int limit = 50)` | `GET api/auditlogs`; service tự clamp `[1, 200]` |

Không có action Create/Update/Delete — audit chỉ sinh ra từ event.

---

### 2. `IAuditLogQueryService` / `AuditLogQueryService` — đường đọc

**Thuộc tính**

| Visibility | Tên | Kiểu | Vai trò |
|------------|-----|------|---------|
| `-` private readonly | `_repository` | `IAuditLogRepository` | Nguồn dữ liệu gốc |
| `-` private readonly | `_cache` | `IDistributedCache` | Redis instance `notification` |

**Phương thức**

| Visibility | Signature | Cơ chế |
|------------|-----------|--------|
| `+` | `GetRecentAsync(limit)` | Clamp → `GetJsonAsync(audit:recent:{limit})` → hit trả ngay; miss thì query DB, map DTO, `SetJsonAsync(TTL 30s)` |

---

### 3. `IAuditLogWriter` / `AuditLogWriter` — đường ghi

| Visibility | Thành viên | Vai trò |
|------------|------------|---------|
| `-` | `_repository : IAuditLogRepository` | Insert |
| `-` | `_cacheInvalidator : IAuditCacheInvalidator` | Xóa cache sau ghi |
| `+` | `WriteAsync(AuditLog)` | `AddAsync` rồi `InvalidateAsync`; hai bước tuần tự, không transaction chung |

---

### 4. `AuditLog` — Domain

| Visibility | Tên | Kiểu | Ràng buộc / ý nghĩa |
|------------|-----|------|---------------------|
| `+` | `Id` | `int` | PK identity |
| `+` | `EventType` | `string` | Required, ≤ 50; ví dụ `StudentCreated`, `ClassDeleted` |
| `+` | `StudentId` | `int` | `0` với event chỉ liên quan lớp |
| `+` | `StudentCode` | `string` | Required, ≤ 20; **chứa mã lớp** với event lớp/ghi danh |
| `+` | `FullName` | `string` | Required, ≤ 100; tên học viên hoặc tên lớp |
| `+` | `Message` | `string` | Required, ≤ 500; câu tiếng Việt dựng ở consumer |
| `+` | `OccurredAt` | `DateTime` | Từ publisher, có index |
| `+` | `CreatedAt` | `DateTime` | UTC lúc NotificationService ghi DB |

Entity không có method nghiệp vụ, không enum, không navigation — bản chất là bảng append-only.

---

### 5. `IAuditLogRepository` / `AuditLogRepository`

| Visibility | Thành viên | Cơ chế |
|------------|------------|--------|
| `-` | `_db : NotificationDbContext` | EF Core |
| `+` | `GetRecentAsync(limit)` | `OrderByDescending(OccurredAt).Take(limit)` |
| `+` | `AddAsync(log)` | `Add` + `SaveChangesAsync` |

Không có Update/Delete: nhật ký bất biến.

---

### 6. `NotificationDbContext` / `DatabaseBootstrap`

| Class | Members | Quan hệ |
|-------|---------|---------|
| `NotificationDbContext` | `+ AuditLogs`; `# OnModelCreating` (max length 50/20/100/500, index `OccurredAt`) | Manages `AuditLog` |
| `DatabaseBootstrap` «static» | `+ Database`, `+ DatabaseName`, `+ AddNotificationDatabase`, `+ InitializeNotificationDatabaseAsync` | → `NotificationDb`, EnsureCreated có retry |

---

### 7. Messaging — 8 consumer + cache invalidator

**`IAuditCacheInvalidator` / `AuditCacheInvalidator`**

| Visibility | Thành viên | Vai trò |
|------------|------------|---------|
| `-` static readonly | `CommonLimits` | `[50, 100, 200]` |
| `-` private readonly | `_cache` | `IDistributedCache` |
| `+` | `InvalidateAsync()` | `Task.WhenAll` xóa 3 key |

Đăng ký **Singleton** trong khi query/writer là Scoped.

**`RabbitMqSetup` «static»**

| Visibility | Thành viên | Vai trò |
|------------|------------|---------|
| `+` static extension | `AddNotificationMessaging(config)` | `AddConsumer` × 8, `UsingRabbitMq` + `ConfigureEndpoints` |

**Bảng 8 consumer**

| Consumer | Event | Field lấy từ event | Message |
|----------|-------|--------------------|---------|
| `StudentCreatedConsumer` | `StudentCreatedEvent` | StudentId, StudentCode, FullName, Email | `Học viên mới: {FullName} ({StudentCode}) - {Email}` |
| `StudentUpdatedConsumer` | `StudentUpdatedEvent` | StudentId, StudentCode, FullName | `Cập nhật học viên: …` |
| `StudentDeletedConsumer` | `StudentDeletedEvent` | StudentId, StudentCode, FullName | `Đã xóa học viên: …` |
| `ClassCreatedConsumer` | `ClassCreatedEvent` | ClassCode → `StudentCode`, Name → `FullName` | `Tạo lớp mới: {Name} ({ClassCode})` |
| `ClassUpdatedConsumer` | `ClassUpdatedEvent` | như trên | `Cập nhật lớp: …` |
| `ClassDeletedConsumer` | `ClassDeletedEvent` | như trên | `Xóa lớp: …` |
| `StudentEnrolledConsumer` | `StudentEnrolledEvent` | StudentId, ClassCode → `StudentCode`, StudentName | `Thêm {StudentName} vào lớp {ClassCode}` |
| `StudentUnenrolledConsumer` | `StudentUnenrolledEvent` | như trên | `Xóa {StudentName} khỏi lớp {ClassCode}` |

Ba consumer Student có thêm `ILogger` ghi log `[RabbitMQ] …`; năm consumer còn lại chỉ ghi audit.

---

### 8. DTO layer

| Class Name | Stereotype | Thuộc tính | Quan hệ |
|------------|------------|-----------|---------|
| `AuditLogItem` | «record» | Id, EventType, StudentId, StudentCode, FullName, Message, OccurredAt, CreatedAt | Ánh xạ 1-1 từ entity, là kiểu được cache JSON trong Redis |

Không có Create/Update DTO vì service không nhận input ghi từ HTTP.

---

### Ma trận phụ thuộc

```text
     ĐƯỜNG ĐỌC                          ĐƯỜNG GHI
AuditLogsController          8 × IConsumer<TEvent>  ◀── RabbitMQ
        │                              │
        ▼                              ▼
IAuditLogQueryService            IAuditLogWriter
        ◁·· AuditLogQueryService        ◁·· AuditLogWriter
              │        │                     │        │
              ▼        ▼                     ▼        ▼
   IAuditLogRepository  Redis      IAuditLogRepository  IAuditCacheInvalidator
              │       (read)                │              (xóa 50/100/200)
              ▼                             ▼
      AuditLogRepository ──▶ NotificationDbContext ──▶ AuditLog
                                     ▲
                              DatabaseBootstrap
```

---

## Các sơ đồ phân tích (UML & User Story)

### 1. Sơ đồ Trình tự — Sequence Diagram

#### 1.1 Ghi audit từ event (StudentCreated)

```mermaid
sequenceDiagram
    autonumber
    participant SS as StudentService
    participant MQ as RabbitMQ
    participant Cs as StudentCreatedConsumer
    participant W as AuditLogWriter
    participant R as AuditLogRepository
    participant DB as NotificationDb
    participant Inv as AuditCacheInvalidator
    participant Redis as Redis

    SS->>MQ: Publish StudentCreatedEvent
    MQ->>Cs: Consume(ConsumeContext)
    Cs->>Cs: Log + dựng Message tiếng Việt
    Cs->>W: WriteAsync(AuditLog)
    W->>R: AddAsync(log)
    R->>DB: INSERT AuditLogs
    W->>Inv: InvalidateAsync()
    Inv->>Redis: RemoveAsync audit:recent:50 / 100 / 200
    W-->>Cs: hoàn tất
    Cs-->>MQ: Ack
    Note over MQ,Cs: Exception → MassTransit retry / error queue
```

#### 1.2 Đọc nhật ký — cache hit

```mermaid
sequenceDiagram
    autonumber
    actor Admin as Admin / Teacher
    participant GW as Gateway :5000
    participant C as AuditLogsController
    participant Q as AuditLogQueryService
    participant Redis as Redis

    Admin->>GW: GET /api/auditlogs?limit=50 + JWT
    GW->>C: forward
    C->>Q: GetRecentAsync(50)
    Q->>Q: Clamp(limit, 1, 200)
    Q->>Redis: GetJsonAsync(audit:recent:50)
    Redis-->>Q: List AuditLogItem
    Q-->>C: cached items
    C-->>Admin: 200 OK (không chạm SQL)
```

#### 1.3 Đọc nhật ký — cache miss

```mermaid
sequenceDiagram
    autonumber
    actor Admin
    participant C as AuditLogsController
    participant Q as AuditLogQueryService
    participant Redis as Redis
    participant R as AuditLogRepository
    participant DB as NotificationDb

    Admin->>C: GET /api/auditlogs?limit=100
    C->>Q: GetRecentAsync(100)
    Q->>Redis: GetJsonAsync(audit:recent:100)
    Redis-->>Q: null (miss)
    Q->>R: GetRecentAsync(100)
    R->>DB: SELECT ORDER BY OccurredAt DESC TAKE 100
    DB-->>R: List AuditLog
    Q->>Q: Entity → AuditLogItem
    Q->>Redis: SetJsonAsync(TTL 30 giây)
    Q-->>C: items
    C-->>Admin: 200 OK
```

---

### 2. Sơ đồ Hoạt động — Activity Diagram

#### 2.1 Xử lý message audit

```mermaid
flowchart TD
    A([Nhận message từ RabbitMQ]) --> B{Loại event nào?}
    B -->|Student*| C[StudentId + StudentCode + FullName<br/>từ event học viên]
    B -->|Class*| D[StudentId = 0<br/>StudentCode := ClassCode<br/>FullName := Name lớp]
    B -->|Enrolled / Unenrolled| E[StudentId học viên<br/>StudentCode := ClassCode<br/>FullName := StudentName]
    C --> F[Dựng Message tiếng Việt]
    D --> F
    E --> F
    F --> G[WriteAsync: AddAsync + SaveChanges]
    G --> H{SaveChanges thành công?}
    H -->|Không| Z([Exception → MassTransit retry / error queue])
    H -->|Có| I[InvalidateAsync xóa 3 key recent]
    I --> J([Ack message])
```

#### 2.2 Truy vấn nhật ký

```mermaid
flowchart TD
    A([GET /api/auditlogs?limit]) --> B{JWT hợp lệ?}
    B -->|Không| Z0([401])
    B -->|Có| C{Role Admin hoặc Teacher?}
    C -->|Không| Z1([403])
    C -->|Có| D[Clamp limit về 1..200]
    D --> E[Đọc Redis audit:recent:limit]
    E --> F{Cache hit?}
    F -->|Có| G([200 từ cache])
    F -->|Không| H[Query DB ORDER BY OccurredAt DESC]
    H --> I[Map AuditLogItem]
    I --> J[SetJson TTL 30 giây]
    J --> G
```

---

### 3. Sơ đồ Trạng thái — State Machine Diagram

Bản ghi audit là bất biến, nên state machine mô tả **vòng đời của một message audit** thay vì vòng đời của entity.

```mermaid
stateDiagram-v2
    [*] --> Published: Publisher gửi *Event lên RabbitMQ

    Published --> Queued: MassTransit bind exchange → queue
    Queued --> Consuming: Consumer nhận ConsumeContext

    Consuming --> Persisted: AddAsync + SaveChangesAsync OK
    Consuming --> Faulted: Exception khi ghi DB

    Faulted --> Consuming: MassTransit retry
    Faulted --> ErrorQueue: Hết retry → _error queue

    Persisted --> CacheInvalidated: RemoveAsync 50/100/200
    CacheInvalidated --> Acked: Ack message
    Acked --> [*]

    ErrorQueue --> [*]

    note right of Persisted
      Sau khi Persisted, AuditLog
      là append-only: không Update,
      không Delete, không soft delete
    end note
```

Trạng thái cache của một key `audit:recent:{limit}`:

```mermaid
stateDiagram-v2
    [*] --> Absent
    Absent --> Warm: Cache miss → SetJson (TTL 30s)
    Warm --> Absent: InvalidateAsync (chỉ limit ∈ 50/100/200)
    Warm --> Absent: Hết TTL 30 giây
    Warm --> Stale: Có audit mới nhưng limit ngoài 50/100/200
    Stale --> Absent: Hết TTL 30 giây
```

| Trạng thái | Ý nghĩa |
|------------|---------|
| **Published → Queued** | Không chặn API nghiệp vụ của Student/Class |
| **Faulted** | Không có `EventId` nên retry có thể sinh bản ghi trùng |
| **Persisted** | Bản ghi bất biến |
| **Stale** | Hệ quả của invalidator chỉ xóa 3 limit phổ biến |

---

### 4. Sơ đồ Triển khai — Deployment Diagram

```mermaid
flowchart TB
    subgraph ClientNode["Nút Client"]
        Browser["Web / SPA — trang Activity Log"]
    end

    subgraph EdgeNode["Nút Edge"]
        GW["Gateway YARP :5000<br/>/api/auditlogs/**"]
    end

    subgraph AppNodes["Nút Application"]
        Notif["«artifact» NotificationService.dll<br/>Kestrel :5002<br/>+ 8 MassTransit consumers"]
        Stu["«artifact» StudentService.dll :5001"]
        Cls["«artifact» ClassService.dll :5003"]
    end

    subgraph InfraNodes["Nút Infrastructure"]
        MQ[["RabbitMQ :5672<br/>exchange / queue"]]
        Redis[("Redis :6379<br/>instance 'notification'")]
    end

    subgraph DataNodes["Nút Data"]
        NDb[("SQL Server<br/>NotificationDb<br/>Table: AuditLogs")]
    end

    Browser -->|"JWT Bearer"| GW
    GW -->|"notification-cluster"| Notif
    Stu -->|"Publish *Event"| MQ
    Cls -->|"Publish *Event"| MQ
    MQ -->|"Consume"| Notif
    Notif -->|"EF Core"| NDb
    Notif -->|"Read / Invalidate"| Redis
```

| Node | Cổng / tài nguyên |
|------|-------------------|
| Gateway | `:5000` |
| NotificationService | `:5002` |
| RabbitMQ | `:5672`, fallback host `localhost`, vhost `/`, `guest/guest` |
| Redis | `:6379`, key prefix `notification` |
| NotificationDb | SQL — index `OccurredAt` |

Service **không** gọi HTTP sang service nghiệp vụ nào.

---

### 5. Sơ đồ Thành phần — Component Diagram

```mermaid
flowchart TB
    subgraph Ext["External"]
        FE[Frontend]
        GW[Gateway]
        Pub[StudentService / ClassService]
        MQ[[RabbitMQ]]
        Redis[(Redis)]
        SQL[(NotificationDb)]
    end

    subgraph NotificationService["«component» NotificationService"]
        API["«component» API<br/>AuditLogsController"]
        Query["«component» Read side<br/>AuditLogQueryService"]
        Write["«component» Write side<br/>AuditLogWriter"]
        Cons["«component» Consumers<br/>8 × IConsumer + RabbitMqSetup"]
        Inv["«component» Cache<br/>AuditCacheInvalidator"]
        Dal["«component» Persistence<br/>AuditLogRepository<br/>NotificationDbContext"]
        Dom["«component» Domain / Contracts<br/>AuditLog + AuditLogItem"]
    end

    subgraph SharedComp["«component» Shared"]
        Jwt[JWT / AppRoles]
        Events[Events]
        Cache[CacheKeys / CacheTtl]
    end

    FE --> GW --> API
    API --> Query
    API -.-> Jwt
    Query --> Dal --> SQL
    Query --> Redis
    Query -.-> Cache
    Pub --> MQ --> Cons
    Cons -.-> Events
    Cons --> Write
    Write --> Dal
    Write --> Inv --> Redis
    Dal --> Dom
```

| Thành phần | Trách nhiệm |
|------------|-------------|
| **API** | Một endpoint đọc, chặn role Admin/Teacher |
| **Read side** | Clamp limit, Redis read-through, map DTO |
| **Consumers** | Dịch 8 loại event thành `AuditLog` + message tiếng Việt |
| **Write side** | Insert rồi invalidate cache |
| **Cache** | Xóa `audit:recent:50/100/200` |
| **Persistence** | Bảng append-only, index `OccurredAt` |

---

### 6. Sơ đồ Đối tượng — Object Diagram

Snapshot khi ClassService phát `StudentEnrolledEvent` và Admin đọc lại danh sách.

```mermaid
classDiagram
    direction LR

    class evt1 {
        <<object : StudentEnrolledEvent>>
        ClassId = 7
        ClassCode = "K24-A"
        ClassName = "Lập trình C#"
        StudentId = 512
        StudentName = "Trần Thị B"
        OccurredAt = 2026-07-25T06:00:00Z
    }

    class consumer1 {
        <<object : StudentEnrolledConsumer>>
        _writer = auditWriter
    }

    class log1 {
        <<object : AuditLog>>
        Id = 1042
        EventType = "StudentEnrolled"
        StudentId = 512
        StudentCode = "K24-A"
        FullName = "Trần Thị B"
        Message = "Thêm Trần Thị B vào lớp K24-A"
        OccurredAt = 06:00:00Z
        CreatedAt = 06:00:00.42Z
    }

    class item1 {
        <<object : AuditLogItem>>
        Id = 1042
        EventType = "StudentEnrolled"
        StudentCode = "K24-A"
    }

    class key1 {
        <<object : Redis entry>>
        key = "audit:recent:50"
        value = [item1, …]
        ttl = 30s
    }

    evt1 --> consumer1 : consumed by
    consumer1 --> log1 : creates
    log1 --> item1 : maps
    item1 --> key1 : cached in
```

| Object | Điểm nổi bật |
|--------|---------------|
| `log1` | `StudentCode` giữ **mã lớp** `K24-A`, không phải mã học viên |
| `log1.CreatedAt` | Lệch `OccurredAt` 0,42 giây — độ trễ RabbitMQ + ghi DB |
| `key1` | Vừa bị `InvalidateAsync` xóa rồi được nạp lại ở request đọc kế tiếp |

---

### 7. User Story Mapping

**Persona:** Admin, Teacher (Giáo vụ), Hệ thống (publisher & consumer).

```text
EPIC: Nhật ký hoạt động hệ thống (NotificationService)
│
├─ ACTIVITY: Theo dõi hoạt động
│   ├─ US-01  Admin xem N hoạt động gần nhất theo thứ tự thời gian.
│   ├─ US-02  Teacher xem nhật ký để đối chiếu thay đổi học viên / lớp.
│   ├─ US-03  Mỗi dòng nhật ký có câu tiếng Việt dễ đọc.
│   └─ US-04  Điều chỉnh số dòng muốn xem qua tham số limit.
│
├─ ACTIVITY: Thu thập sự kiện tự động
│   ├─ US-05  Hệ thống ghi nhật ký khi tạo/sửa/xóa học viên.
│   ├─ US-06  Hệ thống ghi nhật ký khi tạo/sửa/xóa lớp.
│   ├─ US-07  Hệ thống ghi nhật ký khi thêm/xóa học viên khỏi lớp.
│   └─ US-08  Nghiệp vụ Student/Class không bị chậm vì ghi audit (bất đồng bộ).
│
├─ ACTIVITY: Hiệu năng & vận hành
│   ├─ US-09  Truy vấn nhật ký được cache Redis 30 giây.
│   ├─ US-10  Nhật ký mới làm mới cache ngay (limit 50/100/200).
│   ├─ US-11  Consumer lỗi được retry, không mất sự kiện.
│   └─ US-12  Health check báo trạng thái SQL + Redis.
│
└─ ACTIVITY: Bảo mật
    ├─ US-13  Chỉ Admin/Teacher đọc được nhật ký.
    └─ US-14  Không tồn tại API cho phép ghi hoặc sửa nhật ký từ bên ngoài.
```

#### MoSCoW

| ID | Story | Priority | Endpoint / cơ chế |
|----|-------|----------|-------------------|
| US-01 | Xem hoạt động gần nhất | Must | `GET /api/auditlogs` |
| US-02 | Teacher đọc nhật ký | Must | `AppRoles.AdminOrTeacher` |
| US-03 | Message tiếng Việt | Must | Dựng trong consumer |
| US-04 | Tùy chỉnh limit | Should | Clamp `[1, 200]` |
| US-05 | Audit học viên | Must | 3 Student consumer |
| US-06 | Audit lớp | Must | 3 Class consumer |
| US-07 | Audit ghi danh | Must | 2 Enrollment consumer |
| US-08 | Bất đồng bộ | Must | RabbitMQ + MassTransit |
| US-09 | Cache đọc | Should | `CacheTtl.AuditLog` 30s |
| US-10 | Invalidate sau ghi | Should | `AuditCacheInvalidator` |
| US-11 | Retry consumer | Should | MassTransit error transport |
| US-12 | Health check | Could | `GET /health` |
| US-13 | Giới hạn role | Must | `[Authorize(Roles=…)]` |
| US-14 | Không API ghi | Must | Chỉ có 1 action GET |

Chưa đáp ứng (backlog): lọc theo `EventType` / khoảng thời gian, phân trang thay cho `limit`, lưu actor thực hiện và before/after diff, idempotency key chống trùng, invalidate theo pattern cho mọi `limit`.

#### Story → Component

```mermaid
flowchart LR
    subgraph Stories
        US01[US-01 Xem gần nhất]
        US07[US-07 Audit ghi danh]
        US09[US-09 Cache đọc]
        US10[US-10 Invalidate]
        US13[US-13 Role]
    end
    subgraph Components
        C[AuditLogsController]
        Q[AuditLogQueryService]
        Cons[StudentEnrolledConsumer]
        W[AuditLogWriter]
        Inv[AuditCacheInvalidator]
        R[AuditLogRepository]
    end

    US01 --> C --> Q --> R
    US13 --> C
    US09 --> Q
    US07 --> Cons --> W --> R
    US10 --> W --> Inv
```

---

## Nguyên lý hoạt động

### 1. Khởi động service

```
EnvLoader.Load()
      │
      ├─ SQL_*, JWT_*, REDIS_*, RabbitMQ:*
      ▼
WebApplicationBuilder
      ├─ AddControllers + JSON camelCase
      ├─ AddSharedJwtAuthentication
      ├─ AddAppRedisCache(..., instance "notification")
      ├─ AddFrontendCors
      ├─ AddNotificationDatabase → NotificationDbContext
      ├─ AddScoped<IAuditLogRepository, AuditLogRepository>
      ├─ AddScoped<IAuditLogQueryService, AuditLogQueryService>
      ├─ AddScoped<IAuditLogWriter, AuditLogWriter>
      ├─ AddSingleton<IAuditCacheInvalidator, AuditCacheInvalidator>
      └─ AddNotificationMessaging → MassTransit + RabbitMQ + 8 consumers
      ▼
InitializeNotificationDatabaseAsync() → EnsureCreated (retry)
      ▼
CORS → Authentication → Authorization → Controllers
GET /health → kiểm tra NotificationDb + Redis write ping
```

Service không gọi HTTP sang service khác và không có API ghi audit trực tiếp.

### 2. Phân quyền

| Hành động | Ai được |
|-----------|---------|
| `GET /api/auditlogs` | Admin hoặc Teacher |
| Ghi audit | Chỉ MassTransit consumers nội bộ |

Student hoặc role khác nhận `403`; chưa xác thực nhận `401`.

### 3. Luồng ghi audit

```
Publisher (StudentService / ClassService)
      │  Shared.Events.*Event
      ▼
RabbitMQ exchange / queue do MassTransit cấu hình
      ▼
IConsumer<TEvent>.Consume
      ├─ lấy snapshot từ event
      ├─ tạo Message tiếng Việt
      └─ IAuditLogWriter.WriteAsync(AuditLog)
              ├─ Repository.AddAsync → SaveChanges
              └─ AuditCacheInvalidator.InvalidateAsync()
                    └─ xóa audit:recent:50/100/200
```

`OccurredAt` lấy từ publisher; `CreatedAt` là lúc NotificationService ghi DB.

### 4. Các event được consume

| Event | Publisher chính | Message audit |
|-------|-----------------|---------------|
| `StudentCreatedEvent` | StudentService | Học viên mới: tên (mã) - email |
| `StudentUpdatedEvent` | StudentService | Cập nhật học viên: tên (mã) |
| `StudentDeletedEvent` | StudentService | Đã xóa học viên: tên (mã) |
| `ClassCreatedEvent` | ClassService | Tạo lớp mới: tên (mã lớp) |
| `ClassUpdatedEvent` | ClassService | Cập nhật lớp: tên (mã lớp) |
| `ClassDeletedEvent` | ClassService | Xóa lớp: tên (mã lớp) |
| `StudentEnrolledEvent` | ClassService | Thêm học viên vào lớp |
| `StudentUnenrolledEvent` | ClassService | Xóa học viên khỏi lớp |

`StudentClassChangedEvent` không được NotificationService consume; ClassService dùng event này để đồng bộ enrollment.

### 5. Mapping event → AuditLog

| Nhóm event | `StudentId` | `StudentCode` | `FullName` |
|------------|-------------|---------------|------------|
| Student create/update/delete | ID học viên | Mã học viên | Tên học viên |
| Class create/update/delete | `0` mặc định | **Mã lớp** | **Tên lớp** |
| Enroll/unenroll | ID học viên | **Mã lớp** | Tên học viên |

Tên field `StudentCode` hiện được tái sử dụng để chứa `ClassCode` đối với event lớp/ghi danh; frontend cần diễn giải theo `EventType`.

### 6. Luồng đọc và cache Redis

```
GET /api/auditlogs?limit=50
      ├─ limit clamp [1, 200]
      ├─ key = audit:recent:{limit}
      ├─ Redis hit → trả AuditLogItem[]
      └─ Redis miss
            ├─ DB: ORDER BY OccurredAt DESC TAKE limit
            ├─ Entity → AuditLogItem
            └─ SetJson(CacheTtl.AuditLog)
```

Cache invalidator hiện chỉ xóa ba key phổ biến: `50`, `100`, `200`. Nếu client dùng limit khác (ví dụ 25), key đó không được xóa ngay khi có event mới và chỉ cập nhật khi TTL hết.

### 7. Độ tin cậy và tính nhất quán

- Audit được ghi bất đồng bộ nên API nghiệp vụ không chờ NotificationService.
- RabbitMQ tạm lỗi không làm request Student/Class phụ thuộc trực tiếp vào DB audit.
- Consumer chỉ hoàn tất sau khi `SaveChangesAsync` và invalidate cache thành công; exception sẽ để MassTransit áp dụng cơ chế retry/error transport.
- Hiện không có `EventId` hoặc unique idempotency key. RabbitMQ giao lặp có thể tạo audit trùng.
- Đây là nhật ký hoạt động nghiệp vụ, chưa phải audit bảo mật đầy đủ: không lưu actor/user thực hiện, IP hay before/after diff.

### 8. Health check

```
GET /health
      ├─ db.Database.CanConnectAsync()
      └─ Redis SET health:ping = 1 (TTL 5 giây)
```

SQL hoặc Redis lỗi đều trả `503`. Field `redis` dùng chung biến `ok`, nên thể hiện trạng thái tổng hợp chứ không tách riêng chính xác SQL/Redis.

### 9. Phân loại lỗi

| Trường hợp | Kết quả |
|------------|---------|
| JWT thiếu / invalid | `401` |
| Không phải Admin/Teacher | `403` |
| `limit < 1` / `> 200` | Không lỗi; clamp về 1 / 200 |
| SQL hoặc Redis health lỗi | `503` |
| Consumer ghi DB lỗi | Message retry / error queue theo MassTransit |

---

## Chi tiết từng file & biến / trường

### `Program.cs`

| Thành phần | Việc |
|------------|------|
| `AddAppRedisCache(..., "notification")` | Redis cache namespace service |
| `AddNotificationDatabase` | Đăng ký `NotificationDbContext` |
| Query service / writer | Tách luồng đọc và ghi |
| `AddNotificationMessaging` | Đăng ký MassTransit consumers |
| `/health` | Kiểm tra SQL + Redis |

### `Controllers/AuditLogsController.cs`

| Thành viên | Việc |
|------------|------|
| Route | `api/[controller]` → `api/auditlogs` |
| `[Authorize(Roles = AdminOrTeacher)]` | Chặn toàn controller |
| `GetAll(limit=50)` | Gọi `GetRecentAsync`; service clamp tối đa 200 |

### `Entities/AuditLog.cs`

| Field | Ý nghĩa |
|-------|---------|
| `Id` | int PK identity |
| `EventType` | Tên loại sự kiện, max 50 |
| `StudentId` | ID học viên; `0` với event chỉ liên quan lớp |
| `StudentCode` | Mã học viên hoặc mã lớp tùy event, max 20 |
| `FullName` | Tên học viên hoặc lớp, max 100 |
| `Message` | Nội dung tiếng Việt, max 500 |
| `OccurredAt` | Thời điểm publisher tạo event |
| `CreatedAt` | UTC lúc ghi DB |

### `Dto/AuditLogDtos.cs`

`AuditLogItem` là response record gồm toàn bộ field entity; không expose navigation hay metadata nội bộ.

### `Data/NotificationDbContext.cs`

| Cấu hình | Việc |
|----------|------|
| `DbSet<AuditLog>` | Bảng audit |
| Required/max length | EventType 50, StudentCode 20, FullName 100, Message 500 |
| Index `OccurredAt` | Tối ưu truy vấn recent |

### `Data/DatabaseBootstrap.cs`

`ServiceDatabase.Notification` → `NotificationDb`; `EnsureCreated`.

### `Repositories/IAuditLogRepository.cs`

Contract tối giản: `GetRecentAsync(limit)` và `AddAsync(log)`.

### `Repositories/AuditLogRepository.cs`

| Method | Cơ chế |
|--------|--------|
| `GetRecentAsync` | `OrderByDescending(OccurredAt).Take(limit)` |
| `AddAsync` | Insert + `SaveChangesAsync` |

### `Services/IAuditLogService.cs`

| Interface | Việc |
|-----------|------|
| `IAuditLogQueryService` | Đọc recent logs |
| `IAuditLogWriter` | Ghi một `AuditLog` |

### `Services/AuditLogService.cs`

| Class | Việc |
|-------|------|
| `AuditLogQueryService` | Clamp limit, Redis read-through, entity → DTO |
| `AuditLogWriter` | DB insert rồi invalidate cache |

### `Messaging/Messaging.cs`

| Thành phần | Việc |
|------------|------|
| `AuditCacheInvalidator` | Xóa recent keys 50/100/200 |
| `RabbitMqSetup` | Host/virtual host/user/password + `ConfigureEndpoints` |
| 3 Student consumers | Created, Updated, Deleted |
| 3 Class consumers | Created, Updated, Deleted |
| 2 Enrollment consumers | Enrolled, Unenrolled |

RabbitMQ fallback: host `localhost`, virtual host `/`, tài khoản `guest/guest`.

### `Properties/launchSettings.json`

`applicationUrl`: `http://localhost:5002`.

Chi tiết kiến trúc chung: [`../README.md`](../README.md).
