import { useEffect, useMemo, useState } from 'react';
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import {
  faBriefcase,
  faLink,
  faPenToSquare,
  faPlus,
  faSpinner,
  faTrash,
  faUserGraduate,
  faUserShield,
} from '@fortawesome/free-solid-svg-icons';
import { usePagedList } from '../hooks/usePagedList';
import { authApi } from '../services/authApi';
import { positionsApi, type Position } from '../services/positionsApi';
import { rolesApi, type Role } from '../services/rolesApi';
import { studentApi } from '../services/studentApi';
import type { AuthUser, CreateUserRequest, UserRole, UserStatus } from '../types/auth';
import { ROLE_LABELS, ROLE_POSITION_DEFAULTS, STATUS_LABELS } from '../types/auth';
import type { Student } from '../types/student';
import type { ExportFormat } from '../types/paging';
import { ConfirmDialog } from './ui/ConfirmDialog';
import { DataToolbar } from './ui/DataToolbar';
import { ImportModal } from './ui/ImportModal';
import { Modal } from './ui/Modal';
import { Pagination } from './ui/Pagination';

type FormState = {
  username: string;
  email: string;
  password: string;
  fullName: string;
  role: string;
  studentId: number | null;
  status: UserStatus;
  isLocked: boolean;
  newPassword: string;
  positionIds: string[];
  autoAssignPositions: boolean;
};

const emptyForm = (defaultRole = 'Student'): FormState => ({
  username: '',
  email: '',
  password: '',
  fullName: '',
  role: defaultRole,
  studentId: null,
  status: 1,
  isLocked: false,
  newPassword: '',
  positionIds: [],
  autoAssignPositions: true,
});

function roleLabel(name: string) {
  return ROLE_LABELS[name as UserRole] ?? name;
}

function defaultPositionIdsForRole(role: string, catalog: Position[]): string[] {
  const codes = ROLE_POSITION_DEFAULTS[role as UserRole] ?? [];
  if (codes.length === 0) return [];
  const set = new Set(codes.map(c => c.toUpperCase()));
  return catalog.filter(p => set.has(p.code.toUpperCase())).map(p => p.id);
}

export function UserManagement() {
  const {
    items: users, page, q, totalPages, totalCount, loading, error, setPage, setSearch, setError, reload,
  } = usePagedList(authApi.getPaged);
  const [roles, setRoles] = useState<Role[]>([]);
  const [positions, setPositions] = useState<Position[]>([]);
  const [students, setStudents] = useState<Student[]>([]);
  const [modalOpen, setModalOpen] = useState(false);
  const [importOpen, setImportOpen] = useState(false);
  const [editing, setEditing] = useState<AuthUser | null>(null);
  const [form, setForm] = useState<FormState>(emptyForm());
  const [saving, setSaving] = useState(false);
  const [deleteTarget, setDeleteTarget] = useState<AuthUser | null>(null);

  useEffect(() => {
    void (async () => {
      try {
        const [roleList, studentList, positionList] = await Promise.all([
          rolesApi.getAll(),
          studentApi.getMany(200),
          positionsApi.getAll(),
        ]);
        setRoles(roleList.filter(r => r.isActive));
        setStudents(studentList);
        setPositions(positionList);
      } catch {
        setRoles([]);
        setStudents([]);
        setPositions([]);
      }
    })();
  }, []);

  const load = reload;

  const linkedByOthers = useMemo(() => {
    const set = new Set<number>();
    for (const u of users) {
      if (u.studentId && u.id !== editing?.id) set.add(u.studentId);
    }
    return set;
  }, [users, editing?.id]);

  const availableStudents = useMemo(
    () => students.filter(s => !linkedByOthers.has(s.id) || s.id === form.studentId),
    [students, linkedByOthers, form.studentId],
  );

  const openCreate = () => {
    const role = roles.find(r => r.name === 'Student')?.name ?? 'Student';
    setEditing(null);
    setForm({
      ...emptyForm(role),
      positionIds: defaultPositionIdsForRole(role, positions),
      autoAssignPositions: true,
    });
    setModalOpen(true);
  };

  const openEdit = (user: AuthUser) => {
    setEditing(user);
    setForm({
      username: user.username,
      email: user.email,
      password: '',
      fullName: user.fullName,
      role: user.role,
      studentId: user.studentId ?? null,
      status: user.status ?? (user.isActive ? 1 : 0),
      isLocked: user.isLocked ?? false,
      newPassword: '',
      positionIds: user.positionIds?.length
        ? [...user.positionIds]
        : (user.positions?.map(p => p.id) ?? []),
      autoAssignPositions: true,
    });
    setModalOpen(true);
  };

  const handleRoleChange = (role: string) => {
    setForm(f => {
      const next = {
        ...f,
        role,
        studentId: role === 'Student' ? f.studentId : null,
      };
      if (f.autoAssignPositions) {
        const defaults = defaultPositionIdsForRole(role, positions);
        const merged = new Set([...f.positionIds, ...defaults]);
        next.positionIds = [...merged];
      }
      return next;
    });
  };

  const togglePosition = (id: string) => {
    setForm(f => ({
      ...f,
      positionIds: f.positionIds.includes(id)
        ? f.positionIds.filter(x => x !== id)
        : [...f.positionIds, id],
    }));
  };

  const handleStudentSelect = (studentId: number | null) => {
    const student = students.find(s => s.id === studentId);
    setForm(f => ({
      ...f,
      studentId,
      fullName: student?.fullName ?? f.fullName,
      email: student?.email ?? f.email,
    }));
  };

  const handleSave = async () => {
    setSaving(true);
    setError(null);
    try {
      if (editing) {
        await authApi.updateUser(editing.id, {
          email: form.email,
          fullName: form.fullName,
          role: form.role as UserRole,
          status: form.status,
          isLocked: form.isLocked,
          newPassword: form.newPassword || undefined,
          studentId: form.role === 'Student' ? form.studentId : null,
          positionIds: form.positionIds,
          autoAssignPositions: form.autoAssignPositions,
        });
      } else {
        const payload: CreateUserRequest = {
          username: form.username,
          email: form.email,
          password: form.password,
          fullName: form.fullName,
          role: form.role as UserRole,
          studentId: form.role === 'Student' ? form.studentId : null,
          positionIds: form.positionIds,
          autoAssignPositions: form.autoAssignPositions,
        };
        await authApi.createUser(payload);
      }
      setModalOpen(false);
      await load();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Lưu thất bại');
    } finally {
      setSaving(false);
    }
  };

  const handleDelete = async () => {
    if (!deleteTarget) return;
    await authApi.deleteUser(deleteTarget.id);
    setDeleteTarget(null);
    await load();
  };

  const isStudentRole = form.role === 'Student';

  return (
    <div>
      {error && !modalOpen && (
        <div className="alert-error mb-4">{error}</div>
      )}

      <div className="admin-card">
        <div className="admin-card-body">
          <DataToolbar
            title="Quản lý tài khoản"
            description="Gắn Role + nhiều chức vụ — quyền = Role ∪ chức vụ"
            search={q}
            onSearchChange={setSearch}
            searchPlaceholder="Tìm theo tên, email, username..."
            onImport={() => setImportOpen(true)}
            onExport={(format: ExportFormat) => void authApi.exportFile(format, q || undefined)}
            onDownloadTemplate={(format: ExportFormat) => void authApi.downloadTemplate(format)}
            primaryAction={(
              <button type="button" onClick={openCreate} className="admin-btn-primary">
                <FontAwesomeIcon icon={faPlus} className="h-3.5 w-3.5" />
                Thêm tài khoản
              </button>
            )}
          />
          {loading ? (
            <div className="flex justify-center py-16 text-slate-400">
              <FontAwesomeIcon icon={faSpinner} spin className="h-8 w-8" />
            </div>
          ) : (
            <>
            <div className="overflow-x-auto rounded-xl border border-slate-100">
              <table className="admin-table w-full min-w-[860px]">
                <thead>
                  <tr>
                    {['Tài khoản', 'Email', 'Vai trò', 'Chức vụ', 'Học viên gắn', 'Trạng thái', 'Khóa', ''].map(h => (
                      <th key={h}>{h}</th>
                    ))}
                  </tr>
                </thead>
                <tbody>
                  {users.map(u => (
                    <tr key={u.id}>
                      <td>
                        <p className="font-semibold text-slate-800">{u.fullName}</p>
                        <p className="text-xs text-slate-400">@{u.username}</p>
                      </td>
                      <td className="text-sm text-slate-600">{u.email}</td>
                      <td>
                        <span className="badge badge--info">{roleLabel(u.role)}</span>
                      </td>
                      <td>
                        {u.positions && u.positions.length > 0 ? (
                          <div className="flex flex-wrap gap-1">
                            {u.positions.map(p => (
                              <span
                                key={p.id}
                                className={`inline-flex items-center rounded-md px-1.5 py-0.5 text-[11px] font-medium ${
                                  p.isManagement
                                    ? 'bg-teal-50 text-teal-700'
                                    : 'bg-slate-100 text-slate-600'
                                }`}
                                title={p.code}
                              >
                                {p.name}
                              </span>
                            ))}
                          </div>
                        ) : (
                          <span className="text-xs text-slate-300">—</span>
                        )}
                      </td>
                      <td>
                        {u.studentId ? (
                          <span className="inline-flex items-center gap-1.5 text-xs text-slate-600">
                            <FontAwesomeIcon icon={faLink} className="text-indigo-400" />
                            <span className="font-mono text-indigo-600">{u.studentCode}</span>
                            <span className="text-slate-400">· {u.studentName}</span>
                          </span>
                        ) : u.role === 'Student' ? (
                          <span className="text-xs text-amber-600">Chưa gắn</span>
                        ) : (
                          <span className="text-xs text-slate-300">—</span>
                        )}
                      </td>
                      <td>
                        <span className={`text-xs font-semibold ${(u.status ?? 1) === 1 ? 'text-emerald-600' : 'text-slate-400'}`}>
                          {STATUS_LABELS[(u.status ?? 1) as UserStatus]}
                        </span>
                      </td>
                      <td>
                        <span className={`text-xs font-semibold ${u.isLocked ? 'text-red-600' : 'text-slate-400'}`}>
                          {u.isLocked ? `Có (${u.failedLoginCount ?? 0})` : 'Không'}
                        </span>
                      </td>
                      <td className="text-right">
                        <button onClick={() => openEdit(u)} className="admin-btn-icon mr-1" title="Sửa">
                          <FontAwesomeIcon icon={faPenToSquare} />
                        </button>
                        <button onClick={() => setDeleteTarget(u)} className="admin-btn-icon text-red-500" title="Xóa">
                          <FontAwesomeIcon icon={faTrash} />
                        </button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <Pagination page={page} totalPages={totalPages} totalCount={totalCount} onPageChange={setPage} />
            </>
          )}
        </div>
      </div>

      <ImportModal
        open={importOpen}
        onClose={() => setImportOpen(false)}
        title="Import tài khoản"
        onUpload={async file => {
          const result = await authApi.importFile(file);
          await reload();
          return result;
        }}
      />

      <Modal
        open={modalOpen}
        onClose={() => setModalOpen(false)}
        title={editing ? 'Cập nhật tài khoản' : 'Thêm tài khoản mới'}
        size="lg"
      >
        <div className="space-y-4">
          {error && modalOpen && <div className="alert-error">{error}</div>}

          {!editing && (
            <div>
              <label className="admin-label">Tên đăng nhập</label>
              <input className="admin-input" value={form.username} onChange={e => setForm(f => ({ ...f, username: e.target.value }))} />
            </div>
          )}
          <div>
            <label className="admin-label">Vai trò (Role hệ thống)</label>
            <select className="admin-input" value={form.role} onChange={e => handleRoleChange(e.target.value)}>
              {roles.map(r => <option key={r.id} value={r.name}>{roleLabel(r.name)}</option>)}
            </select>
          </div>

          <div className="rounded-xl border border-teal-100 bg-teal-50/40 p-4">
            <div className="mb-2 flex flex-wrap items-center justify-between gap-2">
              <label className="admin-label mb-0 flex items-center gap-2">
                <FontAwesomeIcon icon={faBriefcase} className="text-teal-600" />
                Chức vụ (có thể chọn nhiều)
              </label>
              <label className="flex items-center gap-2 text-xs text-slate-600">
                <input
                  type="checkbox"
                  checked={form.autoAssignPositions}
                  onChange={e => {
                    const checked = e.target.checked;
                    setForm(f => {
                      const next = { ...f, autoAssignPositions: checked };
                      if (checked) {
                        const defaults = defaultPositionIdsForRole(f.role, positions);
                        next.positionIds = [...new Set([...f.positionIds, ...defaults])];
                      }
                      return next;
                    });
                  }}
                />
                Tự động gán chức vụ theo Role
              </label>
            </div>
            <p className="mb-3 text-xs text-slate-500">
              Ví dụ: Role Giáo viên + chức vụ Giám đốc + Giảng viên → kiêm nhiều nhiệm vụ; quyền hạn = quyền Role ∪ quyền từng chức vụ.
            </p>
            <div className="grid gap-2 sm:grid-cols-2">
              {positions.length === 0 ? (
                <p className="text-xs text-amber-600 sm:col-span-2">Chưa có chức vụ — seed PositionsService trước.</p>
              ) : (
                positions.map(p => (
                  <label
                    key={p.id}
                    className={`flex cursor-pointer items-start gap-2 rounded-lg border px-3 py-2 text-sm transition ${
                      form.positionIds.includes(p.id)
                        ? 'border-teal-300 bg-white shadow-sm'
                        : 'border-slate-200 bg-white/70 hover:border-teal-200'
                    }`}
                  >
                    <input
                      type="checkbox"
                      className="mt-0.5"
                      checked={form.positionIds.includes(p.id)}
                      onChange={() => togglePosition(p.id)}
                    />
                    <span>
                      <span className="font-medium text-slate-800">{p.name}</span>
                      <span className="ml-1 font-mono text-[11px] text-slate-400">{p.code}</span>
                      {p.isManagement && (
                        <span className="ml-1 text-[10px] font-semibold uppercase text-teal-600">QL</span>
                      )}
                    </span>
                  </label>
                ))
              )}
            </div>
          </div>

          {isStudentRole && (
            <div className="rounded-xl border border-indigo-100 bg-indigo-50/50 p-4">
              <label className="admin-label flex items-center gap-2">
                <FontAwesomeIcon icon={faUserGraduate} className="text-indigo-500" />
                Gắn với hồ sơ học viên
              </label>
              <select
                className="admin-input mt-1 bg-white"
                value={form.studentId ?? ''}
                onChange={e => handleStudentSelect(e.target.value ? Number(e.target.value) : null)}
              >
                <option value="">— Chọn học viên —</option>
                {availableStudents.map(s => (
                  <option key={s.id} value={s.id}>
                    {s.studentCode} · {s.fullName} ({s.email})
                  </option>
                ))}
              </select>
              <p className="mt-2 text-xs text-slate-500">
                Chọn học viên để tài khoản đăng nhập truy cập đúng hồ sơ. Mỗi học viên chỉ gắn một tài khoản.
              </p>
            </div>
          )}

          <div>
            <label className="admin-label">Họ tên</label>
            <input className="admin-input" value={form.fullName} onChange={e => setForm(f => ({ ...f, fullName: e.target.value }))} />
          </div>
          <div>
            <label className="admin-label">Email</label>
            <input type="email" className="admin-input" value={form.email} onChange={e => setForm(f => ({ ...f, email: e.target.value }))} />
          </div>

          {editing ? (
            <>
              <div>
                <label className="admin-label">Trạng thái (Status)</label>
                <select
                  className="admin-input"
                  value={form.status}
                  onChange={e => setForm(f => ({ ...f, status: Number(e.target.value) as UserStatus }))}
                >
                  <option value={1}>Hoạt động</option>
                  <option value={0}>Vô hiệu</option>
                </select>
              </div>
              <label className="flex items-center gap-2 text-sm text-slate-600">
                <input
                  type="checkbox"
                  checked={form.isLocked}
                  onChange={e => setForm(f => ({ ...f, isLocked: e.target.checked }))}
                />
                Khóa tài khoản (IsLocked) — bỏ chọn để mở khóa và reset số lần đăng nhập sai
              </label>
              <div>
                <label className="admin-label">Mật khẩu mới (để trống nếu không đổi)</label>
                <input type="password" className="admin-input" value={form.newPassword} onChange={e => setForm(f => ({ ...f, newPassword: e.target.value }))} />
              </div>
            </>
          ) : (
            <div>
              <label className="admin-label">Mật khẩu</label>
              <input type="password" className="admin-input" value={form.password} onChange={e => setForm(f => ({ ...f, password: e.target.value }))} />
            </div>
          )}
          <div className="flex justify-end gap-2 pt-2">
            <button onClick={() => setModalOpen(false)} className="admin-btn-secondary">Hủy</button>
            <button onClick={() => void handleSave()} disabled={saving} className="admin-btn-primary">
              {saving ? 'Đang lưu...' : 'Lưu'}
            </button>
          </div>
        </div>
      </Modal>

      <ConfirmDialog
        open={deleteTarget !== null}
        onClose={() => setDeleteTarget(null)}
        onConfirm={handleDelete}
        title="Xóa tài khoản"
        message={`Xóa tài khoản "${deleteTarget?.fullName}" (@${deleteTarget?.username})?`}
        confirmText="Xóa"
        variant="danger"
      />
    </div>
  );
}
