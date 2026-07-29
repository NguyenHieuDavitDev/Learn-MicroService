import { useEffect, useMemo, useState } from 'react';
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import {
  faFlask,
  faLink,
  faPenToSquare,
  faPlus,
  faSpinner,
  faTrash,
} from '@fortawesome/free-solid-svg-icons';
import { usePagedList } from '../hooks/usePagedList';
import {
  RESEARCH_TYPES,
  researchWorksApi,
  type CreateResearchWorkRequest,
  type ResearchWork,
} from '../services/researchWorksApi';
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
  title: string;
  researchType: number;
  role: string;
  organization: string;
  publishedDate: string;
  description: string;
  fileUrl: string;
};

const emptyForm = (): FormState => ({
  staffId: '',
  title: '',
  researchType: 1,
  role: '',
  organization: '',
  publishedDate: '',
  description: '',
  fileUrl: '',
});

export function ResearchWorkManagement() {
  const [typeFilter, setTypeFilter] = useState<number | 'all'>('all');
  const listFilters = useMemo(
    () => (typeFilter === 'all' ? undefined : { researchType: typeFilter }),
    [typeFilter],
  );

  const {
    items, page, q, totalPages, totalCount, loading, error, setPage, setSearch, setError, reload,
  } = usePagedList(researchWorksApi.getPaged, 20, listFilters);

  const [profiles, setProfiles] = useState<UserProfile[]>([]);
  const [modalOpen, setModalOpen] = useState(false);
  const [importOpen, setImportOpen] = useState(false);
  const [editing, setEditing] = useState<ResearchWork | null>(null);
  const [form, setForm] = useState<FormState>(emptyForm());
  const [saving, setSaving] = useState(false);
  const [deleteTarget, setDeleteTarget] = useState<ResearchWork | null>(null);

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

  const openEdit = (item: ResearchWork) => {
    setEditing(item);
    setForm({
      staffId: item.staffId,
      title: item.title,
      researchType: item.researchType,
      role: item.role ?? '',
      organization: item.organization ?? '',
      publishedDate: item.publishedDate?.slice(0, 10) ?? '',
      description: item.description ?? '',
      fileUrl: item.fileUrl ?? '',
    });
    setModalOpen(true);
  };

  const toPayload = (): CreateResearchWorkRequest => ({
    staffId: form.staffId,
    title: form.title,
    researchType: form.researchType,
    role: form.role,
    organization: form.organization,
    publishedDate: form.publishedDate || null,
    description: form.description,
    fileUrl: form.fileUrl || null,
  });

  const handleSave = async () => {
    setSaving(true);
    setError(null);
    try {
      const payload = toPayload();
      if (editing) await researchWorksApi.update(editing.id, payload);
      else await researchWorksApi.create(payload);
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
    await researchWorksApi.delete(deleteTarget.id);
    setDeleteTarget(null);
    await load();
  };

  const filterControls = (
    <select
      className="admin-input w-auto min-w-[200px]"
      value={typeFilter === 'all' ? 'all' : String(typeFilter)}
      onChange={e => { setTypeFilter(e.target.value === 'all' ? 'all' : Number(e.target.value)); setPage(1); }}
    >
      <option value="all">Tất cả loại</option>
      {RESEARCH_TYPES.map(t => (
        <option key={t.value} value={t.value}>{t.label}</option>
      ))}
    </select>
  );

  return (
    <div>
      {profiles.length === 0 && !loading && (
        <div className="mb-4 rounded-lg border border-amber-200 bg-amber-50 px-4 py-3 text-sm text-amber-800">
          Chưa có hồ sơ nhân sự. Tạo hồ sơ trước khi thêm công trình nghiên cứu.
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
            title="Quản lý công trình nghiên cứu"
            description="Bài báo · đề tài · sách · hội nghị — gắn StaffId với hồ sơ nhân sự"
            search={q}
            onSearchChange={setSearch}
            searchPlaceholder="Tìm theo tên công trình, cơ quan..."
            filters={filterControls}
            onImport={() => setImportOpen(true)}
            onExport={(format: ExportFormat) => void researchWorksApi.exportFile(format, q || undefined, listFilters)}
            onDownloadTemplate={(format: ExportFormat) => void researchWorksApi.downloadTemplate(format)}
            primaryAction={(
              <button type="button" onClick={openCreate} className="admin-btn-primary" disabled={profiles.length === 0}>
                <FontAwesomeIcon icon={faPlus} className="h-3.5 w-3.5" />
                Thêm công trình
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
                    {['Tên công trình', 'Nhân viên', 'Loại', 'Vai trò', 'Cơ quan / tạp chí', 'Ngày CB', ''].map(h => (
                      <th key={h || 'actions'}>{h}</th>
                    ))}
                  </tr>
                </thead>
                <tbody>
                  {items.map(item => (
                    <tr
                      key={item.id}
                      className="cursor-pointer transition hover:bg-violet-50/50"
                      onClick={() => openEdit(item)}
                    >
                      <td className="max-w-[240px] truncate text-sm font-medium text-slate-800">
                        {item.title}
                        {item.fileUrl && (
                          <a
                            href={item.fileUrl}
                            target="_blank"
                            rel="noreferrer"
                            className="ml-1.5 text-violet-500 hover:text-violet-700"
                            onClick={e => e.stopPropagation()}
                            title="File / liên kết"
                          >
                            <FontAwesomeIcon icon={faLink} className="h-3 w-3" />
                          </a>
                        )}
                      </td>
                      <td className="text-sm text-slate-700">{item.staffFullName || '—'}</td>
                      <td className="text-sm font-medium text-slate-700">{item.researchTypeLabel}</td>
                      <td className="text-sm text-slate-600">{item.role || '—'}</td>
                      <td className="max-w-[160px] truncate text-sm text-slate-600">{item.organization || '—'}</td>
                      <td className="whitespace-nowrap text-xs text-slate-600">
                        {item.publishedDate?.slice(0, 10) ?? '—'}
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
                      <td colSpan={7} className="py-10 text-center text-sm text-slate-400">
                        Chưa có công trình nghiên cứu nào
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
        title="Import công trình nghiên cứu"
        onUpload={async file => {
          const result = await researchWorksApi.importFile(file);
          await reload();
          return result;
        }}
      />

      <Modal
        open={modalOpen}
        onClose={() => setModalOpen(false)}
        title={editing ? 'Cập nhật công trình' : 'Thêm công trình nghiên cứu'}
        description="Bài báo, đề tài NCKH, sách, hội nghị..."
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
              <label className="admin-label">Loại công trình</label>
              <select
                className="admin-input"
                value={form.researchType}
                onChange={e => setForm(f => ({ ...f, researchType: Number(e.target.value) }))}
              >
                {RESEARCH_TYPES.map(t => (
                  <option key={t.value} value={t.value}>{t.label}</option>
                ))}
              </select>
            </div>
            <div className="sm:col-span-2">
              <label className="admin-label">Tên công trình</label>
              <input
                className="admin-input"
                value={form.title}
                onChange={e => setForm(f => ({ ...f, title: e.target.value }))}
                placeholder="Nghiên cứu hiệu quả điều trị..."
                maxLength={255}
              />
            </div>
            <div>
              <label className="admin-label">Vai trò</label>
              <input
                className="admin-input"
                value={form.role}
                onChange={e => setForm(f => ({ ...f, role: e.target.value }))}
                placeholder="Chủ nhiệm / Thành viên / Tác giả chính"
                maxLength={100}
              />
            </div>
            <div>
              <label className="admin-label">Cơ quan / tạp chí</label>
              <input
                className="admin-input"
                value={form.organization}
                onChange={e => setForm(f => ({ ...f, organization: e.target.value }))}
                placeholder="Tạp chí Y học Việt Nam"
                maxLength={150}
              />
            </div>
            <div>
              <label className="admin-label">Ngày công bố</label>
              <input
                type="date"
                className="admin-input"
                value={form.publishedDate}
                onChange={e => setForm(f => ({ ...f, publishedDate: e.target.value }))}
              />
            </div>
            <div>
              <label className="admin-label">URL file / liên kết</label>
              <input
                className="admin-input"
                value={form.fileUrl}
                onChange={e => setForm(f => ({ ...f, fileUrl: e.target.value }))}
                placeholder="https://..."
                maxLength={255}
              />
            </div>
            <div className="sm:col-span-2">
              <label className="admin-label">Mô tả</label>
              <textarea
                className="admin-input min-h-[88px]"
                value={form.description}
                onChange={e => setForm(f => ({ ...f, description: e.target.value }))}
                placeholder="Tóm tắt nội dung, kết quả..."
                maxLength={500}
              />
            </div>
          </div>

          <div className="flex justify-end gap-2 pt-2">
            <button onClick={() => setModalOpen(false)} className="admin-btn-secondary">Hủy</button>
            <button
              onClick={() => void handleSave()}
              disabled={saving || !form.staffId || !form.title}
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
        title="Xóa công trình nghiên cứu"
        message={`Xóa công trình "${deleteTarget?.title}"?`}
        confirmText="Xóa"
        variant="danger"
      />
    </div>
  );
}
