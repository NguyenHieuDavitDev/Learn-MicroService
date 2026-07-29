import { useEffect, useMemo, useState } from 'react';
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import {
  faBriefcase,
  faPenToSquare,
  faPlus,
  faSpinner,
  faTrash,
} from '@fortawesome/free-solid-svg-icons';
import { usePagedList } from '../hooks/usePagedList';
import {
  experiencesApi,
  type CreateExperienceRequest,
  type Experience,
} from '../services/experiencesApi';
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
  workplace: string;
  position: string;
  icuExperienceYears: string;
  startDate: string;
  endDate: string;
  isCurrent: boolean;
  description: string;
};

const todayIso = () => new Date().toISOString().slice(0, 10);

const emptyForm = (): FormState => ({
  staffId: '',
  workplace: '',
  position: '',
  icuExperienceYears: '0',
  startDate: todayIso(),
  endDate: '',
  isCurrent: false,
  description: '',
});

function formatDuration(months?: number | null) {
  if (months == null) return '—';
  const y = Math.floor(months / 12);
  const m = months % 12;
  if (y === 0) return `${m} tháng`;
  if (m === 0) return `${y} năm`;
  return `${y} năm ${m} tháng`;
}

export function ExperienceManagement() {
  const [currentOnly, setCurrentOnly] = useState(false);
  const listFilters = useMemo(
    () => (currentOnly ? { currentOnly: true } : undefined),
    [currentOnly],
  );

  const {
    items, page, q, totalPages, totalCount, loading, error, setPage, setSearch, setError, reload,
  } = usePagedList(experiencesApi.getPaged, 20, listFilters);

  const [profiles, setProfiles] = useState<UserProfile[]>([]);
  const [modalOpen, setModalOpen] = useState(false);
  const [importOpen, setImportOpen] = useState(false);
  const [editing, setEditing] = useState<Experience | null>(null);
  const [form, setForm] = useState<FormState>(emptyForm());
  const [saving, setSaving] = useState(false);
  const [deleteTarget, setDeleteTarget] = useState<Experience | null>(null);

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

  const openEdit = (item: Experience) => {
    setEditing(item);
    setForm({
      staffId: item.staffId,
      workplace: item.workplace,
      position: item.position,
      icuExperienceYears: String(item.icuExperienceYears),
      startDate: item.startDate.slice(0, 10),
      endDate: item.endDate?.slice(0, 10) ?? '',
      isCurrent: item.isCurrent,
      description: item.description ?? '',
    });
    setModalOpen(true);
  };

  const toPayload = (): CreateExperienceRequest => ({
    staffId: form.staffId,
    workplace: form.workplace,
    position: form.position,
    icuExperienceYears: Number(form.icuExperienceYears) || 0,
    startDate: form.startDate,
    endDate: form.isCurrent ? null : (form.endDate || null),
    description: form.description,
  });

  const handleSave = async () => {
    setSaving(true);
    setError(null);
    try {
      const payload = toPayload();
      if (editing) await experiencesApi.update(editing.id, payload);
      else await experiencesApi.create(payload);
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
    await experiencesApi.delete(deleteTarget.id);
    setDeleteTarget(null);
    await load();
  };

  const filterControls = (
    <button
      type="button"
      className={`admin-btn-secondary ${currentOnly ? 'ring-2 ring-sky-300' : ''}`}
      onClick={() => { setCurrentOnly(v => !v); setPage(1); }}
    >
      {currentOnly ? 'Đang lọc: công việc hiện tại' : 'Chỉ công việc hiện tại'}
    </button>
  );

  return (
    <div>
      {profiles.length === 0 && !loading && (
        <div className="mb-4 rounded-lg border border-amber-200 bg-amber-50 px-4 py-3 text-sm text-amber-800">
          Chưa có hồ sơ nhân sự. Tạo hồ sơ trước khi thêm kinh nghiệm.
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
            title="Quản lý kinh nghiệm làm việc"
            description="Nơi làm việc · chức vụ · kinh nghiệm ICU — gắn StaffId với hồ sơ nhân sự"
            search={q}
            onSearchChange={setSearch}
            searchPlaceholder="Tìm theo nơi làm việc, chức vụ..."
            filters={filterControls}
            onImport={() => setImportOpen(true)}
            onExport={(format: ExportFormat) => void experiencesApi.exportFile(format, q || undefined, listFilters)}
            onDownloadTemplate={(format: ExportFormat) => void experiencesApi.downloadTemplate(format)}
            primaryAction={(
              <button type="button" onClick={openCreate} className="admin-btn-primary" disabled={profiles.length === 0}>
                <FontAwesomeIcon icon={faPlus} className="h-3.5 w-3.5" />
                Thêm kinh nghiệm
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
              <table className="admin-table w-full min-w-[1000px]">
                <thead>
                  <tr>
                    {['Nhân viên', 'Nơi làm việc', 'Chức vụ', 'ICU (năm)', 'Thời gian', 'Thời lượng', ''].map(h => (
                      <th key={h || 'actions'}>{h}</th>
                    ))}
                  </tr>
                </thead>
                <tbody>
                  {items.map(item => (
                    <tr
                      key={item.id}
                      className="cursor-pointer transition hover:bg-sky-50/50"
                      onClick={() => openEdit(item)}
                    >
                      <td className="text-sm text-slate-700">{item.staffFullName || '—'}</td>
                      <td className="max-w-[180px] truncate text-sm font-medium text-slate-800">{item.workplace}</td>
                      <td className="text-sm text-slate-700">{item.position}</td>
                      <td className="text-sm font-medium text-slate-800">{item.icuExperienceYears}</td>
                      <td className="whitespace-nowrap text-xs text-slate-600">
                        {item.startDate.slice(0, 10)}
                        {' → '}
                        {item.isCurrent ? (
                          <span className="font-medium text-emerald-700">Hiện tại</span>
                        ) : (
                          item.endDate?.slice(0, 10) ?? '—'
                        )}
                      </td>
                      <td className="text-sm text-slate-600">{formatDuration(item.durationMonths)}</td>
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
                      <td colSpan={7} className="py-10 text-center text-sm text-slate-400">
                        Chưa có kinh nghiệm nào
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
        title="Import kinh nghiệm"
        onUpload={async file => {
          const result = await experiencesApi.importFile(file);
          await reload();
          return result;
        }}
      />

      <Modal
        open={modalOpen}
        onClose={() => setModalOpen(false)}
        title={editing ? 'Cập nhật kinh nghiệm' : 'Thêm kinh nghiệm'}
        description="Lịch sử làm việc của nhân viên"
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
              <label className="admin-label">Kinh nghiệm ICU (năm)</label>
              <input
                type="number"
                className="admin-input"
                value={form.icuExperienceYears}
                onChange={e => setForm(f => ({ ...f, icuExperienceYears: e.target.value }))}
                min={0}
              />
            </div>
            <div>
              <label className="admin-label">Nơi làm việc</label>
              <input
                className="admin-input"
                value={form.workplace}
                onChange={e => setForm(f => ({ ...f, workplace: e.target.value }))}
                placeholder="Bệnh viện Đa khoa..."
                maxLength={150}
              />
            </div>
            <div>
              <label className="admin-label">Chức vụ</label>
              <input
                className="admin-input"
                value={form.position}
                onChange={e => setForm(f => ({ ...f, position: e.target.value }))}
                placeholder="Điều dưỡng ICU"
                maxLength={100}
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
                onChange={e => setForm(f => ({ ...f, endDate: e.target.value, isCurrent: false }))}
                disabled={form.isCurrent}
              />
              <label className="mt-2 flex items-center gap-2 text-xs text-slate-600">
                <input
                  type="checkbox"
                  checked={form.isCurrent}
                  onChange={e => setForm(f => ({
                    ...f,
                    isCurrent: e.target.checked,
                    endDate: e.target.checked ? '' : f.endDate,
                  }))}
                />
                Đang làm việc (không có ngày kết thúc)
              </label>
            </div>
            <div className="sm:col-span-2">
              <label className="admin-label">Mô tả công việc</label>
              <textarea
                className="admin-input min-h-[88px]"
                value={form.description}
                onChange={e => setForm(f => ({ ...f, description: e.target.value }))}
                placeholder="Mô tả nhiệm vụ, trách nhiệm..."
                maxLength={500}
              />
            </div>
          </div>

          <div className="flex justify-end gap-2 pt-2">
            <button onClick={() => setModalOpen(false)} className="admin-btn-secondary">Hủy</button>
            <button
              onClick={() => void handleSave()}
              disabled={saving || !form.staffId || !form.workplace || !form.position}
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
        title="Xóa kinh nghiệm"
        message={`Xóa kinh nghiệm tại "${deleteTarget?.workplace}" (${deleteTarget?.position})?`}
        confirmText="Xóa"
        variant="danger"
      />
    </div>
  );
}
