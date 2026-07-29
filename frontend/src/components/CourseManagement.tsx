import { useEffect, useMemo, useState } from 'react';
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import {
  faCertificate,
  faGraduationCap,
  faPenToSquare,
  faPlus,
  faSpinner,
  faTrash,
} from '@fortawesome/free-solid-svg-icons';
import { usePagedList } from '../hooks/usePagedList';
import {
  COURSE_STATUSES,
  COURSE_TYPES,
  coursesApi,
  type Course,
  type CreateCourseRequest,
} from '../services/coursesApi';
import { userProfilesApi } from '../services/userProfilesApi';
import type { ExportFormat } from '../types/paging';
import type { UserProfile } from '../types/userProfile';
import { ConfirmDialog } from './ui/ConfirmDialog';
import { DataToolbar } from './ui/DataToolbar';
import { ImportModal } from './ui/ImportModal';
import { Modal } from './ui/Modal';
import { Pagination } from './ui/Pagination';

type FormState = {
  staffId: string;
  courseName: string;
  courseType: number;
  trainingProvider: string;
  startDate: string;
  endDate: string;
  durationHours: string;
  location: string;
  cost: string;
  fundingSource: string;
  result: string;
  status: number;
  certificateIssued: boolean;
  note: string;
};

const todayIso = () => new Date().toISOString().slice(0, 10);

const emptyForm = (): FormState => ({
  staffId: '',
  courseName: '',
  courseType: 1,
  trainingProvider: '',
  startDate: todayIso(),
  endDate: '',
  durationHours: '',
  location: '',
  cost: '',
  fundingSource: '',
  result: '',
  status: 1,
  certificateIssued: false,
  note: '',
});

function statusBadgeClass(status: number) {
  switch (status) {
    case 3: return 'bg-emerald-100 text-emerald-800';
    case 2: return 'bg-indigo-100 text-indigo-700';
    case 4: return 'bg-red-100 text-red-700';
    default: return 'bg-slate-100 text-slate-600';
  }
}

const currencyFormatter = new Intl.NumberFormat('vi-VN');

export function CourseManagement() {
  const [typeFilter, setTypeFilter] = useState<number | 'all'>('all');
  const [statusFilter, setStatusFilter] = useState<number | 'all'>('all');
  const listFilters = useMemo(() => {
    const filters: { courseType?: number; status?: number } = {};
    if (typeFilter !== 'all') filters.courseType = typeFilter;
    if (statusFilter !== 'all') filters.status = statusFilter;
    return Object.keys(filters).length ? filters : undefined;
  }, [typeFilter, statusFilter]);

  const {
    items, page, q, totalPages, totalCount, loading, error, setPage, setSearch, setError, reload,
  } = usePagedList(coursesApi.getPaged, 20, listFilters);

  const [profiles, setProfiles] = useState<UserProfile[]>([]);
  const [modalOpen, setModalOpen] = useState(false);
  const [importOpen, setImportOpen] = useState(false);
  const [editing, setEditing] = useState<Course | null>(null);
  const [form, setForm] = useState<FormState>(emptyForm());
  const [saving, setSaving] = useState(false);
  const [deleteTarget, setDeleteTarget] = useState<Course | null>(null);

  useEffect(() => {
    void userProfilesApi.getAll().then(setProfiles).catch(() => setProfiles([]));
  }, []);

  const load = reload;

  const openCreate = () => {
    setEditing(null);
    const base = emptyForm();
    if (profiles[0]) base.staffId = profiles[0].userId;
    setForm(base);
    setModalOpen(true);
  };

  const openEdit = (item: Course) => {
    setEditing(item);
    setForm({
      staffId: item.staffId,
      courseName: item.courseName,
      courseType: item.courseType,
      trainingProvider: item.trainingProvider ?? '',
      startDate: item.startDate.slice(0, 10),
      endDate: item.endDate?.slice(0, 10) ?? '',
      durationHours: item.durationHours != null ? String(item.durationHours) : '',
      location: item.location ?? '',
      cost: item.cost != null ? String(item.cost) : '',
      fundingSource: item.fundingSource ?? '',
      result: item.result ?? '',
      status: item.status,
      certificateIssued: item.certificateIssued,
      note: item.note ?? '',
    });
    setModalOpen(true);
  };

  const toPayload = (): CreateCourseRequest => ({
    staffId: form.staffId,
    courseName: form.courseName,
    courseType: form.courseType,
    trainingProvider: form.trainingProvider || null,
    startDate: form.startDate,
    endDate: form.endDate || null,
    durationHours: form.durationHours ? Number(form.durationHours) : null,
    location: form.location || null,
    cost: form.cost ? Number(form.cost) : null,
    fundingSource: form.fundingSource || null,
    result: form.result || null,
    status: form.status,
    certificateIssued: form.certificateIssued,
    note: form.note || null,
  });

  const handleSave = async () => {
    setSaving(true);
    setError(null);
    try {
      const payload = toPayload();
      if (editing) await coursesApi.update(editing.id, payload);
      else await coursesApi.create(payload);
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
    await coursesApi.delete(deleteTarget.id);
    setDeleteTarget(null);
    await load();
  };

  const filterControls = (
    <>
      <select
        className="admin-input w-auto min-w-[170px]"
        value={typeFilter === 'all' ? 'all' : String(typeFilter)}
        onChange={e => {
          setTypeFilter(e.target.value === 'all' ? 'all' : Number(e.target.value));
          setPage(1);
        }}
      >
        <option value="all">Tất cả loại</option>
        {COURSE_TYPES.map(t => (
          <option key={t.value} value={t.value}>{t.label}</option>
        ))}
      </select>
      <select
        className="admin-input w-auto min-w-[150px]"
        value={statusFilter === 'all' ? 'all' : String(statusFilter)}
        onChange={e => {
          setStatusFilter(e.target.value === 'all' ? 'all' : Number(e.target.value));
          setPage(1);
        }}
      >
        <option value="all">Tất cả trạng thái</option>
        {COURSE_STATUSES.map(s => (
          <option key={s.value} value={s.value}>{s.label}</option>
        ))}
      </select>
    </>
  );

  return (
    <div>
      {profiles.length === 0 && !loading && (
        <div className="mb-4 rounded-lg border border-amber-200 bg-amber-50 px-4 py-3 text-sm text-amber-800">
          Chưa có hồ sơ nhân sự. Tạo hồ sơ trước khi thêm khoá học.
        </div>
      )}

      {error && !modalOpen && (
        <div className="mb-4 rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
          {error}
        </div>
      )}

      <div className="admin-card">
        <div className="admin-card-body">
          <DataToolbar
            title="Quản lý khoá học"
            description="Khoá đào tạo · bồi dưỡng — gắn StaffId với hồ sơ nhân sự"
            search={q}
            onSearchChange={setSearch}
            searchPlaceholder="Tìm theo tên khoá học, đơn vị đào tạo..."
            filters={filterControls}
            onImport={() => setImportOpen(true)}
            onExport={(format: ExportFormat) => void coursesApi.exportFile(format, q || undefined, listFilters)}
            onDownloadTemplate={(format: ExportFormat) => void coursesApi.downloadTemplate(format)}
            primaryAction={(
              <button type="button" onClick={openCreate} className="admin-btn-primary" disabled={profiles.length === 0}>
                <FontAwesomeIcon icon={faPlus} className="h-3.5 w-3.5" />
                Thêm khoá học
              </button>
            )}
          />
          {loading ? (
            <div className="flex justify-center py-16 text-slate-400">
              <FontAwesomeIcon icon={faSpinner} spin className="h-8 w-8" />
            </div>
          ) : (
            <>
            <div className="overflow-x-auto rounded-lg border border-slate-200">
              <table className="admin-table w-full min-w-[1050px]">
                <thead>
                  <tr>
                    {['Tên khoá học', 'Nhân viên', 'Loại', 'Đơn vị đào tạo', 'Thời gian', 'Kết quả', 'Trạng thái', ''].map(h => (
                      <th key={h || 'actions'}>{h}</th>
                    ))}
                  </tr>
                </thead>
                <tbody>
                  {items.map(item => (
                    <tr
                      key={item.id}
                      className="cursor-pointer transition hover:bg-indigo-50/50"
                      onClick={() => openEdit(item)}
                    >
                      <td className="max-w-[220px] truncate text-sm font-medium text-slate-800">
                        <FontAwesomeIcon icon={faGraduationCap} className="mr-1.5 text-indigo-400" />
                        {item.courseName}
                        {item.certificateIssued && (
                          <FontAwesomeIcon
                            icon={faCertificate}
                            className="ml-1.5 text-amber-400"
                            title="Có cấp chứng chỉ"
                          />
                        )}
                      </td>
                      <td className="text-sm text-slate-700">{item.staffFullName || '—'}</td>
                      <td className="text-sm font-medium text-slate-700">{item.courseTypeLabel}</td>
                      <td className="max-w-[160px] truncate text-sm text-slate-600">{item.trainingProvider || '—'}</td>
                      <td className="whitespace-nowrap text-xs text-slate-600">
                        {item.startDate.slice(0, 10)}
                        {' → '}
                        {item.endDate?.slice(0, 10) ?? '…'}
                        {item.durationHours != null && (
                          <span className="ml-1 text-slate-400">({item.durationHours}h)</span>
                        )}
                      </td>
                      <td className="text-sm text-slate-600">{item.result || '—'}</td>
                      <td>
                        <span className={`inline-flex rounded-md px-2 py-0.5 text-xs font-medium ${statusBadgeClass(item.status)}`}>
                          {item.statusLabel}
                        </span>
                      </td>
                      <td className="text-right" onClick={e => e.stopPropagation()}>
                        <button onClick={() => openEdit(item)} className="admin-btn-icon mr-1" title="Sửa">
                          <FontAwesomeIcon icon={faPenToSquare} />
                        </button>
                        <button
                          onClick={() => setDeleteTarget(item)}
                          className="admin-btn-icon text-red-500"
                          title="Xóa"
                        >
                          <FontAwesomeIcon icon={faTrash} />
                        </button>
                      </td>
                    </tr>
                  ))}
                  {items.length === 0 && (
                    <tr>
                      <td colSpan={8} className="py-10 text-center text-sm text-slate-400">
                        Chưa có khoá học nào
                      </td>
                    </tr>
                  )}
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
        title="Import khoá học"
        onUpload={async file => {
          const result = await coursesApi.importFile(file);
          await reload();
          return result;
        }}
      />

      <Modal
        open={modalOpen}
        onClose={() => setModalOpen(false)}
        title={editing ? 'Cập nhật khoá học' : 'Thêm khoá học'}
        description="Thông tin khoá đào tạo / bồi dưỡng của nhân viên"
        size="lg"
      >
        <div className="space-y-4">
          {error && modalOpen && (
            <div className="rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
              {error}
            </div>
          )}

          <div className="grid gap-3 sm:grid-cols-2">
            <div>
              <label className="admin-label">Nhân viên</label>
              <select
                className="admin-input"
                value={form.staffId}
                onChange={e => setForm(f => ({ ...f, staffId: e.target.value }))}
              >
                <option value="">— Chọn nhân viên —</option>
                {profiles.map(p => (
                  <option key={p.userId} value={p.userId}>
                    {p.fullName} (@{p.username ?? '—'})
                  </option>
                ))}
              </select>
            </div>
            <div>
              <label className="admin-label">Loại khoá học</label>
              <select
                className="admin-input"
                value={form.courseType}
                onChange={e => setForm(f => ({ ...f, courseType: Number(e.target.value) }))}
              >
                {COURSE_TYPES.map(t => (
                  <option key={t.value} value={t.value}>{t.label}</option>
                ))}
              </select>
            </div>
            <div className="sm:col-span-2">
              <label className="admin-label">Tên khoá học</label>
              <input
                className="admin-input"
                value={form.courseName}
                onChange={e => setForm(f => ({ ...f, courseName: e.target.value }))}
                placeholder="Bồi dưỡng nghiệp vụ sư phạm"
                maxLength={200}
              />
            </div>
            <div className="sm:col-span-2">
              <label className="admin-label">Đơn vị đào tạo</label>
              <input
                className="admin-input"
                value={form.trainingProvider}
                onChange={e => setForm(f => ({ ...f, trainingProvider: e.target.value }))}
                placeholder="Trường ĐH Sư phạm Hà Nội"
                maxLength={200}
              />
            </div>
            <div>
              <label className="admin-label">Ngày bắt đầu</label>
              <input
                type="date"
                className="admin-input"
                value={form.startDate}
                onChange={e => setForm(f => ({ ...f, startDate: e.target.value }))}
              />
            </div>
            <div>
              <label className="admin-label">Ngày kết thúc</label>
              <input
                type="date"
                className="admin-input"
                value={form.endDate}
                onChange={e => setForm(f => ({ ...f, endDate: e.target.value }))}
              />
            </div>
            <div>
              <label className="admin-label">Thời lượng (giờ)</label>
              <input
                type="number"
                min={0}
                className="admin-input"
                value={form.durationHours}
                onChange={e => setForm(f => ({ ...f, durationHours: e.target.value }))}
                placeholder="120"
              />
            </div>
            <div>
              <label className="admin-label">Địa điểm</label>
              <input
                className="admin-input"
                value={form.location}
                onChange={e => setForm(f => ({ ...f, location: e.target.value }))}
                placeholder="Hà Nội"
                maxLength={200}
              />
            </div>
            <div>
              <label className="admin-label">Chi phí (VND)</label>
              <input
                type="number"
                min={0}
                className="admin-input"
                value={form.cost}
                onChange={e => setForm(f => ({ ...f, cost: e.target.value }))}
                placeholder="5000000"
              />
              {form.cost && (
                <p className="mt-1 text-xs text-slate-400">
                  {currencyFormatter.format(Number(form.cost))} đ
                </p>
              )}
            </div>
            <div>
              <label className="admin-label">Nguồn kinh phí</label>
              <input
                className="admin-input"
                value={form.fundingSource}
                onChange={e => setForm(f => ({ ...f, fundingSource: e.target.value }))}
                placeholder="Cơ quan / Tự túc / Học bổng"
                maxLength={150}
              />
            </div>
            <div>
              <label className="admin-label">Trạng thái</label>
              <select
                className="admin-input"
                value={form.status}
                onChange={e => setForm(f => ({ ...f, status: Number(e.target.value) }))}
              >
                {COURSE_STATUSES.map(s => (
                  <option key={s.value} value={s.value}>{s.label}</option>
                ))}
              </select>
            </div>
            <div>
              <label className="admin-label">Kết quả</label>
              <input
                className="admin-input"
                value={form.result}
                onChange={e => setForm(f => ({ ...f, result: e.target.value }))}
                placeholder="Giỏi / Khá / Đạt"
                maxLength={100}
              />
            </div>
            <div className="flex items-end">
              <label className="inline-flex cursor-pointer items-center gap-2 text-sm text-slate-700">
                <input
                  type="checkbox"
                  className="h-4 w-4 rounded border-slate-300"
                  checked={form.certificateIssued}
                  onChange={e => setForm(f => ({ ...f, certificateIssued: e.target.checked }))}
                />
                Có cấp chứng chỉ / chứng nhận
              </label>
            </div>
            <div className="sm:col-span-2">
              <label className="admin-label">Ghi chú</label>
              <textarea
                className="admin-input"
                rows={2}
                value={form.note}
                onChange={e => setForm(f => ({ ...f, note: e.target.value }))}
                maxLength={500}
              />
            </div>
          </div>

          <div className="flex justify-end gap-2 pt-2">
            <button onClick={() => setModalOpen(false)} className="admin-btn-secondary">Hủy</button>
            <button
              onClick={() => void handleSave()}
              disabled={saving || !form.staffId || !form.courseName || !form.startDate}
              className="admin-btn-primary"
            >
              {saving ? 'Đang lưu...' : 'Lưu'}
            </button>
          </div>
        </div>
      </Modal>

      <ConfirmDialog
        open={deleteTarget !== null}
        onClose={() => setDeleteTarget(null)}
        onConfirm={handleDelete}
        title="Xóa khoá học"
        message={`Xóa khoá học "${deleteTarget?.courseName}"?`}
        confirmText="Xóa"
        variant="danger"
      />
    </div>
  );
}
