import { useEffect, useMemo, useState } from 'react';
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import {
  faAward,
  faHourglassHalf,
  faLink,
  faPenToSquare,
  faPlus,
  faSpinner,
  faTrash,
} from '@fortawesome/free-solid-svg-icons';
import { usePagedList } from '../hooks/usePagedList';
import {
  CERTIFICATE_TYPES,
  certificatesApi,
  type Certificate,
  type CreateCertificateRequest,
} from '../services/certificatesApi';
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
  certificateName: string;
  certificateNumber: string;
  certificateType: number;
  issuedBy: string;
  issuedDate: string;
  expiryDate: string;
  fileUrl: string;
};

const todayIso = () => new Date().toISOString().slice(0, 10);

const emptyForm = (): FormState => ({
  staffId: '',
  certificateName: '',
  certificateNumber: '',
  certificateType: 1,
  issuedBy: '',
  issuedDate: todayIso(),
  expiryDate: '',
  fileUrl: '',
});

function expiryBadgeClass(item: Certificate) {
  if (item.isExpired) return 'bg-red-100 text-red-700';
  if (item.isExpiringSoon) return 'bg-amber-100 text-amber-800';
  if (!item.expiryDate) return 'bg-slate-100 text-slate-600';
  return 'bg-emerald-100 text-emerald-800';
}

function expiryLabel(item: Certificate) {
  if (!item.expiryDate) return 'Không hết hạn';
  if (item.isExpired) return 'Đã hết hạn';
  if (item.isExpiringSoon && item.daysUntilExpiry != null) return `Còn ${item.daysUntilExpiry} ngày`;
  return 'Còn hiệu lực';
}

export function CertificateManagement() {
  const [typeFilter, setTypeFilter] = useState<number | 'all'>('all');
  const [showExpiringOnly, setShowExpiringOnly] = useState(false);
  const listFilters = useMemo(() => {
    if (showExpiringOnly) return { expiringDays: 30 };
    if (typeFilter === 'all') return undefined;
    return { certificateType: typeFilter };
  }, [typeFilter, showExpiringOnly]);

  const {
    items, page, q, totalPages, totalCount, loading, error, setPage, setSearch, setError, reload,
  } = usePagedList(certificatesApi.getPaged, 20, listFilters);

  const [profiles, setProfiles] = useState<UserProfile[]>([]);
  const [modalOpen, setModalOpen] = useState(false);
  const [importOpen, setImportOpen] = useState(false);
  const [editing, setEditing] = useState<Certificate | null>(null);
  const [form, setForm] = useState<FormState>(emptyForm());
  const [saving, setSaving] = useState(false);
  const [deleteTarget, setDeleteTarget] = useState<Certificate | null>(null);

  useEffect(() => {
    void userProfilesApi.getAll().then(setProfiles).catch(() => setProfiles([]));
  }, []);

  const load = reload;

  const expiringCount = useMemo(
    () => items.filter(i => i.isExpiringSoon).length,
    [items],
  );

  const openCreate = () => {
    setEditing(null);
    const base = emptyForm();
    if (profiles[0]) base.staffId = profiles[0].userId;
    setForm(base);
    setModalOpen(true);
  };

  const openEdit = (item: Certificate) => {
    setEditing(item);
    setForm({
      staffId: item.staffId,
      certificateName: item.certificateName,
      certificateNumber: item.certificateNumber,
      certificateType: item.certificateType,
      issuedBy: item.issuedBy ?? '',
      issuedDate: item.issuedDate.slice(0, 10),
      expiryDate: item.expiryDate?.slice(0, 10) ?? '',
      fileUrl: item.fileUrl ?? '',
    });
    setModalOpen(true);
  };

  const toPayload = (): CreateCertificateRequest => ({
    staffId: form.staffId,
    certificateName: form.certificateName,
    certificateNumber: form.certificateNumber,
    certificateType: form.certificateType,
    issuedBy: form.issuedBy,
    issuedDate: form.issuedDate,
    expiryDate: form.expiryDate || null,
    fileUrl: form.fileUrl || null,
  });

  const handleSave = async () => {
    setSaving(true);
    setError(null);
    try {
      const payload = toPayload();
      if (editing) await certificatesApi.update(editing.id, payload);
      else await certificatesApi.create(payload);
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
    await certificatesApi.delete(deleteTarget.id);
    setDeleteTarget(null);
    await load();
  };

  const filterControls = (
    <>
      <select
        className="admin-input w-auto min-w-[180px]"
        value={typeFilter === 'all' ? 'all' : String(typeFilter)}
        onChange={e => {
          setShowExpiringOnly(false);
          setTypeFilter(e.target.value === 'all' ? 'all' : Number(e.target.value));
          setPage(1);
        }}
      >
        <option value="all">Tất cả loại</option>
        {CERTIFICATE_TYPES.map(t => (
          <option key={t.value} value={t.value}>{t.label}</option>
        ))}
      </select>
      <button
        type="button"
        className={`admin-btn-secondary ${showExpiringOnly ? 'ring-2 ring-amber-300' : ''}`}
        onClick={() => { setShowExpiringOnly(v => !v); setPage(1); }}
      >
        <FontAwesomeIcon icon={faHourglassHalf} />
        {showExpiringOnly ? 'Đang lọc sắp hết hạn' : 'Sắp hết hạn (30 ngày)'}
      </button>
      {!showExpiringOnly && expiringCount > 0 && (
        <span className="inline-flex items-center gap-1.5 rounded-md bg-amber-50 px-2.5 py-1 text-xs font-medium text-amber-700">
          <FontAwesomeIcon icon={faHourglassHalf} />
          {expiringCount} sắp hết hạn
        </span>
      )}
    </>
  );

  return (
    <div>
      {profiles.length === 0 && !loading && (
        <div className="mb-4 rounded-lg border border-amber-200 bg-amber-50 px-4 py-3 text-sm text-amber-800">
          Chưa có hồ sơ nhân sự. Tạo hồ sơ trước khi thêm chứng chỉ.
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
            title="Quản lý chứng chỉ"
            description="Chuyên môn · ngoại ngữ · tin học — gắn StaffId với hồ sơ nhân sự"
            search={q}
            onSearchChange={setSearch}
            searchPlaceholder="Tìm theo số hiệu, tên chứng chỉ..."
            filters={filterControls}
            onImport={() => setImportOpen(true)}
            onExport={(format: ExportFormat) => void certificatesApi.exportFile(format, q || undefined, listFilters)}
            onDownloadTemplate={(format: ExportFormat) => void certificatesApi.downloadTemplate(format)}
            primaryAction={(
              <button type="button" onClick={openCreate} className="admin-btn-primary" disabled={profiles.length === 0}>
                <FontAwesomeIcon icon={faPlus} className="h-3.5 w-3.5" />
                Thêm chứng chỉ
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
                    {['Số hiệu', 'Tên chứng chỉ', 'Nhân viên', 'Loại', 'Đơn vị cấp', 'Thời hạn', 'Trạng thái', ''].map(h => (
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
                      <td className="font-mono text-sm font-semibold text-slate-800">{item.certificateNumber}</td>
                      <td className="max-w-[180px] truncate text-sm font-medium text-slate-800">
                        {item.certificateName}
                        {item.fileUrl && (
                          <a
                            href={item.fileUrl}
                            target="_blank"
                            rel="noreferrer"
                            className="ml-1.5 text-indigo-500 hover:text-indigo-700"
                            onClick={e => e.stopPropagation()}
                            title="File scan"
                          >
                            <FontAwesomeIcon icon={faLink} className="h-3 w-3" />
                          </a>
                        )}
                      </td>
                      <td className="text-sm text-slate-700">{item.staffFullName || '—'}</td>
                      <td className="text-sm font-medium text-slate-700">{item.certificateTypeLabel}</td>
                      <td className="max-w-[140px] truncate text-sm text-slate-600">{item.issuedBy || '—'}</td>
                      <td className="whitespace-nowrap text-xs text-slate-600">
                        {item.issuedDate.slice(0, 10)}
                        {' → '}
                        {item.expiryDate?.slice(0, 10) ?? 'Không hết hạn'}
                      </td>
                      <td>
                        <span className={`inline-flex rounded-md px-2 py-0.5 text-xs font-medium ${expiryBadgeClass(item)}`}>
                          {expiryLabel(item)}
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
                        Chưa có chứng chỉ nào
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
        title="Import chứng chỉ"
        onUpload={async file => {
          const result = await certificatesApi.importFile(file);
          await reload();
          return result;
        }}
      />

      <Modal
        open={modalOpen}
        onClose={() => setModalOpen(false)}
        title={editing ? 'Cập nhật chứng chỉ' : 'Thêm chứng chỉ'}
        description="Thông tin chứng chỉ nhân viên"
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
              <label className="admin-label">Số hiệu</label>
              <input
                className="admin-input font-mono"
                value={form.certificateNumber}
                onChange={e => setForm(f => ({ ...f, certificateNumber: e.target.value.toUpperCase() }))}
                placeholder="CC-001"
                maxLength={50}
              />
            </div>
            <div className="sm:col-span-2">
              <label className="admin-label">Tên chứng chỉ</label>
              <input
                className="admin-input"
                value={form.certificateName}
                onChange={e => setForm(f => ({ ...f, certificateName: e.target.value }))}
                placeholder="TOEIC 750+"
                maxLength={150}
              />
            </div>
            <div>
              <label className="admin-label">Loại chứng chỉ</label>
              <select
                className="admin-input"
                value={form.certificateType}
                onChange={e => setForm(f => ({ ...f, certificateType: Number(e.target.value) }))}
              >
                {CERTIFICATE_TYPES.map(t => (
                  <option key={t.value} value={t.value}>{t.label}</option>
                ))}
              </select>
            </div>
            <div>
              <label className="admin-label">Đơn vị cấp</label>
              <input
                className="admin-input"
                value={form.issuedBy}
                onChange={e => setForm(f => ({ ...f, issuedBy: e.target.value }))}
                placeholder="IIG Việt Nam"
                maxLength={150}
              />
            </div>
            <div>
              <label className="admin-label">Ngày cấp</label>
              <input
                type="date"
                className="admin-input"
                value={form.issuedDate}
                onChange={e => setForm(f => ({ ...f, issuedDate: e.target.value }))}
              />
            </div>
            <div>
              <label className="admin-label">Ngày hết hạn</label>
              <input
                type="date"
                className="admin-input"
                value={form.expiryDate}
                onChange={e => setForm(f => ({ ...f, expiryDate: e.target.value }))}
              />
            </div>
            <div className="sm:col-span-2">
              <label className="admin-label">URL file scan</label>
              <input
                className="admin-input"
                value={form.fileUrl}
                onChange={e => setForm(f => ({ ...f, fileUrl: e.target.value }))}
                placeholder="https://..."
                maxLength={255}
              />
            </div>
          </div>

          <div className="flex justify-end gap-2 pt-2">
            <button onClick={() => setModalOpen(false)} className="admin-btn-secondary">Hủy</button>
            <button
              onClick={() => void handleSave()}
              disabled={saving || !form.staffId || !form.certificateNumber || !form.certificateName}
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
        title="Xóa chứng chỉ"
        message={`Xóa chứng chỉ "${deleteTarget?.certificateName}" (${deleteTarget?.certificateNumber})?`}
        confirmText="Xóa"
        variant="danger"
      />
    </div>
  );
}
