import { useEffect, useMemo, useState } from 'react';
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import {
  faKey,
  faPenToSquare,
  faPlus,
  faSpinner,
  faTrash,
  faUserTag,
} from '@fortawesome/free-solid-svg-icons';
import { usePagedList } from '../hooks/usePagedList';
import { permissionsApi, type Permission } from '../services/permissionsApi';
import { rolesApi, type CreateRoleRequest, type Role } from '../services/rolesApi';
import type { ExportFormat } from '../types/paging';
import {
  ACTION_LABELS,
  PERMISSION_ACTIONS,
  RESOURCE_LABELS,
  type PermissionAction,
  parsePermissionCode,
  permissionCode,
} from '../types/permission';
import { ConfirmDialog } from './ui/ConfirmDialog';
import { DataToolbar } from './ui/DataToolbar';
import { ImportModal } from './ui/ImportModal';
import { Modal } from './ui/Modal';
import { Pagination } from './ui/Pagination';

const BUILT_IN_ROLES = new Set(['Admin', 'Teacher', 'Student']);

type FormState = {
  name: string;
  description: string;
  isActive: boolean;
  permissionIds: string[];
};

const emptyForm = (): FormState => ({
  name: '',
  description: '',
  isActive: true,
  permissionIds: [],
});

export function RoleManagement() {
  const {
    items: roles, page, q, totalPages, totalCount, loading, error, setPage, setSearch, setError, reload,
  } = usePagedList(rolesApi.getPaged);
  const [catalog, setCatalog] = useState<Permission[]>([]);
  const [modalOpen, setModalOpen] = useState(false);
  const [importOpen, setImportOpen] = useState(false);
  const [editing, setEditing] = useState<Role | null>(null);
  const [form, setForm] = useState<FormState>(emptyForm());
  const [saving, setSaving] = useState(false);
  const [deleteTarget, setDeleteTarget] = useState<Role | null>(null);

  useEffect(() => {
    void permissionsApi.getAll().then(setCatalog).catch(() => setCatalog([]));
  }, []);

  const load = reload;

  /** resource -> action -> permission */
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

  const otherPermissions = useMemo(
    () => catalog.filter(p => {
      const parsed = parsePermissionCode(p.code);
      return !parsed || !(PERMISSION_ACTIONS as readonly string[]).includes(parsed.action);
    }),
    [catalog],
  );

  const selectedCount = form.permissionIds.length;

  const openCreate = () => {
    setEditing(null);
    setForm(emptyForm());
    setModalOpen(true);
  };

  const openEdit = (role: Role) => {
    setEditing(role);
    setForm({
      name: role.name,
      description: role.description,
      isActive: role.isActive,
      permissionIds: [...(role.permissionIds ?? [])],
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

  const setActionColumn = (action: PermissionAction, on: boolean) => {
    setForm(f => {
      const set = new Set(f.permissionIds);
      for (const [, actions] of matrix) {
        const p = actions[action];
        if (!p) continue;
        if (on) set.add(p.id);
        else set.delete(p.id);
      }
      return { ...f, permissionIds: [...set] };
    });
  };

  const setResourceRow = (resource: string, on: boolean) => {
    setForm(f => {
      const set = new Set(f.permissionIds);
      const row = matrix.find(([r]) => r === resource)?.[1];
      if (!row) return f;
      for (const action of PERMISSION_ACTIONS) {
        const p = row[action];
        if (!p) continue;
        if (on) set.add(p.id);
        else set.delete(p.id);
      }
      return { ...f, permissionIds: [...set] };
    });
  };

  const selectAll = () => setForm(f => ({ ...f, permissionIds: catalog.map(p => p.id) }));
  const clearAll = () => setForm(f => ({ ...f, permissionIds: [] }));

  const handleSave = async () => {
    setSaving(true);
    setError(null);
    try {
      if (editing) {
        await rolesApi.update(editing.id, {
          name: BUILT_IN_ROLES.has(editing.name) ? undefined : form.name,
          description: form.description,
          isActive: form.isActive,
          permissionIds: form.permissionIds,
        });
      } else {
        const payload: CreateRoleRequest = {
          name: form.name,
          description: form.description,
          permissionIds: form.permissionIds,
        };
        await rolesApi.create(payload);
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
    await rolesApi.delete(deleteTarget.id);
    setDeleteTarget(null);
    await load();
  };

  const actionSummary = (role: Role) => {
    const counts: Record<PermissionAction, number> = {
      VIEW: 0, CREATE: 0, UPDATE: 0, DELETE: 0,
    };
    for (const p of role.permissions ?? []) {
      const parsed = parsePermissionCode(p.code);
      if (parsed && (PERMISSION_ACTIONS as readonly string[]).includes(parsed.action)) {
        counts[parsed.action as PermissionAction]++;
      }
    }
    return counts;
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
            title="Quản lý vai trò"
            description="Nhấn vào vai trò để chọn quyền: Xem · Thêm · Sửa · Xóa"
            search={q}
            onSearchChange={setSearch}
            searchPlaceholder="Tìm theo tên, mô tả..."
            onImport={() => setImportOpen(true)}
            onExport={(format: ExportFormat) => void rolesApi.exportFile(format, q || undefined)}
            onDownloadTemplate={(format: ExportFormat) => void rolesApi.downloadTemplate(format)}
            primaryAction={(
              <button type="button" onClick={openCreate} className="admin-btn-primary">
                <FontAwesomeIcon icon={faPlus} className="h-3.5 w-3.5" />
                Thêm vai trò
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
              <table className="admin-table w-full min-w-[720px]">
                <thead>
                  <tr>
                    {['Tên vai trò', 'Mô tả', 'Xem', 'Thêm', 'Sửa', 'Xóa', 'Trạng thái', ''].map(h => (
                      <th key={h}>{h}</th>
                    ))}
                  </tr>
                </thead>
                <tbody>
                  {roles.map(r => {
                    const counts = actionSummary(r);
                    return (
                      <tr
                        key={r.id}
                        className="cursor-pointer transition hover:bg-violet-50/60"
                        onClick={() => openEdit(r)}
                        title="Nhấn để gán quyền Xem / Thêm / Sửa / Xóa"
                      >
                        <td>
                          <p className="font-medium text-slate-800">{r.name}</p>
                          {BUILT_IN_ROLES.has(r.name) && (
                            <span className="text-xs text-slate-400">Hệ thống</span>
                          )}
                        </td>
                        <td className="text-sm text-slate-600">{r.description || '—'}</td>
                        {PERMISSION_ACTIONS.map(action => (
                          <td key={action} className="text-center text-xs font-semibold text-slate-600">
                            {counts[action] || '—'}
                          </td>
                        ))}
                        <td>
                          <span className={`text-xs font-medium ${r.isActive ? 'text-emerald-600' : 'text-slate-400'}`}>
                            {r.isActive ? 'Hoạt động' : 'Vô hiệu'}
                          </span>
                        </td>
                        <td className="text-right" onClick={e => e.stopPropagation()}>
                          <button onClick={() => openEdit(r)} className="admin-btn-icon mr-1" title="Sửa / gán quyền">
                            <FontAwesomeIcon icon={faPenToSquare} />
                          </button>
                          {!BUILT_IN_ROLES.has(r.name) && (
                            <button onClick={() => setDeleteTarget(r)} className="admin-btn-icon text-red-500" title="Xóa">
                              <FontAwesomeIcon icon={faTrash} />
                            </button>
                          )}
                        </td>
                      </tr>
                    );
                  })}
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
        title="Import vai trò"
        onUpload={async file => {
          const result = await rolesApi.importFile(file);
          await reload();
          return result;
        }}
      />

      <Modal
        open={modalOpen}
        onClose={() => setModalOpen(false)}
        title={editing ? `Cập nhật vai trò · ${editing.name}` : 'Thêm vai trò mới'}
        description="Chọn quyền hạn theo thao tác: Xem, Thêm, Sửa (cập nhật), Xóa"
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
              <label className="admin-label">Tên vai trò</label>
              <input
                className="admin-input"
                value={form.name}
                disabled={editing !== null && BUILT_IN_ROLES.has(editing.name)}
                onChange={e => setForm(f => ({ ...f, name: e.target.value }))}
              />
            </div>
            <div>
              <label className="admin-label">Mô tả</label>
              <input
                className="admin-input"
                value={form.description}
                onChange={e => setForm(f => ({ ...f, description: e.target.value }))}
              />
            </div>
          </div>

          {editing && (
            <label className="flex items-center gap-2 text-sm text-slate-600">
              <input
                type="checkbox"
                checked={form.isActive}
                onChange={e => setForm(f => ({ ...f, isActive: e.target.checked }))}
              />
              Vai trò đang hoạt động
            </label>
          )}

          <div className="rounded-xl border border-slate-200 bg-slate-50/80 p-4">
            <div className="mb-3 flex flex-wrap items-center justify-between gap-2">
              <div>
                <h3 className="flex items-center gap-2 text-sm font-semibold text-slate-800">
                  <FontAwesomeIcon icon={faKey} className="text-amber-600" />
                  Ma trận quyền hạn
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
              <p className="py-6 text-center text-sm text-slate-400">
                Chưa có permission chuẩn RESOURCE.ACTION — khởi động lại PermissionsService để seed
              </p>
            ) : (
              <div className="overflow-x-auto rounded-lg border border-slate-200 bg-white">
                <table className="w-full min-w-[560px] text-sm">
                  <thead>
                    <tr className="border-b border-slate-100 bg-slate-50 text-left text-xs uppercase tracking-wide text-slate-500">
                      <th className="px-3 py-2.5 font-semibold">Phân hệ</th>
                      {PERMISSION_ACTIONS.map(action => (
                        <th key={action} className="px-2 py-2.5 text-center font-semibold">
                          <button
                            type="button"
                            className="hover:text-violet-600"
                            title={`Bật/tắt cột ${ACTION_LABELS[action]}`}
                            onClick={() => {
                              const ids = matrix
                                .map(([, row]) => row[action]?.id)
                                .filter(Boolean) as string[];
                              const allOn = ids.every(id => form.permissionIds.includes(id));
                              setActionColumn(action, !allOn);
                            }}
                          >
                            {ACTION_LABELS[action]}
                          </button>
                        </th>
                      ))}
                      <th className="px-2 py-2.5 text-center font-semibold">Cả dòng</th>
                    </tr>
                  </thead>
                  <tbody>
                    {matrix.map(([resource, actions]) => {
                      const rowIds = PERMISSION_ACTIONS
                        .map(a => actions[a]?.id)
                        .filter(Boolean) as string[];
                      const rowAllOn = rowIds.length > 0 && rowIds.every(id => form.permissionIds.includes(id));
                      const label = RESOURCE_LABELS[resource as keyof typeof RESOURCE_LABELS] ?? resource;
                      return (
                        <tr key={resource} className="border-b border-slate-50 last:border-0">
                          <td className="px-3 py-2.5">
                            <p className="font-medium text-slate-800">{label}</p>
                            <p className="font-mono text-[10px] text-slate-400">{resource}</p>
                          </td>
                          {PERMISSION_ACTIONS.map(action => {
                            const p = actions[action];
                            if (!p) {
                              return (
                                <td key={action} className="px-2 py-2 text-center text-slate-300">—</td>
                              );
                            }
                            const checked = form.permissionIds.includes(p.id);
                            return (
                              <td key={action} className="px-2 py-2 text-center">
                                <label
                                  className={`inline-flex cursor-pointer flex-col items-center gap-1 rounded-lg px-2 py-1.5 ${
                                    checked ? 'bg-amber-50 ring-1 ring-amber-100' : 'hover:bg-slate-50'
                                  }`}
                                  title={permissionCode(resource, action)}
                                >
                                  <input
                                    type="checkbox"
                                    checked={checked}
                                    onChange={() => togglePermission(p.id)}
                                  />
                                  <span className="font-mono text-[9px] text-slate-400">{action}</span>
                                </label>
                              </td>
                            );
                          })}
                          <td className="px-2 py-2 text-center">
                            <input
                              type="checkbox"
                              checked={rowAllOn}
                              onChange={() => setResourceRow(resource, !rowAllOn)}
                              title="Chọn/bỏ cả dòng"
                            />
                          </td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>
              </div>
            )}

            {otherPermissions.length > 0 && (
              <div className="mt-4">
                <p className="mb-2 text-xs font-semibold uppercase tracking-wide text-slate-400">
                  Permission khác
                </p>
                <div className="max-h-32 space-y-1 overflow-y-auto rounded-lg border border-slate-200 bg-white p-2">
                  {otherPermissions.map(p => (
                    <label key={p.id} className="flex cursor-pointer items-center gap-2 rounded px-2 py-1.5 text-sm hover:bg-slate-50">
                      <input
                        type="checkbox"
                        checked={form.permissionIds.includes(p.id)}
                        onChange={() => togglePermission(p.id)}
                      />
                      <span className="font-mono text-xs font-semibold">{p.code}</span>
                      <span className="text-xs text-slate-500">{p.description}</span>
                    </label>
                  ))}
                </div>
              </div>
            )}
          </div>

          <div className="flex justify-end gap-2 pt-2">
            <button onClick={() => setModalOpen(false)} className="admin-btn-secondary">Hủy</button>
            <button onClick={() => void handleSave()} disabled={saving} className="admin-btn-primary">
              {saving ? 'Đang lưu...' : 'Lưu vai trò & quyền'}
            </button>
          </div>
        </div>
      </Modal>

      <ConfirmDialog
        open={deleteTarget !== null}
        onClose={() => setDeleteTarget(null)}
        onConfirm={handleDelete}
        title="Xóa vai trò"
        message={`Xóa vai trò "${deleteTarget?.name}"? Các permission đã gán cũng sẽ bị gỡ.`}
        confirmText="Xóa"
        variant="danger"
      />
    </div>
  );
}
