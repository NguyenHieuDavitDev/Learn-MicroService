# Quản lý Sinh viên - Microservice

Đây là project mình làm để học microservice. Bạn có thể thêm/sửa/xóa sinh viên, quản lý lớp học, ghi danh sinh viên vào lớp. Tech stack: ASP.NET 10, SQL Server, RabbitMQ, React TypeScript.

---

## Trong folder có gì?

```
bai1/
├── backend/                 # Code C# (.NET)
│   ├── Gateway/             # Cổng API, port 5000
│   ├── StudentService/      # Quản lý sinh viên, port 5001
│   ├── ClassService/        # Quản lý lớp + ghi danh, port 5003
│   ├── NotificationService/ # Ghi log sự kiện từ RabbitMQ, port 5002
│   └── Shared/              # Event dùng chung giữa các service
│
├── frontend/                # Giao diện React, port 5173
├── docker-compose.yml       # Chạy SQL Server + RabbitMQ
├── start.sh                 # Script chạy tất cả
├── package.json             # Gõ npm start là chạy
└── StudentManagement.sln
```

### Mỗi service làm việc gì?

| Thư mục | Nhiệm vụ | Port |
|---------|----------|------|
| `Gateway` | Nhận request từ web, chuyển sang service đúng | 5000 |
| `StudentService` | CRUD sinh viên, gửi event lên RabbitMQ | 5001 |
| `ClassService` | CRUD lớp, ghi danh / hủy ghi danh sinh viên | 5003 |
| `NotificationService` | Nghe RabbitMQ, lưu nhật ký (audit log) | 5002 |
| `Shared` | Định nghĩa các event (message) dùng chung | — |

### Bên trong StudentService

```
StudentService/
├── Controllers/     # Các API (GET, POST, PUT, DELETE)
├── Services/        # Logic xử lý + gửi RabbitMQ
├── Repositories/    # Code truy vấn database
├── Data/            # EF Core DbContext
├── Models/          # Bảng Students (có ClassRoomId)
├── DTOs/            # Dữ liệu trao đổi với frontend
├── Interfaces/      # Interface cho Repository
├── Messaging/       # Cấu hình RabbitMQ
└── Program.cs       # File khởi động app
```

Mỗi sinh viên có `ClassRoomId` (có thể null) để biết đang thuộc lớp nào. Đây là khóa ngoại logic trỏ sang bảng lớp ở ClassService (vì 2 service dùng 2 database riêng nên không gắn FK trực tiếp trong SQL được).

---

## Hệ thống chạy như thế nào?

Tóm lại luồng như sau:

1. Bạn thao tác trên web (tab **Sinh viên** hoặc **Lớp học**).
2. Frontend gọi API qua **Gateway** (port 5000).
3. Gateway chuyển request sang **StudentService** hoặc **ClassService** tùy URL.
4. Service lưu dữ liệu vào SQL Server, rồi bắn event lên **RabbitMQ**.
5. **NotificationService** nhận event và ghi vào audit log để bạn xem lại.

**Ví dụ thêm sinh viên:** Web gửi request qua Gateway, StudentService lưu vào `StudentDb`, publish event `StudentCreated`, NotificationService ghi log.

**Ví dụ ghi danh vào lớp:** ClassService lưu vào `ClassDb`, bắn event `StudentEnrolled`, StudentService cập nhật `ClassRoomId` cho sinh viên, NotificationService ghi log.

Hai service **không gọi nhau trực tiếp lúc đọc dữ liệu** nhiều (đã tối ưu). Khi cần đồng bộ lớp và sinh viên thì dùng RabbitMQ.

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
1. Tắt process cũ trên port 5000, 5001, 5002, 5003, 5173 (nếu còn chạy)
2. Bật Docker (SQL Server + RabbitMQ)
3. Chờ Docker sẵn sàng
4. Build backend một lần (tránh lỗi khi chạy song song)
5. Chạy cùng lúc: Notification, Student, Class, Gateway, Frontend

| Link | Dùng để |
|------|---------|
| http://localhost:5173 | Mở giao diện web |
| http://localhost:5000 | Gọi API (Gateway) |
| http://localhost:15672 | Xem RabbitMQ (user/pass: guest/guest) |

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
| SQL Server | 14333 |
| RabbitMQ | 5672 |
| RabbitMQ UI | 15672 (guest/guest) |

**Bước 2 - Backend (mở 4 terminal):**

```bash
# Terminal 1
cd backend/NotificationService && dotnet run

# Terminal 2
cd backend/StudentService && dotnet run

# Terminal 3
cd backend/ClassService && dotnet run

# Terminal 4
cd backend/Gateway && dotnet run
```

**Bước 3 - Frontend:**

```bash
cd frontend
npm install
npm run dev
```

Rồi mở trình duyệt: **http://localhost:5173**

---

## Danh sách API (qua Gateway port 5000)

Frontend nên gọi qua `http://localhost:5000`, không gọi thẳng từng service.

### Sinh viên

| Method | URL | Ghi chú |
|--------|-----|---------|
| GET | `/api/students?page=1&pageSize=20` | Lấy danh sách, có phân trang |
| POST | `/api/students` | Thêm sinh viên mới |
| PUT | `/api/students/{id}` | Sửa thông tin |
| DELETE | `/api/students/{id}` | Xóa sinh viên |

### Lớp học

| Method | URL | Ghi chú |
|--------|-----|---------|
| GET | `/api/classes` | Lấy danh sách lớp |
| POST | `/api/classes` | Tạo lớp mới |
| GET | `/api/classes/{id}` | Xem chi tiết lớp + sinh viên trong lớp |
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

Nếu mới vào project, mình suggest đọc lần lượt:

1. `backend/StudentService/Models/` — xem sinh viên lưu những field gì
2. `backend/ClassService/Models/` — xem lớp học và bảng ghi danh
3. `backend/StudentService/Controllers/` — API sinh viên
4. `backend/ClassService/Controllers/` — API lớp + ghi danh
5. `backend/Shared/Events/` — các event gửi qua RabbitMQ
6. `backend/NotificationService/Consumers/` — code nhận event
7. `backend/Gateway/appsettings.json` — Gateway route request thế nào
8. `frontend/src/` — giao diện React, tab Sinh viên / Lớp học

---

## Phần tối ưu (đã làm sẵn trong project)

Project có vài chỗ tối ưu để không bị chậm khi dữ liệu nhiều:

| Cách làm | Tại sao cần |
|----------|-------------|
| Lưu thêm `ClassCode`, `ClassName` trên bảng Student | Đọc danh sách sinh viên không phải gọi sang ClassService |
| Cache thông tin lớp trong RAM (5 phút) | Giảm số lần gọi HTTP khi thêm/sửa sinh viên |
| Phân trang API sinh viên | Không load hết cả nghìn record một lần |
| Đồng bộ lớp - sinh viên qua RabbitMQ | Ghi dữ liệu nhanh hơn, không chờ nhau qua HTTP |

**Đồng bộ giữa sinh viên và lớp hoạt động thế nào:**

- Chọn lớp ở form sinh viên: StudentService bắn `StudentClassChangedEvent`, ClassService cập nhật bảng ghi danh.
- Ghi danh ở tab Lớp học: ClassService bắn `StudentEnrolledEvent`, StudentService cập nhật `ClassRoomId`.
- Đổi tên lớp: ClassService bắn `ClassUpdatedEvent`, StudentService cập nhật tên lớp cho các sinh viên liên quan.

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

(Cảnh báo: lệnh trên xóa hết data trong Docker volume)
# Learn-MicroService
