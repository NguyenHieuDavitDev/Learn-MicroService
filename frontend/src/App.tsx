import { useState } from 'react';
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import {
  faBook,
  faChartLine,
  faGraduationCap,
  faPlus,
  faRotateRight,
  faServer,
  faTriangleExclamation,
  faUsers,
  faWaveSquare,
} from '@fortawesome/free-solid-svg-icons';
import { AuditLogList } from './components/AuditLogList';
import { ClassDetailPanel } from './components/ClassDetailPanel';
import { ClassForm } from './components/ClassForm';
import { ClassList } from './components/ClassList';
import { StudentForm } from './components/StudentForm';
import { StudentList } from './components/StudentList';
import { ConfirmDialog } from './components/ui/ConfirmDialog';
import { Modal } from './components/ui/Modal';
import { useAuditLogs } from './hooks/useAuditLogs';
import { useClassDetail, useClasses } from './hooks/useClasses';
import { useStudents } from './hooks/useStudents';
import type { ClassRoom, CreateClassRequest } from './types/classRoom';
import type { CreateStudentRequest, Student } from './types/student';

type Tab = 'students' | 'classes';

type ConfirmState = {
  title: string;
  message: string;
  confirmText: string;
  onConfirm: () => Promise<void>;
};

const navItems: { id: Tab; label: string; icon: typeof faUsers }[] = [
  { id: 'students', label: 'Sinh viên', icon: faUsers },
  { id: 'classes', label: 'Lớp học', icon: faBook },
];

function App() {
  const [tab, setTab] = useState<Tab>('students');

  const {
    students, pickerStudents, page, totalPages, totalCount,
    loading: stLoading, error: stError, setPage,
    createStudent, updateStudent, deleteStudent, refetch: refetchStudents,
  } = useStudents();
  const { classes, loading: clLoading, error: clError, createClass, updateClass, deleteClass, enrollStudents, unenrollStudent, refetch: refetchClasses } = useClasses();
  const { logs, loading: logsLoading, refetch: refetchLogs } = useAuditLogs();

  const [studentModalOpen, setStudentModalOpen] = useState(false);
  const [editingStudent, setEditingStudent] = useState<Student | null>(null);

  const [classModalOpen, setClassModalOpen] = useState(false);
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

  const pageTitle = tab === 'students' ? 'Quản lý sinh viên' : 'Quản lý lớp học';
  const pageDesc = tab === 'students'
    ? 'Thêm, sửa, xóa hồ sơ sinh viên'
    : 'Tạo lớp, ghi danh và quản lý sĩ số';

  return (
    <div className="flex min-h-screen">
      <aside className="fixed inset-y-0 left-0 z-30 flex w-64 flex-col bg-[var(--color-sidebar)] text-slate-300">
        <div className="flex items-center gap-3 border-b border-[var(--color-sidebar-border)] px-5 py-5">
          <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-blue-600 text-white shadow-lg shadow-blue-900/30">
            <FontAwesomeIcon icon={faGraduationCap} className="h-5 w-5" />
          </div>
          <div>
            <p className="text-sm font-semibold text-white">Student Admin</p>
            <p className="text-[11px] text-slate-500">Microservice</p>
          </div>
        </div>

        <nav className="flex-1 space-y-1 px-3 py-4">
          <p className="mb-2 px-3 text-[10px] font-semibold uppercase tracking-widest text-slate-500">Menu</p>
          {navItems.map(({ id, label, icon }) => (
            <button
              key={id}
              onClick={() => setTab(id)}
              className={`flex w-full items-center gap-3 rounded-lg px-3 py-2.5 text-sm font-medium transition ${
                tab === id
                  ? 'bg-blue-600 text-white shadow-md shadow-blue-900/20'
                  : 'text-slate-400 hover:bg-[var(--color-sidebar-hover)] hover:text-white'
              }`}
            >
              <FontAwesomeIcon icon={icon} className="h-4 w-4" />
              {label}
            </button>
          ))}
        </nav>

        <div className="border-t border-[var(--color-sidebar-border)] p-4">
          <p className="mb-3 text-[10px] font-semibold uppercase tracking-widest text-slate-500">Hệ thống</p>
          <div className="space-y-2 text-xs">
            <div className="flex items-center justify-between rounded-lg bg-slate-800/60 px-3 py-2">
              <span className="flex items-center gap-2 text-slate-400">
                <FontAwesomeIcon icon={faServer} className="h-3 w-3" /> Gateway
              </span>
              <span className="font-mono text-slate-300">:5000</span>
            </div>
            <div className="flex items-center justify-between rounded-lg bg-slate-800/60 px-3 py-2">
              <span className="flex items-center gap-2 text-slate-400">
                <FontAwesomeIcon icon={faWaveSquare} className="h-3 w-3" /> RabbitMQ
              </span>
              <span className="flex items-center gap-1.5 text-emerald-400">
                <span className="h-1.5 w-1.5 animate-pulse rounded-full bg-emerald-400" />
                Live
              </span>
            </div>
          </div>
        </div>
      </aside>

      <div className="flex min-h-screen flex-1 flex-col pl-64">
        <header className="sticky top-0 z-20 border-b border-slate-200 bg-white/95 px-8 py-4 backdrop-blur-sm">
          <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
            <div>
              <h1 className="text-xl font-bold text-slate-900">{pageTitle}</h1>
              <p className="mt-0.5 text-sm text-slate-500">{pageDesc}</p>
            </div>
            <div className="flex items-center gap-2">
              {tab === 'students' ? (
                <button onClick={openCreateStudent} className="admin-btn-primary">
                  <FontAwesomeIcon icon={faPlus} className="h-3.5 w-3.5" />
                  Thêm sinh viên
                </button>
              ) : (
                <button onClick={openCreateClass} className="admin-btn-primary">
                  <FontAwesomeIcon icon={faPlus} className="h-3.5 w-3.5" />
                  Thêm lớp học
                </button>
              )}
              <span className="inline-flex items-center gap-1.5 rounded-full bg-emerald-50 px-3 py-1 text-xs font-medium text-emerald-700 ring-1 ring-emerald-200/60">
                <span className="h-1.5 w-1.5 rounded-full bg-emerald-500" />
                Online
              </span>
            </div>
          </div>
        </header>

        <main className="flex-1 px-8 py-6">
          <div className="mb-6 grid grid-cols-2 gap-4 lg:grid-cols-4">
            {[
              { label: 'Tổng sinh viên', value: stLoading ? '—' : totalCount, icon: faUsers, color: 'text-blue-600', bg: 'bg-blue-50' },
              { label: 'Lớp học', value: clLoading ? '—' : classes.length, icon: faBook, color: 'text-violet-600', bg: 'bg-violet-50' },
              { label: 'Sự kiện', value: logsLoading ? '—' : logs.length, icon: faWaveSquare, color: 'text-amber-600', bg: 'bg-amber-50' },
              { label: 'Trang hiện tại', value: tab === 'students' ? `${page}/${totalPages || 1}` : '—', icon: faChartLine, color: 'text-slate-600', bg: 'bg-slate-100' },
            ].map(({ label, value, icon, color, bg }) => (
              <div key={label} className="admin-card flex items-center gap-4 p-4">
                <div className={`flex h-11 w-11 shrink-0 items-center justify-center rounded-lg ${bg}`}>
                  <FontAwesomeIcon icon={icon} className={`h-5 w-5 ${color}`} />
                </div>
                <div>
                  <p className="text-xs font-medium text-slate-500">{label}</p>
                  <p className="text-2xl font-bold text-slate-900">{value}</p>
                </div>
              </div>
            ))}
          </div>

          {tab === 'students' && (
            <>
              {stError && (
                <div className="mb-4 flex items-center gap-3 rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
                  <FontAwesomeIcon icon={faTriangleExclamation} />{stError}
                </div>
              )}
              <div className="admin-card">
                <div className="admin-card-header">
                  <h2 className="flex items-center gap-2 text-sm font-semibold text-slate-800">
                    <FontAwesomeIcon icon={faUsers} className="text-blue-600" />
                    Danh sách sinh viên
                  </h2>
                  {!stLoading && (
                    <span className="rounded-md bg-blue-50 px-2.5 py-1 text-xs font-semibold text-blue-700">
                      {totalCount} bản ghi
                    </span>
                  )}
                </div>
                <div className="admin-card-body pt-0">
                  <StudentList
                    students={students}
                    loading={stLoading}
                    page={page}
                    totalPages={totalPages}
                    onPageChange={setPage}
                    onEdit={openEditStudent}
                    onDelete={s => setConfirm({
                      title: 'Xóa sinh viên',
                      message: `Bạn có chắc muốn xóa sinh viên "${s.fullName}" (${s.studentCode})? Hành động này không thể hoàn tác.`,
                      confirmText: 'Xóa sinh viên',
                      onConfirm: async () => {
                        await deleteStudent(s.id);
                        refreshLogs();
                      },
                    })}
                  />
                </div>
              </div>
            </>
          )}

          {tab === 'classes' && (
            <>
              {clError && (
                <div className="mb-4 flex items-center gap-3 rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
                  <FontAwesomeIcon icon={faTriangleExclamation} />{clError}
                </div>
              )}
              <div className="admin-card">
                <div className="admin-card-header">
                  <h2 className="flex items-center gap-2 text-sm font-semibold text-slate-800">
                    <FontAwesomeIcon icon={faBook} className="text-violet-600" />
                    Danh sách lớp học
                  </h2>
                  {!clLoading && (
                    <span className="rounded-md bg-violet-50 px-2.5 py-1 text-xs font-semibold text-violet-700">
                      {classes.length} lớp
                    </span>
                  )}
                </div>
                <div className="admin-card-body pt-0">
                  <ClassList
                    classes={classes}
                    loading={clLoading}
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
                  />
                </div>
              </div>
            </>
          )}

          <section className="mt-6">
            <div className="admin-card">
              <div className="admin-card-header">
                <div>
                  <h2 className="flex items-center gap-2 text-sm font-semibold text-slate-800">
                    <FontAwesomeIcon icon={faWaveSquare} className="text-amber-500" />
                    Nhật ký sự kiện
                  </h2>
                  <p className="mt-0.5 text-xs text-slate-400">Sinh viên & Lớp học qua RabbitMQ</p>
                </div>
                <button onClick={refetchLogs} className="admin-btn-secondary py-2">
                  <FontAwesomeIcon icon={faRotateRight} className="h-3.5 w-3.5" />
                  Làm mới
                </button>
              </div>
              <div className="admin-card-body pt-0">
                <AuditLogList logs={logs} loading={logsLoading} />
              </div>
            </div>
          </section>
        </main>

        <footer className="border-t border-slate-200 bg-white px-8 py-3 text-center text-xs text-slate-400">
          Student · Class · Notification Microservices · ASP.NET 10
        </footer>
      </div>

      {/* Student form modal */}
      <Modal
        open={studentModalOpen}
        onClose={closeStudentModal}
        title={editingStudent ? 'Cập nhật sinh viên' : 'Thêm sinh viên mới'}
        description={editingStudent ? `Chỉnh sửa hồ sơ ${editingStudent.fullName}` : 'Điền thông tin để tạo hồ sơ sinh viên mới'}
        size="lg"
      >
        <StudentForm
          student={editingStudent}
          classes={classes}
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
        description="Quản lý danh sách sinh viên và ghi danh"
        size="xl"
      >
        <ClassDetailPanel
          detail={classDetail}
          loading={detailLoading}
          allStudents={pickerStudents}
          onEnroll={handleEnroll}
          onUnenrollRequest={(studentId, fullName) => setConfirm({
            title: 'Hủy ghi danh',
            message: `Xóa "${fullName}" khỏi lớp "${selectedClassName}"? Sinh viên vẫn tồn tại trong hệ thống.`,
            confirmText: 'Hủy ghi danh',
            onConfirm: async () => handleUnenroll(studentId),
          })}
        />
      </Modal>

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
