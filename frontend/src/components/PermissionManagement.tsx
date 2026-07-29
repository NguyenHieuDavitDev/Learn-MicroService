import { useEffect, useMemo, useState } from 'react';
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import {
  faKey,
  faPenToSquare,
  faPlus,
  faSpinner,
  faTrash,
} from '@fortawesome/free-solid-svg-icons';
import { usePagedList } from '../hooks/usePagedList';
import { permissionsApi, type CreatePermissionRequest, type Permission } from '../services/permissionsApi';
import type { ExportFormat } from '../types/paging';
import {
  ACTION_LABELS,
  PERMISSION_ACTIONS,
  PERMISSION_RESOURCES,
  RESOURCE_LABELS,
  type PermissionAction,
  type PermissionResource,
  parsePermissionCode,
  permissionCode,
} from '../types/permission';
import { ConfirmDialog } from './ui/ConfirmDialog';
import { DataToolbar } from './ui/DataToolbar';
import { ImportModal } from './ui/ImportModal';
import { Modal } from './ui/Modal';
import { Pagination } from './ui/Pagination';

type FormState = {
  resource: PermissionResource | string;
  action: PermissionAction | string;
  description: string;
  customCode: string;
  useCustom: boolean;
};

const emptyForm = (): FormState => ({
  resource: 'STUDENT',
  action: 'VIEW',
  description: '',
  customCode: '',
  useCustom: false,
});

function buildDescription(resource: string, action: string): string {
  const resLabel = RESOURCE_LABELS[resource as PermissionResource] ?? resource;
  const actLabel = ACTION_LABELS[action as PermissionAction] ?? action;
  return `${actLabel} ${resLabel.toLowerCase()}`;
}

export function PermissionManagement() {
  const {
    items: permissions, page, q, totalPages, totalCount, loading, error, setPage, setSearch, setError, reload,
  } = usePagedList(permissionsApi.getPaged);
  const [modalOpen, setModalOpen] = useState(false);
  const [importOpen, setImportOpen] = useState(false);
  const [editing, setEditing] = useState<Permission | null>(null);
  const [form, setForm] = useState<FormState>(emptyForm());
  const [saving, setSaving] = useState(false);
  const [deleteTarget, setDeleteTarget] = useState<Permission | null>(null);

  const load = reload;

  const grouped = useMemo(() => {
    const map = new Map<string, Permission[]>();
    for (const p of permissions) {
      const parsed = parsePermissionCode(p.code);
      const key = parsed?.resource ?? 'OTHER';
      if (!map.has(key)) map.set(key, []);
      map.get(key)!.push(p);
    }
    return [...map.entries()].sort(([a], [b]) => a.localeCompare(b));
  }, [permissions]);

  const resolvedCode = form.useCustom
    ? form.customCode.trim().toUpperCase()
    : permissionCode(form.resource, form.action);

  const openCreate = () => {
    setEditing(null);
    setForm(emptyForm());
    setModalOpen(true);
  };

  const openEdit = (permission: Permission) => {
    setEditing(permission);
    const parsed = parsePermissionCode(permission.code);
    if (parsed && (PERMISSION_ACTIONS as readonly string[]).includes(parsed.action)
      && (PERMISSION_RESOURCES as readonly string[]).includes(parsed.resource)) {
      setForm({
        resource: parsed.resource as PermissionResource,
        action: parsed.action as PermissionAction,
        description: permission.description,
        customCode: permission.code,
        useCustom: false,
      });
    } else {
      setForm({
        ...emptyForm(),
        useCustom: true,
        customCode: permission.code,
        description: permission.description,
      });
    }
    setModalOpen(true);
  };

  const handleSave = async () => {
    setSaving(true);
    setError(null);
    try {
      const code = resolvedCode;
      const description = form.description.trim()
        || (!form.useCustom ? buildDescription(form.resource, form.action) : '');
      if (editing) {
        await permissionsApi.update(editing.id, { code, description });
      } else {
        const payload: CreatePermissionRequest = { code, description };
        await permissionsApi.create(payload);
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
    await permissionsApi.delete(deleteTarget.id);
    setDeleteTarget(null);
    await load();
  };

  const actionBadge = (code: string) => {
    const parsed = parsePermissionCode(code);
    if (!parsed || !(PERMISSION_ACTIONS as readonly string[]).includes(parsed.action)) {
      return <span className="text-xs text-slate-400">Khác</span>;
    }
    const action = parsed.action as PermissionAction;
    const colors: Record<PermissionAction, string> = {
      VIEW: 'bg-sky-50 text-sky-700 ring-sky-100',
      CREATE: 'bg-emerald-50 text-emerald-700 ring-emerald-100',
      UPDATE: 'bg-amber-50 text-amber-700 ring-amber-100',
      DELETE: 'bg-red-50 text-red-700 ring-red-100',
    };
    return (
      <span className={`inline-flex rounded-md px-1.5 py-0.5 text-[10px] font-bold ring-1 ${colors[action]}`}>
        {ACTION_LABELS[action]}
      </span>
    );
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
            title="Quản lý permission"
            description="Chuẩn RESOURCE.ACTION — Xem · Thêm · Sửa · Xóa"
            search={q}
            onSearchChange={setSearch}
            searchPlaceholder="Tìm theo mã, mô tả..."
            onImport={() => setImportOpen(true)}
            onExport={(format: ExportFormat) => void permissionsApi.exportFile(format, q || undefined)}
            onDownloadTemplate={(format: ExportFormat) => void permissionsApi.downloadTemplate(format)}
            primaryAction={(
              <button type="button" onClick={openCreate} className="admin-btn-primary">
                <FontAwesomeIcon icon={faPlus} className="h-3.5 w-3.5" />
                Thêm permission
              </button>
            )}
          />
          {loading ? (
            <div className="flex justify-center py-16 text-slate-400">
              <FontAwesomeIcon icon={faSpinner} spin className="h-8 w-8" />
            </div>
          ) : (
            <>
            <div className="space-y-6">
              {grouped.map(([resource, items]) => (
                <div key={resource}>
                  <h3 className="mb-2 text-xs font-bold uppercase tracking-wide text-slate-500">
                    {RESOURCE_LABELS[resource as PermissionResource] ?? resource}
                  </h3>
                  <div className="overflow-x-auto rounded-lg border border-slate-200">
                    <table className="admin-table w-full min-w-[560px]">
                      <thead>
                        <tr>
                          {['Mã', 'Thao tác', 'Mô tả', ''].map(h => (
                            <th key={h}>{h}</th>
                          ))}
                        </tr>
                      </thead>
                      <tbody>
                        {items
                          .slice()
                          .sort((a, b) => a.code.localeCompare(b.code))
                          .map(p => (
                            <tr key={p.id}>
                              <td className="font-mono text-sm font-semibold text-slate-800">{p.code}</td>
                              <td>{actionBadge(p.code)}</td>
                              <td className="text-sm text-slate-600">{p.description || '—'}</td>
                              <td className="text-right">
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
                </div>
              ))}
            </div>
            <Pagination page={page} totalPages={totalPages} totalCount={totalCount} onPageChange={setPage} />
            </>
          )}
        </div>
      </div>

      <ImportModal
        open={importOpen}
        onClose={() => setImportOpen(false)}
        title="Import permissions"
        onUpload={async file => {
          const result = await permissionsApi.importFile(file);
          await reload();
          return result;
        }}
      />

      <Modal
        open={modalOpen}
        onClose={() => setModalOpen(false)}
        title={editing ? 'Cập nhật permission' : 'Thêm permission mới'}
        description="Chọn phân hệ + thao tác (Xem / Thêm / Sửa / Xóa) hoặc nhập mã tùy chỉnh"
        size="lg"
      >
        <div className="space-y-4">
          {error && modalOpen && (
            <div className="rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
              {error}
            </div>
          )}

          <label className="flex items-center gap-2 text-sm text-slate-600">
            <input
              type="checkbox"
              checked={form.useCustom}
              onChange={e => setForm(f => ({ ...f, useCustom: e.target.checked }))}
            />
            Nhập mã tùy chỉnh (không theo RESOURCE.ACTION)
          </label>

          {form.useCustom ? (
            <div>
              <label className="admin-label">Mã permission</label>
              <input
                className="admin-input font-mono"
                value={form.customCode}
                onChange={e => setForm(f => ({ ...f, customCode: e.target.value.toUpperCase() }))}
                placeholder="MODULE.CUSTOM"
              />
            </div>
          ) : (
            <div className="grid gap-3 sm:grid-cols-2">
              <div>
                <label className="admin-label">Phân hệ</label>
                <select
                  className="admin-input"
                  value={form.resource}
                  onChange={e => {
                    const resource = e.target.value;
                    setForm(f => ({
                      ...f,
                      resource,
                      description: f.description || buildDescription(resource, f.action),
                    }));
                  }}
                >
                  {PERMISSION_RESOURCES.map(r => (
                    <option key={r} value={r}>{RESOURCE_LABELS[r]} ({r})</option>
                  ))}
                </select>
              </div>
              <div>
                <label className="admin-label">Thao tác</label>
                <select
                  className="admin-input"
                  value={form.action}
                  onChange={e => {
                    const action = e.target.value as PermissionAction;
                    setForm(f => ({
                      ...f,
                      action,
                      description: buildDescription(f.resource, action),
                    }));
                  }}
                >
                  {PERMISSION_ACTIONS.map(a => (
                    <option key={a} value={a}>{ACTION_LABELS[a]} ({a})</option>
                  ))}
                </select>
              </div>
            </div>
          )}

          <div>
            <label className="admin-label">Mã sẽ lưu</label>
            <input className="admin-input font-mono bg-slate-50" value={resolvedCode} readOnly />
          </div>

          <div>
            <label className="admin-label">Mô tả</label>
            <input
              className="admin-input"
              value={form.description}
              onChange={e => setForm(f => ({ ...f, description: e.target.value }))}
              placeholder="VD: Xem học viên"
            />
          </div>

          <div className="flex justify-end gap-2 pt-2">
            <button onClick={() => setModalOpen(false)} className="admin-btn-secondary">Hủy</button>
            <button onClick={() => void handleSave()} disabled={saving || !resolvedCode} className="admin-btn-primary">
              {saving ? 'Đang lưu...' : 'Lưu'}
            </button>
          </div>
        </div>
      </Modal>

      <ConfirmDialog
        open={deleteTarget !== null}
        onClose={() => setDeleteTarget(null)}
        onConfirm={handleDelete}
        title="Xóa permission"
        message={`Xóa permission "${deleteTarget?.code}"?`}
        confirmText="Xóa"
        variant="danger"
      />
    </div>
  );
}
