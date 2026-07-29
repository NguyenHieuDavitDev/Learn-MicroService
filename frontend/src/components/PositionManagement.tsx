import { useEffect, useMemo, useState } from 'react';
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import {
  faBriefcase,
  faKey,
  faPenToSquare,
  faPlus,
  faSpinner,
  faTrash,
} from '@fortawesome/free-solid-svg-icons';
import { usePagedList } from '../hooks/usePagedList';
import { permissionsApi, type Permission } from '../services/permissionsApi';
import { positionsApi, type CreatePositionRequest, type Position } from '../services/positionsApi';
import type { ExportFormat } from '../types/paging';
import {
  ACTION_LABELS,
  PERMISSION_ACTIONS,
  RESOURCE_LABELS,
  type PermissionAction,
  parsePermissionCode,
} from '../types/permission';
import { ConfirmDialog } from './ui/ConfirmDialog';
import { DataToolbar } from './ui/DataToolbar';
import { ImportModal } from './ui/ImportModal';
import { Modal } from './ui/Modal';
import { Pagination } from './ui/Pagination';

const ROLE_OPTIONS = [
  { value: '', label: '— Không gắn —' },
  { value: 'Admin', label: 'Admin' },
  { value: 'Teacher', label: 'Teacher' },
  { value: 'Student', label: 'Student' },
];

type FormState = {
  code: string;
  name: string;
  description: string;
  level: number;
  isManagement: boolean;
  defaultRoleName: string;
  permissionIds: string[];
};

const emptyForm = (): FormState => ({
  code: '',
  name: '',
  description: '',
  level: 10,
  isManagement: false,
  defaultRoleName: '',
  permissionIds: [],
});

export function PositionManagement() {
  const {
    items: positions, page, q, totalPages, totalCount, loading, error, setPage, setSearch, setError, reload,
  } = usePagedList(positionsApi.getPaged);
  const [catalog, setCatalog] = useState<Permission[]>([]);
  const [modalOpen, setModalOpen] = useState(false);
  const [importOpen, setImportOpen] = useState(false);
  const [editing, setEditing] = useState<Position | null>(null);
  const [form, setForm] = useState<FormState>(emptyForm());
  const [saving, setSaving] = useState(false);
  const [deleteTarget, setDeleteTarget] = useState<Position | null>(null);

  useEffect(() => {
    void permissionsApi.getAll().then(setCatalog).catch(() => setCatalog([]));
  }, []);

  const load = reload;

  const matrix = useMemo(() => {
    const map = new Map<string, Partial<Record<PermissionAction, Permission>>>();
    for (const p of catalog) {
      const parsed = parsePermissionCode(p.code);
      if (!parsed) continue;
      const action = parsed.action as PermissionAction;
      if (!(PERMISSION_ACTIONS as readonly string[]).includes(action)) continue;
      if (!map.has(parsed.resource)) map.set(parsed.resource, {});
      map.get(parsed.resource)![action] = p;
    }
    return [...map.entries()].sort(([a], [b]) => a.localeCompare(b));
  }, [catalog]);

  const selectedCount = form.permissionIds.length;

  const openCreate = () => {
    setEditing(null);
    setForm(emptyForm());
    setModalOpen(true);
  };

  const openEdit = (position: Position) => {
    setEditing(position);
    setForm({
      code: position.code,
      name: position.name,
      description: position.description ?? '',
      level: position.level,
      isManagement: position.isManagement,
      defaultRoleName: position.defaultRoleName ?? '',
      permissionIds: position.permissionIds?.length
        ? [...position.permissionIds]
        : (position.permissions?.map(p => p.id) ?? []),
    });
    setModalOpen(true);
  };

  const togglePermission = (id: string) => {
    setForm(f => ({
      ...f,
      permissionIds: f.permissionIds.includes(id)
        ? f.permissionIds.filter(x => x !== id)
        : [...f.permissionIds, id],
    }));
  };

  const selectAll = () => setForm(f => ({ ...f, permissionIds: catalog.map(p => p.id) }));
  const clearAll = () => setForm(f => ({ ...f, permissionIds: [] }));

  const handleSave = async () => {
    setSaving(true);
    setError(null);
    try {
      const payload = {
        code: form.code,
        name: form.name,
        description: form.description,
        level: form.level,
        isManagement: form.isManagement,
        defaultRoleName: form.defaultRoleName || null,
        permissionIds: form.permissionIds,
      };
      if (editing) {
        await positionsApi.update(editing.id, payload);
      } else {
        const createPayload: CreatePositionRequest = payload;
        await positionsApi.create(createPayload);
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
    await positionsApi.delete(deleteTarget.id);
    setDeleteTarget(null);
    await load();
  };

  return (
    <div>
      {error && !modalOpen && (
        <div className="mb-4 rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
          {error}
        </div>
      )}

      <div className="admin-card">
        <div className="admin-card-body">
          <DataToolbar
            title="Quản lý chức vụ"
            description="Chức vụ nghiệp vụ + quyền mặc định — tài khoản có thể kiêm nhiều chức vụ"
            search={q}
            onSearchChange={setSearch}
            searchPlaceholder="Tìm theo mã, tên..."
            onImport={() => setImportOpen(true)}
            onExport={(format: ExportFormat) => void positionsApi.exportFile(format, q || undefined)}
            onDownloadTemplate={(format: ExportFormat) => void positionsApi.downloadTemplate(format)}
            primaryAction={(
              <button type="button" onClick={openCreate} className="admin-btn-primary">
                <FontAwesomeIcon icon={faPlus} className="h-3.5 w-3.5" />
                Thêm chức vụ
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
              <table className="admin-table w-full min-w-[820px]">
                <thead>
                  <tr>
                    {['Mã', 'Tên chức vụ', 'Cấp', 'QL', 'Role gợi ý', 'Quyền', 'Mô tả', ''].map(h => (
                      <th key={h}>{h}</th>
                    ))}
                  </tr>
                </thead>
                <tbody>
                  {positions.map(p => (
                    <tr
                      key={p.id}
                      className="cursor-pointer transition hover:bg-teal-50/50"
                      onClick={() => openEdit(p)}
                    >
                      <td className="font-mono text-sm font-semibold text-slate-800">{p.code}</td>
                      <td className="font-medium text-slate-800">{p.name}</td>
                      <td>
                        <span className="inline-flex h-6 min-w-[1.5rem] items-center justify-center rounded-md bg-slate-100 px-1.5 text-xs font-bold text-slate-700">
                          {p.level}
                        </span>
                      </td>
                      <td>
                        <span className={`text-xs font-medium ${p.isManagement ? 'text-teal-600' : 'text-slate-400'}`}>
                          {p.isManagement ? 'Có' : 'Không'}
                        </span>
                      </td>
                      <td className="text-xs text-slate-600">{p.defaultRoleName || '—'}</td>
                      <td className="text-xs font-semibold text-slate-600">
                        {p.permissionIds?.length ?? p.permissions?.length ?? 0}
                      </td>
                      <td className="max-w-xs truncate text-sm text-slate-600">{p.description || '—'}</td>
                      <td className="text-right" onClick={e => e.stopPropagation()}>
                        <button onClick={() => openEdit(p)} className="admin-btn-icon mr-1" title="Sửa">
                          <FontAwesomeIcon icon={faPenToSquare} />
                        </button>
                        <button onClick={() => setDeleteTarget(p)} className="admin-btn-icon text-red-500" title="Xóa">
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
        title="Import chức vụ"
        onUpload={async file => {
          const result = await positionsApi.importFile(file);
          await reload();
          return result;
        }}
      />

      <Modal
        open={modalOpen}
        onClose={() => setModalOpen(false)}
        title={editing ? 'Cập nhật chức vụ' : 'Thêm chức vụ mới'}
        description="Gán quyền hạn cho chức vụ — khi gắn vào tài khoản sẽ cộng dồn với quyền Role"
        size="xl"
      >
        <div className="space-y-4">
          {error && modalOpen && (
            <div className="rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
              {error}
            </div>
          )}

          <div className="grid gap-3 sm:grid-cols-2">
            <div>
              <label className="admin-label">Mã chức vụ</label>
              <input
                className="admin-input font-mono"
                value={form.code}
                onChange={e => setForm(f => ({ ...f, code: e.target.value.toUpperCase() }))}
                placeholder="DIRECTOR"
              />
            </div>
            <div>
              <label className="admin-label">Tên chức vụ</label>
              <input
                className="admin-input"
                value={form.name}
                onChange={e => setForm(f => ({ ...f, name: e.target.value }))}
                placeholder="Giám đốc"
              />
            </div>
            <div>
              <label className="admin-label">Cấp bậc (Level)</label>
              <input
                type="number"
                className="admin-input"
                value={form.level}
                onChange={e => setForm(f => ({ ...f, level: Number(e.target.value) || 0 }))}
              />
              <p className="mt-1 text-[11px] text-slate-400">Số nhỏ hơn = cấp cao hơn (vd: Giám đốc = 1)</p>
            </div>
            <div>
              <label className="admin-label">Role gợi ý (DefaultRoleName)</label>
              <select
                className="admin-input"
                value={form.defaultRoleName}
                onChange={e => setForm(f => ({ ...f, defaultRoleName: e.target.value }))}
              >
                {ROLE_OPTIONS.map(o => (
                  <option key={o.value || 'none'} value={o.value}>{o.label}</option>
                ))}
              </select>
            </div>
            <div className="flex items-end pb-1 sm:col-span-2">
              <label className="flex items-center gap-2 text-sm text-slate-600">
                <input
                  type="checkbox"
                  checked={form.isManagement}
                  onChange={e => setForm(f => ({ ...f, isManagement: e.target.checked }))}
                />
                Chức vụ quản lý (IsManagement)
              </label>
            </div>
          </div>

          <div>
            <label className="admin-label">Mô tả</label>
            <input
              className="admin-input"
              value={form.description}
              onChange={e => setForm(f => ({ ...f, description: e.target.value }))}
            />
          </div>

          <div className="rounded-xl border border-slate-200 bg-slate-50/80 p-4">
            <div className="mb-3 flex flex-wrap items-center justify-between gap-2">
              <div>
                <h3 className="flex items-center gap-2 text-sm font-semibold text-slate-800">
                  <FontAwesomeIcon icon={faKey} className="text-amber-600" />
                  Quyền hạn theo chức vụ
                </h3>
                <p className="mt-0.5 text-xs text-slate-400">
                  Đã chọn <span className="font-semibold text-slate-600">{selectedCount}</span> / {catalog.length}
                </p>
              </div>
              <div className="flex flex-wrap gap-2">
                <button type="button" className="admin-btn-secondary text-xs" onClick={selectAll}>Chọn hết</button>
                <button type="button" className="admin-btn-secondary text-xs" onClick={clearAll}>Bỏ hết</button>
              </div>
            </div>

            {matrix.length === 0 ? (
              <p className="py-6 text-center text-sm text-slate-400">Chưa có quyền trong catalog</p>
            ) : (
              <div className="overflow-x-auto">
                <table className="w-full min-w-[560px] text-left text-xs">
                  <thead>
                    <tr className="border-b border-slate-200 text-slate-500">
                      <th className="py-2 pr-2 font-medium">Tài nguyên</th>
                      {PERMISSION_ACTIONS.map(a => (
                        <th key={a} className="px-1 py-2 text-center font-medium">{ACTION_LABELS[a]}</th>
                      ))}
                    </tr>
                  </thead>
                  <tbody>
                    {matrix.map(([resource, actions]) => (
                      <tr key={resource} className="border-b border-slate-100">
                        <td className="py-2 pr-2 font-medium text-slate-700">
                          {RESOURCE_LABELS[resource] ?? resource}
                        </td>
                        {PERMISSION_ACTIONS.map(action => {
                          const perm = actions[action];
                          if (!perm) {
                            return <td key={action} className="px-1 py-2 text-center text-slate-300">—</td>;
                          }
                          const checked = form.permissionIds.includes(perm.id);
                          return (
                            <td key={action} className="px-1 py-2 text-center">
                              <input
                                type="checkbox"
                                checked={checked}
                                onChange={() => togglePermission(perm.id)}
                                title={perm.code}
                              />
                            </td>
                          );
                        })}
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>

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
        title="Xóa chức vụ"
        message={`Xóa chức vụ "${deleteTarget?.name}" (${deleteTarget?.code})?`}
        confirmText="Xóa"
        variant="danger"
      />
    </div>
  );
}
