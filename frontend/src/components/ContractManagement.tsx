import { useEffect, useMemo, useState } from 'react';
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import {
  faFileContract,
  faHourglassHalf,
  faPenToSquare,
  faPlus,
  faSpinner,
  faTrash,
} from '@fortawesome/free-solid-svg-icons';
import { usePagedList } from '../hooks/usePagedList';
import {
  CONTRACT_STATUS,
  contractsApi,
  type Contract,
  type CreateContractRequest,
} from '../services/contractsApi';
import { typesApi, type CatalogType } from '../services/typesApi';
import { userProfilesApi } from '../services/userProfilesApi';
import type { ExportFormat } from '../types/paging';
import type { UserProfile } from '../types/userProfile';
import { ConfirmDialog } from './ui/ConfirmDialog';
import { DataToolbar } from './ui/DataToolbar';
import { ImportModal } from './ui/ImportModal';
import { Modal } from './ui/Modal';
import { Pagination } from './ui/Pagination';

type FormState = {
  contractCode: string;
  userId: string;
  typeItemId: string;
  startDate: string;
  endDate: string;
  salary: string;
  allowance: string;
  workingHours: string;
  status: number;
  signedDate: string;
  notes: string;
};

const todayIso = () => new Date().toISOString().slice(0, 10);

const emptyForm = (): FormState => ({
  contractCode: '',
  userId: '',
  typeItemId: '',
  startDate: todayIso(),
  endDate: '',
  salary: '0',
  allowance: '0',
  workingHours: '8',
  status: 1,
  signedDate: todayIso(),
  notes: '',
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

export function ContractManagement() {
  const [statusFilter, setStatusFilter] = useState<number | 'all'>('all');
  const [showExpiringOnly, setShowExpiringOnly] = useState(false);
  const listFilters = useMemo(() => {
    if (showExpiringOnly) return { expiringDays: 30 };
    if (statusFilter === 'all') return undefined;
    return { status: statusFilter };
  }, [statusFilter, showExpiringOnly]);

  const {
    items: contracts, page, q, totalPages, totalCount, loading, error, setPage, setSearch, setError, reload,
  } = usePagedList(contractsApi.getPaged, 20, listFilters);

  const [types, setTypes] = useState<CatalogType[]>([]);
  const [profiles, setProfiles] = useState<UserProfile[]>([]);
  const [modalOpen, setModalOpen] = useState(false);
  const [importOpen, setImportOpen] = useState(false);
  const [editing, setEditing] = useState<Contract | null>(null);
  const [form, setForm] = useState<FormState>(emptyForm());
  const [saving, setSaving] = useState(false);
  const [deleteTarget, setDeleteTarget] = useState<Contract | null>(null);

  useEffect(() => {
    void (async () => {
      try {
        const [typeList, profileList] = await Promise.all([
          typesApi.getAll(),
          userProfilesApi.getAll(),
        ]);
        setTypes(typeList);
        setProfiles(profileList);
      } catch {
        setTypes([]);
        setProfiles([]);
      }
    })();
  }, []);

  const load = reload;

  const expiringCount = useMemo(
    () => contracts.filter(c => c.isExpiringSoon).length,
    [contracts],
  );

  const openCreate = () => {
    setEditing(null);
    const base = emptyForm();
    if (types[0]) base.typeItemId = types[0].id;
    setForm(base);
    setModalOpen(true);
  };

  const openEdit = (item: Contract) => {
    setEditing(item);
    setForm({
      contractCode: item.contractCode,
      userId: item.userId ?? '',
      typeItemId: item.typeItemId,
      startDate: item.startDate.slice(0, 10),
      endDate: item.endDate?.slice(0, 10) ?? '',
      salary: String(item.salary),
      allowance: String(item.allowance),
      workingHours: String(item.workingHours),
      status: item.status,
      signedDate: item.signedDate?.slice(0, 10) ?? '',
      notes: item.notes ?? '',
    });
    setModalOpen(true);
  };

  const toPayload = (): CreateContractRequest => ({
    contractCode: form.contractCode,
    userId: form.userId || null,
    typeItemId: form.typeItemId,
    startDate: form.startDate,
    endDate: form.endDate || null,
    salary: Number(form.salary) || 0,
    allowance: Number(form.allowance) || 0,
    workingHours: Number(form.workingHours) || 0,
    status: form.status,
    signedDate: form.signedDate || null,
    notes: form.notes,
  });

  const handleSave = async () => {
    setSaving(true);
    setError(null);
    try {
      const payload = toPayload();
      if (editing) await contractsApi.update(editing.id, payload);
      else await contractsApi.create(payload);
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
    await contractsApi.delete(deleteTarget.id);
    setDeleteTarget(null);
    await load();
  };

  const filterControls = (
    <>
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
        {CONTRACT_STATUS.map(s => (
          <option key={s.value} value={s.value}>{s.label}</option>
        ))}
        <option value="expiring">Sắp hết hạn (30 ngày)</option>
      </select>
      {!showExpiringOnly && expiringCount > 0 && (
        <span className="inline-flex items-center gap-1.5 rounded-md bg-amber-50 px-2.5 py-1 text-xs font-medium text-amber-700">
          <FontAwesomeIcon icon={faHourglassHalf} />
          {expiringCount} hợp đồng sắp hết hạn
        </span>
      )}
    </>
  );

  return (
    <div>
      {types.length === 0 && !loading && (
        <div className="mb-4 rounded-lg border border-amber-200 bg-amber-50 px-4 py-3 text-sm text-amber-800">
          Chưa có loại dữ liệu. Tạo loại hợp đồng tại tab <strong>Loại dữ liệu</strong> trước.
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
            title="Quản lý hợp đồng"
            description="Theo dõi thời hạn · lương · loại hợp đồng (Types)"
            search={q}
            onSearchChange={setSearch}
            searchPlaceholder="Tìm theo mã HĐ, nhân viên..."
            filters={filterControls}
            onImport={() => setImportOpen(true)}
            onExport={(format: ExportFormat) => void contractsApi.exportFile(format, q || undefined, listFilters)}
            onDownloadTemplate={(format: ExportFormat) => void contractsApi.downloadTemplate(format)}
            primaryAction={(
              <button type="button" onClick={openCreate} className="admin-btn-primary" disabled={types.length === 0}>
                <FontAwesomeIcon icon={faPlus} className="h-3.5 w-3.5" />
                Thêm hợp đồng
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
              <table className="admin-table w-full min-w-[900px]">
                <thead>
                  <tr>
                    {['Mã HĐ', 'Nhân viên', 'Loại', 'Thời hạn', 'Lương', 'Phụ cấp', 'Giờ/ngày', 'Trạng thái', ''].map(h => (
                      <th key={h || 'actions'}>{h}</th>
                    ))}
                  </tr>
                </thead>
                <tbody>
                  {contracts.map(item => (
                    <tr
                      key={item.id}
                      className="cursor-pointer transition hover:bg-sky-50/50"
                      onClick={() => openEdit(item)}
                    >
                      <td className="font-mono text-sm font-semibold text-slate-800">{item.contractCode}</td>
                      <td className="text-sm text-slate-700">{item.userFullName || <span className="text-slate-400">Chưa gán</span>}</td>
                      <td className="text-sm text-slate-700">{item.typeItemName || '—'}</td>
                      <td className="whitespace-nowrap text-xs text-slate-600">
                        {item.startDate.slice(0, 10)}
                        {' → '}
                        {item.endDate?.slice(0, 10) ?? 'Không xác định'}
                        {item.isExpiringSoon && item.daysUntilEnd != null && (
                          <span className="ml-1 text-amber-600">({item.daysUntilEnd} ngày)</span>
                        )}
                      </td>
                      <td className="text-sm font-medium text-slate-800">{formatMoney(item.salary)}</td>
                      <td className="text-sm text-slate-600">{formatMoney(item.allowance)}</td>
                      <td className="text-sm text-slate-600">{item.workingHours}</td>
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
                  {contracts.length === 0 && (
                    <tr>
                      <td colSpan={9} className="py-10 text-center text-sm text-slate-400">
                        Chưa có hợp đồng nào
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
        title="Import hợp đồng"
        onUpload={async file => {
          const result = await contractsApi.importFile(file);
          await reload();
          return result;
        }}
      />

      <Modal
        open={modalOpen}
        onClose={() => setModalOpen(false)}
        title={editing ? 'Cập nhật hợp đồng' : 'Thêm hợp đồng'}
        description="Quản lý thời hạn, lương và loại hợp đồng"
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
              <label className="admin-label">Mã hợp đồng</label>
              <input
                className="admin-input font-mono"
                value={form.contractCode}
                onChange={e => setForm(f => ({ ...f, contractCode: e.target.value.toUpperCase() }))}
                placeholder="HD-2026-001"
                maxLength={50}
              />
            </div>
            <div>
              <label className="admin-label">Nhân viên (UserProfiles)</label>
              <select
                className="admin-input"
                value={form.userId}
                onChange={e => setForm(f => ({ ...f, userId: e.target.value }))}
              >
                <option value="">— Chưa gán —</option>
                {profiles.map(p => (
                  <option key={p.userId} value={p.userId}>
                    {p.fullName} (@{p.username ?? '—'})
                  </option>
                ))}
              </select>
            </div>
            <div>
              <label className="admin-label">Loại hợp đồng</label>
              <select
                className="admin-input"
                value={form.typeItemId}
                onChange={e => setForm(f => ({ ...f, typeItemId: e.target.value }))}
              >
                <option value="">— Chọn loại —</option>
                {types.map(t => (
                  <option key={t.id} value={t.id}>{t.name}</option>
                ))}
              </select>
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
              <p className="mt-1 text-[11px] text-slate-400">Để trống nếu không xác định thời hạn</p>
            </div>
            <div>
              <label className="admin-label">Lương</label>
              <input
                type="number"
                className="admin-input"
                value={form.salary}
                onChange={e => setForm(f => ({ ...f, salary: e.target.value }))}
                min={0}
              />
            </div>
            <div>
              <label className="admin-label">Phụ cấp</label>
              <input
                type="number"
                className="admin-input"
                value={form.allowance}
                onChange={e => setForm(f => ({ ...f, allowance: e.target.value }))}
                min={0}
              />
            </div>
            <div>
              <label className="admin-label">Số giờ làm</label>
              <input
                type="number"
                className="admin-input"
                value={form.workingHours}
                onChange={e => setForm(f => ({ ...f, workingHours: e.target.value }))}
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
                {CONTRACT_STATUS.map(s => (
                  <option key={s.value} value={s.value}>{s.label}</option>
                ))}
              </select>
            </div>
            <div>
              <label className="admin-label">Ngày ký</label>
              <input
                type="date"
                className="admin-input"
                value={form.signedDate}
                onChange={e => setForm(f => ({ ...f, signedDate: e.target.value }))}
              />
            </div>
          </div>

          <div>
            <label className="admin-label">Ghi chú</label>
            <input
              className="admin-input"
              value={form.notes}
              onChange={e => setForm(f => ({ ...f, notes: e.target.value }))}
              maxLength={255}
            />
          </div>

          <div className="flex justify-end gap-2 pt-2">
            <button onClick={() => setModalOpen(false)} className="admin-btn-secondary">Hủy</button>
            <button
              onClick={() => void handleSave()}
              disabled={saving || !form.typeItemId || !form.contractCode}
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
        title="Xóa hợp đồng"
        message={`Xóa hợp đồng "${deleteTarget?.contractCode}"?`}
        confirmText="Xóa"
        variant="danger"
      />
    </div>
  );
}
