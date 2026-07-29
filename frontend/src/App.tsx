import { useCallback, useEffect, useMemo, useState } from 'react';
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import {
  faBook,
  faBriefcase,
  faBusinessTime,
  faChartLine,
  faDesktop,
  faIdCard,
  faKey,
  faPlus,
  faRotateRight,
  faFileContract,
  faLayerGroup,
  faAward,
  faFlask,
  faGraduationCap,
  faBookOpen,
  faCirclePlay,
  faNewspaper,
  faComments,
  faShieldHalved,
  faSitemap,
  faTriangleExclamation,
  faUserShield,
  faUserTag,
  faUsers,
  faWaveSquare,
} from '@fortawesome/free-solid-svg-icons';
import { AuditLogList } from './components/AuditLogList';
import { ClassDetailPanel } from './components/ClassDetailPanel';
import { ClassForm } from './components/ClassForm';
import { ClassList } from './components/ClassList';
import { Sidebar, type AppTab } from './components/layout/Sidebar';
import { CertificateManagement } from './components/CertificateManagement';
import { ContractManagement } from './components/ContractManagement';
import { CourseManagement } from './components/CourseManagement';
import { ChapterManagement } from './components/ChapterManagement';
import { LessonManagement } from './components/LessonManagement';
import { ArticleManagement } from './components/ArticleManagement';
import { QaManagement } from './components/QaManagement';
import { DepartmentManagement } from './components/DepartmentManagement';
import { ExperienceManagement } from './components/ExperienceManagement';
import { InsuranceManagement } from './components/InsuranceManagement';
import { PermissionManagement } from './components/PermissionManagement';
import { PositionManagement } from './components/PositionManagement';
import { ProfileManagement } from './components/ProfileManagement';
import { ResearchWorkManagement } from './components/ResearchWorkManagement';
import { RoleManagement } from './components/RoleManagement';
import { SessionManagement } from './components/SessionManagement';
import { StudentForm } from './components/StudentForm';
import { StudentList } from './components/StudentList';
import { TypeManagement } from './components/TypeManagement';
import { UserManagement } from './components/UserManagement';
import { ConfirmDialog } from './components/ui/ConfirmDialog';
import { DataToolbar } from './components/ui/DataToolbar';
import { ImportModal } from './components/ui/ImportModal';
import { Modal } from './components/ui/Modal';
import { useAuth } from './context/AuthContext';
import { useAuditLogs } from './hooks/useAuditLogs';
import { useClassDetail, useClasses } from './hooks/useClasses';
import { useStudents } from './hooks/useStudents';
import { authApi } from './services/authApi';
import { classApi } from './services/classApi';
import { studentApi } from './services/studentApi';
import type { AuthUser } from './types/auth';
import type { ClassRoom, CreateClassRequest } from './types/classRoom';
import type { CreateStudentRequest, Student } from './types/student';
import type { ExportFormat } from './types/paging';
const SIDEBAR_KEY = 'sidebar-collapsed';

type ConfirmState = {
  title: string;
  message: string;
  confirmText: string;
  onConfirm: () => Promise<void>;
};

const navItems: { id: AppTab; label: string; icon: typeof faUsers }[] = [
  { id: 'students', label: 'Học viên', icon: faUsers },
  { id: 'classes', label: 'Lớp học', icon: faBook },
  { id: 'users', label: 'Tài khoản', icon: faUserShield },
  { id: 'profiles', label: 'Hồ sơ nhân sự', icon: faIdCard },
  { id: 'roles', label: 'Vai trò', icon: faUserTag },
  { id: 'permissions', label: 'Permissions', icon: faKey },
  { id: 'positions', label: 'Chức vụ', icon: faBriefcase },
  { id: 'departments', label: 'Phòng ban', icon: faSitemap },
  { id: 'types', label: 'Loại dữ liệu', icon: faLayerGroup },
  { id: 'contracts', label: 'Hợp đồng', icon: faFileContract },
  { id: 'insurance', label: 'Bảo hiểm', icon: faShieldHalved },
  { id: 'certificates', label: 'Chứng chỉ', icon: faAward },
  { id: 'experiences', label: 'Kinh nghiệm', icon: faBusinessTime },
  { id: 'research', label: 'Nghiên cứu', icon: faFlask },
  { id: 'courses', label: 'Khoá học', icon: faGraduationCap },
  { id: 'chapters', label: 'Chương học', icon: faBookOpen },
  { id: 'lessons', label: 'Bài học', icon: faCirclePlay },
  { id: 'articles', label: 'Bài viết', icon: faNewspaper },
  { id: 'qa', label: 'Hỏi đáp', icon: faComments },
  { id: 'sessions', label: 'Phiên đăng nhập', icon: faDesktop },
  { id: 'audit', label: 'Nhật ký sự kiện', icon: faWaveSquare },
];

function App() {
  const { user, logout, canWrite, canManageUsers, canViewAuditLogs } = useAuth();
  const [tab, setTab] = useState<AppTab>('students');
  const [sidebarCollapsed, setSidebarCollapsed] = useState(
    () => localStorage.getItem(SIDEBAR_KEY) === 'true',
  );
  const [allUsers, setAllUsers] = useState<AuthUser[]>([]);

  const toggleSidebar = () => {
    setSidebarCollapsed(prev => {
      const next = !prev;
      localStorage.setItem(SIDEBAR_KEY, String(next));
      return next;
    });
  };

  const loadUsers = useCallback(async () => {
    if (!canManageUsers) return;
    try {
      setAllUsers(await authApi.getUsers());
    } catch {
      setAllUsers([]);
    }
  }, [canManageUsers]);

  useEffect(() => { void loadUsers(); }, [loadUsers]);

  useEffect(() => {
    if (tab === 'audit' && !canViewAuditLogs) setTab('students');
    if ((tab === 'users' || tab === 'roles' || tab === 'permissions' || tab === 'positions' || tab === 'departments' || tab === 'types' || tab === 'contracts' || tab === 'insurance' || tab === 'certificates' || tab === 'experiences' || tab === 'research' || tab === 'courses' || tab === 'chapters' || tab === 'lessons' || tab === 'articles' || tab === 'qa') && !canManageUsers) setTab('students');
  }, [tab, canViewAuditLogs, canManageUsers]);

  const {
    students, pickerStudents, page, totalPages, totalCount, q,
    loading: stLoading, error: stError, setPage, setSearch,
    createStudent, updateStudent, deleteStudent, refetch: refetchStudents,
  } = useStudents();
  const { classes, pickerClasses, page: clPage, totalPages: clTotalPages, totalCount: clTotalCount, q: clQ,
    loading: clLoading, error: clError, setPage: setClPage, setSearch: setClSearch,
    createClass, updateClass, deleteClass, enrollStudents, unenrollStudent, refetch: refetchClasses } = useClasses();
  const { logs, loading: logsLoading, refetch: refetchLogs } = useAuditLogs(canViewAuditLogs);

  const [studentModalOpen, setStudentModalOpen] = useState(false);
  const [editingStudent, setEditingStudent] = useState<Student | null>(null);
  const [studentImportOpen, setStudentImportOpen] = useState(false);

  const [classModalOpen, setClassModalOpen] = useState(false);
  const [classImportOpen, setClassImportOpen] = useState(false);
  const [editingClass, setEditingClass] = useState<ClassRoom | null>(null);

  const [classDetailOpen, setClassDetailOpen] = useState(false);
  const [selectedClassId, setSelectedClassId] = useState<number | null>(null);
  const [selectedClassName, setSelectedClassName] = useState('');
  const { detail: classDetail, loading: detailLoading, refetch: refetchDetail } = useClassDetail(selectedClassId);

  const [confirm, setConfirm] = useState<ConfirmState | null>(null);

  const refreshLogs = () => setTimeout(refetchLogs, 500);

  const openCreateStudent = () => {
    setEditingStudent(null);
    setStudentModalOpen(true);
  };

  const openEditStudent = (s: Student) => {
    setEditingStudent(s);
    setStudentModalOpen(true);
  };

  const closeStudentModal = () => {
    setStudentModalOpen(false);
    setEditingStudent(null);
  };

  const openCreateClass = () => {
    setEditingClass(null);
    setClassModalOpen(true);
  };

  const openEditClass = (c: ClassRoom) => {
    setEditingClass(c);
    setClassModalOpen(true);
  };

  const closeClassModal = () => {
    setClassModalOpen(false);
    setEditingClass(null);
  };

  const openClassDetail = (c: ClassRoom) => {
    setSelectedClassId(c.id);
    setSelectedClassName(c.name);
    setClassDetailOpen(true);
  };

  const closeClassDetail = () => {
    setClassDetailOpen(false);
    setSelectedClassId(null);
    setSelectedClassName('');
  };

  const handleStudentSubmit = async (data: CreateStudentRequest) => {
    if (editingStudent) await updateStudent(editingStudent.id, data);
    else await createStudent(data);
    await refetchClasses();
    if (selectedClassId !== null) await refetchDetail();
    refreshLogs();
  };

  const handleClassSubmit = async (data: CreateClassRequest) => {
    if (editingClass) await updateClass(editingClass.id, data);
    else await createClass(data);
    refreshLogs();
  };

  const handleEnroll = async (studentIds: number[]) => {
    if (selectedClassId === null) return;
    await enrollStudents(selectedClassId, studentIds);
    await refetchDetail();
    await refetchClasses();
    await refetchStudents();
    refreshLogs();
  };

  const handleUnenroll = async (studentId: number) => {
    if (selectedClassId === null) return;
    await unenrollStudent(selectedClassId, studentId);
    await refetchDetail();
    await refetchClasses();
    await refetchStudents();
    refreshLogs();
  };

  const pageTitle = tab === 'students' ? 'Quản lý học viên'
    : tab === 'classes' ? 'Quản lý lớp học'
    : tab === 'users' ? 'Quản lý tài khoản'
    : tab === 'profiles' ? 'Hồ sơ nhân sự'
    : tab === 'permissions' ? 'Quản lý permissions'
    : tab === 'positions' ? 'Quản lý chức vụ'
    : tab === 'departments' ? 'Quản lý phòng ban'
    : tab === 'types' ? 'Quản lý loại dữ liệu'
    : tab === 'contracts' ? 'Quản lý hợp đồng'
    : tab === 'insurance' ? 'Quản lý bảo hiểm'
    : tab === 'certificates' ? 'Quản lý chứng chỉ'
    : tab === 'experiences' ? 'Quản lý kinh nghiệm'
    : tab === 'research' ? 'Quản lý công trình nghiên cứu'
    : tab === 'courses' ? 'Quản lý khoá học'
    : tab === 'chapters' ? 'Quản lý chương học'
    : tab === 'lessons' ? 'Quản lý bài học'
    : tab === 'articles' ? 'Quản lý bài viết'
    : tab === 'qa' ? 'Quản lý hỏi đáp'
    : tab === 'sessions' ? 'Phiên đăng nhập'
    : tab === 'audit' ? 'Nhật ký sự kiện'
    : 'Quản lý vai trò';
  const pageDesc = tab === 'students'
    ? (canWrite ? 'Thêm, sửa, xóa hồ sơ học viên' : 'Xem danh sách học viên')
    : tab === 'classes'
      ? (canWrite ? 'Tạo lớp, ghi danh và quản lý sĩ số' : 'Xem danh sách lớp học')
      : tab === 'users'
        ? 'Tạo và phân quyền người dùng hệ thống'
        : tab === 'profiles'
          ? 'Thông tin cá nhân UserProfiles liên kết tài khoản'
          : tab === 'permissions'
            ? 'Quản lý quyền chi tiết theo Xem / Thêm / Sửa / Xóa'
            : tab === 'positions'
              ? 'Chức vụ nghiệp vụ trung tâm — khác Role phân quyền'
              : tab === 'departments'
                ? 'Cấu trúc cây phòng ban · sơ đồ tổ chức'
                : tab === 'types'
                  ? 'Danh mục loại dùng chung: hợp đồng, bảo hiểm, bằng cấp…'
                  : tab === 'contracts'
                    ? 'Theo dõi thời hạn · lương · loại hợp đồng'
                    : tab === 'insurance'
                      ? 'BHXH · BHYT · bảo hiểm nghề nghiệp'
                      : tab === 'certificates'
                        ? 'Chuyên môn · ngoại ngữ · tin học · kỹ năng mềm'
                        : tab === 'experiences'
                          ? 'Nơi làm việc · chức vụ · kinh nghiệm ICU'
                          : tab === 'research'
                            ? 'Bài báo · đề tài · sách · hội nghị'
                            : tab === 'courses'
                              ? 'Khoá đào tạo · bồi dưỡng · chứng chỉ nghiệp vụ'
                            : tab === 'chapters'
                              ? 'Nội dung chương · số thứ tự · trạng thái xuất bản'
                            : tab === 'lessons'
                              ? 'Nội dung · video · tài liệu của từng bài học'
                            : tab === 'articles'
                              ? 'Tin tức · thông báo · hướng dẫn · blog'
                            : tab === 'qa'
                              ? 'Câu hỏi thường gặp · tuyển sinh · đào tạo'
                            : tab === 'sessions'
            ? 'JWT, refresh token — logout đa thiết bị và revoke'
            : tab === 'audit'
              ? 'Sự kiện đồng bộ qua RabbitMQ từ các microservice'
              : 'Định nghĩa vai trò và quyền truy cập';

  const visibleNav = navItems.filter(item => {
    if (item.id === 'users' || item.id === 'roles' || item.id === 'permissions' || item.id === 'positions' || item.id === 'departments' || item.id === 'types' || item.id === 'contracts' || item.id === 'insurance' || item.id === 'certificates' || item.id === 'experiences' || item.id === 'research' || item.id === 'courses' || item.id === 'chapters' || item.id === 'lessons' || item.id === 'articles' || item.id === 'qa') return canManageUsers;
    if (item.id === 'audit') return canViewAuditLogs;
    return true;
  });

  const linkedAccounts = useMemo(() => {
    const map = new Map<number, { username: string }>();
    for (const u of allUsers) {
      if (u.studentId) map.set(u.studentId, { username: u.username });
    }
    return map;
  }, [allUsers]);

  const mainPad = sidebarCollapsed ? 'pl-[72px]' : 'pl-[260px]';

  return (
    <div className="flex min-h-screen">
      <Sidebar
        collapsed={sidebarCollapsed}
        onToggle={toggleSidebar}
        tab={tab}
        onTabChange={setTab}
        navItems={visibleNav}
        user={user}
        onLogout={logout}
      />

      <div className={`flex min-h-screen flex-1 flex-col transition-[padding] duration-300 ${mainPad}`}>
        <header className="sticky top-0 z-20 border-b border-slate-200/60 bg-white/80 px-8 py-5 backdrop-blur-xl">
          <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
            <div className="animate-fade-in">
              <h1 className="text-2xl font-bold tracking-tight text-slate-900">{pageTitle}</h1>
              <p className="mt-0.5 text-sm text-slate-500">{pageDesc}</p>
            </div>
            <div className="flex items-center gap-3">
              {canWrite && tab === 'students' && (
                <button onClick={openCreateStudent} className="admin-btn-primary">
                  <FontAwesomeIcon icon={faPlus} className="h-3.5 w-3.5" />
                  Thêm học viên
                </button>
              )}
              {canWrite && tab === 'classes' && (
                <button onClick={openCreateClass} className="admin-btn-primary">
                  <FontAwesomeIcon icon={faPlus} className="h-3.5 w-3.5" />
                  Thêm lớp học
                </button>
              )}
              {tab === 'audit' && canViewAuditLogs && (
                <button onClick={refetchLogs} className="admin-btn-secondary">
                  <FontAwesomeIcon icon={faRotateRight} className="h-3.5 w-3.5" />
                  Làm mới
                </button>
              )}
              <span className="badge badge--success">
                <span className="h-1.5 w-1.5 rounded-full bg-emerald-500" />
                Online
              </span>
            </div>
          </div>
        </header>

        <main className="flex-1 px-8 py-7">
          <div className="mb-7 grid grid-cols-2 gap-4 lg:grid-cols-4">
            {[
              { label: 'Tổng học viên', value: stLoading ? '—' : totalCount, icon: faUsers, variant: 'blue' as const },
              { label: 'Lớp học', value: clLoading ? '—' : clTotalCount, icon: faBook, variant: 'violet' as const },
              { label: 'Sự kiện', value: !canViewAuditLogs ? '—' : logsLoading ? '—' : logs.length, icon: faWaveSquare, variant: 'amber' as const },
              { label: 'Trang hiện tại', value: tab === 'students' ? `${page}/${totalPages || 1}` : tab === 'classes' ? `${clPage}/${clTotalPages || 1}` : '—', icon: faChartLine, variant: 'slate' as const },
            ].map(({ label, value, icon, variant }, i) => (
              <div key={label} className={`stat-card stat-card--${variant} animate-fade-in-up ${['stagger-1','stagger-2','stagger-3','stagger-4'][i]} flex items-center gap-4`}>
                <div className={`flex h-12 w-12 shrink-0 items-center justify-center rounded-xl ${
                  variant === 'blue' ? 'bg-indigo-50 text-indigo-600' :
                  variant === 'violet' ? 'bg-violet-50 text-violet-600' :
                  variant === 'amber' ? 'bg-amber-50 text-amber-600' :
                  'bg-slate-100 text-slate-500'
                }`}>
                  <FontAwesomeIcon icon={icon} className="h-5 w-5" />
                </div>
                <div>
                  <p className="text-xs font-medium text-slate-400">{label}</p>
                  <p className="text-2xl font-bold tracking-tight text-slate-900">{value}</p>
                </div>
              </div>
            ))}
          </div>

          {tab === 'students' && (
            <>
              {stError && (
                <div className="alert-error mb-5 animate-fade-in">
                  <FontAwesomeIcon icon={faTriangleExclamation} className="shrink-0" />{stError}
                </div>
              )}
              <div className="admin-card animate-fade-in-up">
                <div className="admin-card-body">
                  <DataToolbar
                    title="Danh sách học viên"
                    description="Tìm gần đúng theo mã, họ tên, email, lớp"
                    search={q}
                    onSearchChange={setSearch}
                    canImportExport={canManageUsers}
                    onImport={() => setStudentImportOpen(true)}
                    onExport={(format: ExportFormat) => void studentApi.exportFile(format, q || undefined)}
                    onDownloadTemplate={(format: ExportFormat) => void studentApi.downloadTemplate(format)}
                    primaryAction={canWrite ? (
                      <button type="button" onClick={openCreateStudent} className="admin-btn-primary">
                        <FontAwesomeIcon icon={faPlus} className="h-3.5 w-3.5" />
                        Thêm học viên
                      </button>
                    ) : undefined}
                  />
                  <StudentList
                    students={students}
                    loading={stLoading}
                    page={page}
                    totalPages={totalPages}
                    totalCount={totalCount}
                    onPageChange={setPage}
                    onEdit={openEditStudent}
                    onDelete={s => setConfirm({
                      title: 'Xóa học viên',
                      message: `Bạn có chắc muốn xóa học viên "${s.fullName}" (${s.studentCode})? Hành động này không thể hoàn tác.`,
                      confirmText: 'Xóa học viên',
                      onConfirm: async () => {
                        await deleteStudent(s.id);
                        refreshLogs();
                      },
                    })}
                    canWrite={canWrite}
                    linkedAccounts={canManageUsers ? linkedAccounts : undefined}
                    highlightStudentId={user?.studentId}
                  />
                </div>
              </div>
            </>
          )}

          {tab === 'classes' && (
            <>
              {clError && (
                <div className="alert-error mb-5 animate-fade-in">
                  <FontAwesomeIcon icon={faTriangleExclamation} className="shrink-0" />{clError}
                </div>
              )}
              <div className="admin-card animate-fade-in-up">
                <div className="admin-card-body">
                  <DataToolbar
                    title="Danh sách lớp học"
                    description="Tìm gần đúng theo mã, tên lớp, phòng ban"
                    search={clQ}
                    onSearchChange={setClSearch}
                    canImportExport={canManageUsers}
                    onImport={() => setClassImportOpen(true)}
                    onExport={(format: ExportFormat) => void classApi.exportFile(format, clQ || undefined)}
                    onDownloadTemplate={(format: ExportFormat) => void classApi.downloadTemplate(format)}
                    primaryAction={canWrite ? (
                      <button type="button" onClick={openCreateClass} className="admin-btn-primary">
                        <FontAwesomeIcon icon={faPlus} className="h-3.5 w-3.5" />
                        Thêm lớp học
                      </button>
                    ) : undefined}
                  />
                  <ClassList
                    classes={classes}
                    loading={clLoading}
                    page={clPage}
                    totalPages={clTotalPages}
                    totalCount={clTotalCount}
                    onPageChange={setClPage}
                    selectedId={classDetailOpen ? selectedClassId : null}
                    onSelect={openClassDetail}
                    onEdit={openEditClass}
                    onDelete={c => setConfirm({
                      title: 'Xóa lớp học',
                      message: `Bạn có chắc muốn xóa lớp "${c.name}" (${c.classCode})? Tất cả dữ liệu ghi danh liên quan sẽ bị ảnh hưởng.`,
                      confirmText: 'Xóa lớp',
                      onConfirm: async () => {
                        await deleteClass(c.id);
                        if (selectedClassId === c.id) closeClassDetail();
                        refreshLogs();
                      },
                    })}
                    canWrite={canWrite}
                  />
                </div>
              </div>
            </>
          )}

          {tab === 'users' && canManageUsers && (
            <UserManagement />
          )}

          {tab === 'profiles' && (
            <ProfileManagement />
          )}

          {tab === 'roles' && canManageUsers && (
            <RoleManagement />
          )}

          {tab === 'permissions' && canManageUsers && (
            <PermissionManagement />
          )}

          {tab === 'positions' && canManageUsers && (
            <PositionManagement />
          )}

          {tab === 'departments' && canManageUsers && (
            <DepartmentManagement />
          )}

          {tab === 'types' && canManageUsers && (
            <TypeManagement />
          )}

          {tab === 'contracts' && canManageUsers && (
            <ContractManagement />
          )}

          {tab === 'insurance' && canManageUsers && (
            <InsuranceManagement />
          )}

          {tab === 'certificates' && canManageUsers && (
            <CertificateManagement />
          )}

          {tab === 'experiences' && canManageUsers && (
            <ExperienceManagement />
          )}

          {tab === 'research' && canManageUsers && (
            <ResearchWorkManagement />
          )}

          {tab === 'courses' && canManageUsers && (
            <CourseManagement />
          )}

          {tab === 'chapters' && canManageUsers && (
            <ChapterManagement />
          )}

          {tab === 'lessons' && canManageUsers && (
            <LessonManagement />
          )}

          {tab === 'articles' && canManageUsers && (
            <ArticleManagement />
          )}

          {tab === 'qa' && canManageUsers && (
            <QaManagement />
          )}

          {tab === 'sessions' && (
            <SessionManagement />
          )}

          {tab === 'audit' && canViewAuditLogs && (
            <section className="animate-fade-in-up">
              <div className="admin-card">
                <div className="admin-card-header">
                  <div>
                    <h2 className="flex items-center gap-2.5 text-sm font-bold text-slate-800">
                      <span className="flex h-7 w-7 items-center justify-center rounded-lg bg-amber-50">
                        <FontAwesomeIcon icon={faWaveSquare} className="text-amber-500" />
                      </span>
                      Luồng sự kiện
                    </h2>
                    <p className="mt-1 pl-9 text-xs text-slate-400">
                      Đồng bộ qua RabbitMQ · StudentService & ClassService
                    </p>
                  </div>
                </div>
                <div className="admin-card-body pt-0">
                  <AuditLogList logs={logs} loading={logsLoading} />
                </div>
              </div>
            </section>
          )}
        </main>

        <footer className="border-t border-slate-200/60 bg-white/50 px-8 py-4 text-center text-xs text-slate-400 backdrop-blur-sm">
          Student · Class · Notification · Auth · Users · UserProfiles · Roles · Permissions · Positions · Departments · Types · Contracts · Insurance · Certificates · Experiences · ResearchWorks · Courses · Chapters · Lessons · Articles · Qa
        </footer>
      </div>

      {/* Student form modal */}
      <Modal
        open={studentModalOpen}
        onClose={closeStudentModal}
        title={editingStudent ? 'Cập nhật học viên' : 'Thêm học viên mới'}
        description={editingStudent ? `Chỉnh sửa hồ sơ ${editingStudent.fullName}` : 'Điền thông tin để tạo hồ sơ học viên mới'}
        size="lg"
      >
        <StudentForm
          student={editingStudent}
          classes={pickerClasses}
          onSubmit={handleStudentSubmit}
          onCancel={closeStudentModal}
          onSuccess={closeStudentModal}
        />
      </Modal>

      {/* Class form modal */}
      <Modal
        open={classModalOpen}
        onClose={closeClassModal}
        title={editingClass ? 'Cập nhật lớp học' : 'Thêm lớp học mới'}
        description={editingClass ? `Chỉnh sửa lớp ${editingClass.name}` : 'Tạo lớp học chính thức mới'}
        size="lg"
      >
        <ClassForm
          classRoom={editingClass}
          onSubmit={handleClassSubmit}
          onCancel={closeClassModal}
          onSuccess={closeClassModal}
        />
      </Modal>

      {/* Class detail modal */}
      <Modal
        open={classDetailOpen}
        onClose={closeClassDetail}
        title={selectedClassName || 'Chi tiết lớp'}
        description="Quản lý danh sách học viên và ghi danh"
        size="xl"
      >
        <ClassDetailPanel
          detail={classDetail}
          loading={detailLoading}
          allStudents={pickerStudents}
          onEnroll={handleEnroll}
          onUnenrollRequest={(studentId, fullName) => setConfirm({
            title: 'Hủy ghi danh',
            message: `Xóa "${fullName}" khỏi lớp "${selectedClassName}"? Học viên vẫn tồn tại trong hệ thống.`,
            confirmText: 'Hủy ghi danh',
            onConfirm: async () => handleUnenroll(studentId),
          })}
          canWrite={canWrite}
        />
      </Modal>

      <ImportModal
        open={studentImportOpen}
        onClose={() => setStudentImportOpen(false)}
        title="Import học viên"
        onUpload={async file => {
          const result = await studentApi.importFile(file);
          await refetchStudents();
          refreshLogs();
          return result;
        }}
      />

      <ImportModal
        open={classImportOpen}
        onClose={() => setClassImportOpen(false)}
        title="Import lớp học"
        onUpload={async file => {
          const result = await classApi.importFile(file);
          await refetchClasses();
          refreshLogs();
          return result;
        }}
      />

      {/* Confirm dialog */}
      <ConfirmDialog
        open={confirm !== null}
        onClose={() => setConfirm(null)}
        onConfirm={confirm?.onConfirm ?? (async () => {})}
        title={confirm?.title ?? ''}
        message={confirm?.message ?? ''}
        confirmText={confirm?.confirmText}
        variant="danger"
      />
    </div>
  );
}

export default App;
