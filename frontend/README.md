# Frontend — React + TypeScript + Vite

Giao diện quản lý học viên & nhân sự. Gọi API qua **Gateway** (`VITE_API_URL`, mặc định `http://localhost:5080`).

| | |
|--|--|
| **Port** | `5173` (`npm run dev`) |
| **Stack** | React 19, TypeScript, Vite 8, Tailwind CSS 4, Font Awesome |
| **Auth** | JWT trong `AuthContext` (login / refresh / logout) |

---

## Cấu trúc thư mục `frontend/`

```
frontend/
├── README.md
├── package.json
├── package-lock.json
├── index.html                 ← Entry HTML
├── vite.config.ts             ← Vite + React + Tailwind plugin
├── eslint.config.js
├── tsconfig.json
├── tsconfig.app.json
├── tsconfig.node.json
├── .gitignore
│
├── public/
│   ├── favicon.svg
│   └── icons.svg
│
└── src/
    ├── main.tsx               ← ReactDOM.createRoot + AuthProvider
    ├── App.tsx                ← Tab theo quyền, layout chính
    ├── index.css              ← Tailwind + style app + CV resume
    ├── assets/                ← Ảnh tĩnh (hero, logo…)
    ├── context/               ← Auth / session
    ├── types/                 ← Kiểu TypeScript
    ├── services/              ← Gọi API Gateway
    ├── hooks/                 ← Hook tải danh sách / phân trang
    └── components/            ← Màn hình + UI dùng chung
        ├── layout/
        ├── ui/
        └── *.tsx              ← Từng module quản lý
```

---

## Chi tiết từng thư mục `src/`

### Root `src/`

```
src/
├── main.tsx                   ← Bootstrap React, bọc AuthProvider
├── App.tsx                    ← Sidebar tabs, quyền, render màn hình
└── index.css                  ← Global CSS, admin UI, .resume-* (CV)
```

| File | Vai trò |
|------|---------|
| `main.tsx` | Mount `#root`, bọc `AuthProvider` |
| `App.tsx` | Đăng nhập → layout; chọn tab theo permission; mở form/modal |
| `index.css` | Tailwind + theme admin + style hồ sơ CV (in ấn, màu theme) |

### `src/context/`

```
context/
└── AuthContext.tsx            ← user, token, login/logout/refresh, can*
```

### `src/types/`

```
types/
├── auth.ts                    ← User, login response, session
├── permission.ts              ← Mã quyền, nhãn menu
├── paging.ts                  ← PagedResult / query
├── student.ts                 ← Học viên
├── classRoom.ts               ← Lớp học
├── auditLog.ts                ← Nhật ký sự kiện
└── userProfile.ts             ← Hồ sơ, CV content/layout/theme
```

### `src/services/`

Mỗi file map 1 (hoặc vài) API trên Gateway. `apiClient.ts` gắn JWT + refresh.

```
services/
├── apiClient.ts               ← fetch wrapper, Bearer token, resolveMediaUrl
├── pagedListHelpers.ts        ← Helper phân trang / query chung
├── authApi.ts                 ← /api/auth
├── studentApi.ts              ← /api/students
├── classApi.ts                ← /api/classes
├── auditLogApi.ts             ← /api/auditlogs
├── rolesApi.ts                ← /api/roles
├── permissionsApi.ts          ← /api/permissions
├── positionsApi.ts            ← /api/positions
├── departmentsApi.ts          ← /api/departments
├── typesApi.ts                ← /api/types
├── userProfilesApi.ts         ← /api/userprofiles (+ avatar)
├── contractsApi.ts            ← /api/contracts
├── insuranceApi.ts            ← /api/insurance-infos
├── certificatesApi.ts         ← /api/certificates
├── experiencesApi.ts          ← /api/experiences
└── researchWorksApi.ts        ← /api/research-works
```

### `src/hooks/`

```
hooks/
├── usePagedList.ts            ← Hook generic list + page + search
├── useStudents.ts             ← Danh sách học viên
├── useClasses.ts              ← Danh sách lớp
└── useAuditLogs.ts            ← Nhật ký sự kiện
```

### `src/components/layout/`

```
layout/
└── Sidebar.tsx                ← Menu trái theo tab + quyền
```

### `src/components/ui/`

UI dùng chung (modal, toolbar, phân trang…).

```
ui/
├── Modal.tsx
├── ConfirmDialog.tsx
├── DataToolbar.tsx            ← Search / import / thêm mới
├── EmptyState.tsx
├── ImportModal.tsx
├── PageLoader.tsx
└── Pagination.tsx
```

### `src/components/` — màn hình nghiệp vụ

```
components/
├── LoginPage.tsx              ← Đăng nhập
│
├── StudentList.tsx            ← Tab Học viên
├── StudentForm.tsx
├── ClassList.tsx              ← Tab Lớp học
├── ClassForm.tsx
├── ClassDetailPanel.tsx       ← Chi tiết lớp + ghi danh
│
├── UserManagement.tsx         ← Tài khoản
├── RoleManagement.tsx         ← Vai trò
├── PermissionManagement.tsx   ← Permissions
├── PositionManagement.tsx     ← Chức vụ
├── DepartmentManagement.tsx   ← Phòng ban
├── TypeManagement.tsx         ← Loại dữ liệu (catalog)
├── SessionManagement.tsx      ← Phiên đăng nhập
│
├── ProfileManagement.tsx      ← Hồ sơ nhân sự (danh sách + chọn CV)
├── ProfileCvView.tsx          ← Xem/sửa CV (layout, màu, in)
├── ProfileLinkedRecords.tsx   ← BH / chứng chỉ / KN / NCKH trên CV
│
├── ContractManagement.tsx     ← Hợp đồng
├── InsuranceManagement.tsx    ← Bảo hiểm
├── CertificateManagement.tsx  ← Chứng chỉ
├── ExperienceManagement.tsx   ← Kinh nghiệm
├── ResearchWorkManagement.tsx ← Công trình nghiên cứu
│
└── AuditLogList.tsx           ← Nhật ký sự kiện RabbitMQ
```

| Component | Tab / chức năng |
|-----------|-----------------|
| `LoginPage` | Màn hình đăng nhập |
| `StudentList` + `StudentForm` | Học viên |
| `ClassList` + `ClassForm` + `ClassDetailPanel` | Lớp học + ghi danh |
| `UserManagement` | Tài khoản |
| `RoleManagement` | Vai trò |
| `PermissionManagement` | Permissions |
| `PositionManagement` | Chức vụ |
| `DepartmentManagement` | Phòng ban |
| `TypeManagement` | Loại dữ liệu |
| `SessionManagement` | Phiên đăng nhập |
| `ProfileManagement` + `ProfileCvView` + `ProfileLinkedRecords` | Hồ sơ nhân sự / CV |
| `ContractManagement` | Hợp đồng |
| `InsuranceManagement` | Bảo hiểm |
| `CertificateManagement` | Chứng chỉ |
| `ExperienceManagement` | Kinh nghiệm |
| `ResearchWorkManagement` | Nghiên cứu |
| `AuditLogList` | Nhật ký sự kiện |

### `src/assets/` & `public/`

```
assets/
├── hero.png
├── react.svg
└── vite.svg

public/
├── favicon.svg
└── icons.svg
```

---

## Luồng ứng dụng

```
main.tsx
  └── AuthProvider (context/AuthContext)
        └── App.tsx
              ├── chưa login → LoginPage
              └── đã login
                    ├── Sidebar (tabs theo permission)
                    └── components/*Management | List | ProfileCvView
                              └── services/*Api → Gateway :5080
```

---

## Tab trong `App.tsx` (theo quyền)

| Tab id | Nhãn | Component chính |
|--------|------|-----------------|
| `students` | Học viên | `StudentList` |
| `classes` | Lớp học | `ClassList` |
| `users` | Tài khoản | `UserManagement` |
| `profiles` | Hồ sơ nhân sự | `ProfileManagement` → `ProfileCvView` |
| `roles` | Vai trò | `RoleManagement` |
| `permissions` | Permissions | `PermissionManagement` |
| `positions` | Chức vụ | `PositionManagement` |
| `departments` | Phòng ban | `DepartmentManagement` |
| `types` | Loại dữ liệu | `TypeManagement` |
| `contracts` | Hợp đồng | `ContractManagement` |
| `insurance` | Bảo hiểm | `InsuranceManagement` |
| `certificates` | Chứng chỉ | `CertificateManagement` |
| `experiences` | Kinh nghiệm | `ExperienceManagement` |
| `research` | Nghiên cứu | `ResearchWorkManagement` |
| `sessions` | Phiên đăng nhập | `SessionManagement` |
| `audit` | Nhật ký sự kiện | `AuditLogList` |

---

## Chạy frontend

Từ thư mục gốc repo (khuyên dùng):

```bash
npm start          # Docker + toàn bộ backend + frontend
```

Chỉ frontend (Gateway phải đang chạy):

```bash
cd frontend
npm install
npm run dev        # http://localhost:5173
```

Biến môi trường (file `.env` gốc repo):

| Biến | Mặc định | Ý nghĩa |
|------|----------|---------|
| `VITE_API_URL` | `http://localhost:5080` | Base URL Gateway |

Tổng quan monorepo / backend: [`../README.md`](../README.md), [`../backend/README.md`](../backend/README.md).
