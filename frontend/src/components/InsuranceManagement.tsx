import { useEffect, useMemo, useState } from 'react';
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import {
  faHourglassHalf,
  faPenToSquare,
  faPlus,
  faShieldHalved,
  faSpinner,
  faTrash,
} from '@fortawesome/free-solid-svg-icons';
import { usePagedList } from '../hooks/usePagedList';
import {
  INSURANCE_STATUS,
  INSURANCE_TYPES,
  insuranceApi,
  type CreateInsuranceRequest,
  type InsuranceInfo,
} from '../services/insuranceApi';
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
  insuranceNumber: string;
  insuranceType: number;
  provider: string;
  startDate: string;
  endDate: string;
  salaryBase: string;
  status: number;
};

const todayIso = () => new Date().toISOString().slice(0, 10);

const emptyForm = (): FormState => ({
  staffId: '',
  insuranceNumber: '',
  insuranceType: 1,
  provider: '',
  startDate: todayIso(),
  endDate: '',
  salaryBase: '0',
  status: 1,
});

function formatMoney(n: number) {
  return n.toLocaleString('vi-VN', { maximumFractionDigits: 0 });
}

function statusBadgeClass(status: number, isExpiringSoon: boolean) {
  if (isExpiringSoon) return 'bg-amber-100 text-amber-800';
  switch (status) {
    case 1: return 'bg-emerald-100 text-emerald-800';
    case 2: return 'bg-slate-200 text-slate-600';
    case 3: return 'bg-red-100 text-red-700';
    default: return 'bg-slate-100 text-slate-600';
  }
}

export function InsuranceManagement() {
  const [typeFilter, setTypeFilter] = useState<number | 'all'>('all');
  const [statusFilter, setStatusFilter] = useState<number | 'all'>('all');
  const [showExpiringOnly, setShowExpiringOnly] = useState(false);
  const listFilters = useMemo(() => {
    if (showExpiringOnly) return { expiringDays: 30 };
    const params: Record<string, number> = {};
    if (typeFilter !== 'all') params.insuranceType = typeFilter;
    if (statusFilter !== 'all') params.status = statusFilter;
    return Object.keys(params).length ? params : undefined;
  }, [typeFilter, statusFilter, showExpiringOnly]);

  const {
    items, page, q, totalPages, totalCount, loading, error, setPage, setSearch, setError, reload,
  } = usePagedList(insuranceApi.getPaged, 20, listFilters);

  const [profiles, setProfiles] = useState<UserProfile[]>([]);
  const [modalOpen, setModalOpen] = useState(false);
  const [importOpen, setImportOpen] = useState(false);
  const [editing, setEditing] = useState<InsuranceInfo | null>(null);
  const [form, setForm] = useState<FormState>(emptyForm());
  const [saving, setSaving] = useState(false);
  const [deleteTarget, setDeleteTarget] = useState<InsuranceInfo | null>(null);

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

  const openEdit = (item: InsuranceInfo) => {
    setEditing(item);
    setForm({
      staffId: item.staffId,
      insuranceNumber: item.insuranceNumber,
      insuranceType: item.insuranceType,
      provider: item.provider ?? '',
      startDate: item.startDate.slice(0, 10),
      endDate: item.endDate?.slice(0, 10) ?? '',
      salaryBase: String(item.salaryBase),
      status: item.status,
    });
    setModalOpen(true);
  };

  const toPayload = (): CreateInsuranceRequest => ({
    staffId: form.staffId,
    insuranceNumber: form.insuranceNumber,
    insuranceType: form.insuranceType,
    provider: form.provider,
    startDate: form.startDate,
    endDate: form.endDate || null,
    salaryBase: Number(form.salaryBase) || 0,
    status: form.status,
  });

  const handleSave = async () => {
    setSaving(true);
    setError(null);
    try {
      const payload = toPayload();
      if (editing) await insuranceApi.update(editing.id, payload);
      else await insuranceApi.create(payload);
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
    await insuranceApi.delete(deleteTarget.id);
    setDeleteTarget(null);
    await load();
  };

  const filterControls = (
    <>
      <select
        className="admin-input w-auto min-w-[160px]"
        value={typeFilter === 'all' ? 'all' : String(typeFilter)}
        onChange={e => {
          setShowExpiringOnly(false);
          setTypeFilter(e.target.value === 'all' ? 'all' : Number(e.target.value));
          setPage(1);
        }}
      >
        <option value="all">Tất cả loại</option>
        {INSURANCE_TYPES.map(t => (
          <option key={t.value} value={t.value}>{t.label}</option>
        ))}
      </select>
      <select
        className="admin-input w-auto min-w-[160px]"
        value={showExpiringOnly ? 'expiring' : statusFilter === 'all' ? 'all' : String(statusFilter)}
        onChange={e => {
          const v = e.target.value;
          if (v === 'expiring') {
            setShowExpiringOnly(true);
            setPage(1);
            return;
          }
          setShowExpiringOnly(false);
          setStatusFilter(v === 'all' ? 'all' : Number(v));
          setPage(1);
        }}
      >
        <option value="all">Tất cả trạng thái</option>
        {INSURANCE_STATUS.map(s => (
          <option key={s.value} value={s.value}>{s.label}</option>
        ))}
        <option value="expiring">Sắp hết hạn (30 ngày)</option>
      </select>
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
          Chưa có hồ sơ nhân sự. Tạo hồ sơ trước khi thêm bảo hiểm.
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
            title="Quản lý bảo hiểm"
            description="BHXH · BHYT · bảo hiểm nghề nghiệp — gắn StaffId với hồ sơ nhân sự"
            search={q}
            onSearchChange={setSearch}
            searchPlaceholder="Tìm theo số BH, nhân viên..."
            filters={filterControls}
            onImport={() => setImportOpen(true)}
            onExport={(format: ExportFormat) => void insuranceApi.exportFile(format, q || undefined, listFilters)}
            onDownloadTemplate={(format: ExportFormat) => void insuranceApi.downloadTemplate(format)}
            primaryAction={(
              <button type="button" onClick={openCreate} className="admin-btn-primary" disabled={profiles.length === 0}>
                <FontAwesomeIcon icon={faPlus} className="h-3.5 w-3.5" />
                Thêm bảo hiểm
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
              <table className="admin-table w-full min-w-[960px]">
                <thead>
                  <tr>
                    {['Số BH', 'Nhân viên', 'Loại', 'Đơn vị', 'Thời hạn', 'Lương đóng', 'Trạng thái', ''].map(h => (
                      <th key={h || 'actions'}>{h}</th>
                    ))}
                  </tr>
                </thead>
                <tbody>
                  {items.map(item => (
                    <tr
                      key={item.id}
                      className="cursor-pointer transition hover:bg-emerald-50/50"
                      onClick={() => openEdit(item)}
                    >
                      <td className="font-mono text-sm font-semibold text-slate-800">{item.insuranceNumber}</td>
                      <td className="text-sm text-slate-700">{item.staffFullName || '—'}</td>
                      <td className="text-sm font-medium text-slate-700">{item.insuranceTypeLabel}</td>
                      <td className="max-w-[160px] truncate text-sm text-slate-600">{item.provider || '—'}</td>
                      <td className="whitespace-nowrap text-xs text-slate-600">
                        {item.startDate.slice(0, 10)}
                        {' → '}
                        {item.endDate?.slice(0, 10) ?? 'Không xác định'}
                        {item.isExpiringSoon && item.daysUntilEnd != null && (
                          <span className="ml-1 text-amber-600">({item.daysUntilEnd} ngày)</span>
                        )}
                      </td>
                      <td className="text-sm font-medium text-slate-800">{formatMoney(item.salaryBase)}</td>
                      <td>
                        <span className={`inline-flex rounded-md px-2 py-0.5 text-xs font-medium ${statusBadgeClass(item.status, item.isExpiringSoon)}`}>
                          {item.isExpiringSoon ? 'Sắp hết hạn' : item.statusLabel}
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
                        Chưa có bảo hiểm nào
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
        title="Import bảo hiểm"
        onUpload={async file => {
          const result = await insuranceApi.importFile(file);
          await reload();
          return result;
        }}
      />

      <Modal
        open={modalOpen}
        onClose={() => setModalOpen(false)}
        title={editing ? 'Cập nhật bảo hiểm' : 'Thêm bảo hiểm'}
        description="BHXH / BHYT / bảo hiểm nghề nghiệp"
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
              <label className="admin-label">Số bảo hiểm</label>
              <input
                className="admin-input font-mono"
                value={form.insuranceNumber}
                onChange={e => setForm(f => ({ ...f, insuranceNumber: e.target.value.toUpperCase() }))}
                placeholder="BHXH-001"
                maxLength={50}
              />
            </div>
            <div>
              <label className="admin-label">Loại bảo hiểm</label>
              <select
                className="admin-input"
                value={form.insuranceType}
                onChange={e => setForm(f => ({ ...f, insuranceType: Number(e.target.value) }))}
              >
                {INSURANCE_TYPES.map(t => (
                  <option key={t.value} value={t.value}>{t.label}</option>
                ))}
              </select>
            </div>
            <div>
              <label className="admin-label">Đơn vị bảo hiểm</label>
              <input
                className="admin-input"
                value={form.provider}
                onChange={e => setForm(f => ({ ...f, provider: e.target.value }))}
                placeholder="BHXH Việt Nam"
                maxLength={150}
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
              <label className="admin-label">Ngày hết hạn</label>
              <input
                type="date"
                className="admin-input"
                value={form.endDate}
                onChange={e => setForm(f => ({ ...f, endDate: e.target.value }))}
              />
            </div>
            <div>
              <label className="admin-label">Lương đóng BH</label>
              <input
                type="number"
                className="admin-input"
                value={form.salaryBase}
                onChange={e => setForm(f => ({ ...f, salaryBase: e.target.value }))}
                min={0}
              />
            </div>
            <div>
              <label className="admin-label">Trạng thái</label>
              <select
                className="admin-input"
                value={form.status}
                onChange={e => setForm(f => ({ ...f, status: Number(e.target.value) }))}
              >
                {INSURANCE_STATUS.map(s => (
                  <option key={s.value} value={s.value}>{s.label}</option>
                ))}
              </select>
            </div>
          </div>

          <div className="flex justify-end gap-2 pt-2">
            <button onClick={() => setModalOpen(false)} className="admin-btn-secondary">Hủy</button>
            <button
              onClick={() => void handleSave()}
              disabled={saving || !form.staffId || !form.insuranceNumber}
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
        title="Xóa bảo hiểm"
        message={`Xóa bảo hiểm "${deleteTarget?.insuranceNumber}" (${deleteTarget?.insuranceTypeLabel})?`}
        confirmText="Xóa"
        variant="danger"
      />
    </div>
  );
}
