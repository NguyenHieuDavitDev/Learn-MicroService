import { useCallback, useEffect, useMemo, useState } from 'react';
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import {
  faChevronDown,
  faChevronRight,
  faDiagramProject,
  faList,
  faPenToSquare,
  faPlus,
  faSitemap,
  faSpinner,
  faTrash,
} from '@fortawesome/free-solid-svg-icons';
import { usePagedList } from '../hooks/usePagedList';
import {
  departmentsApi,
  type CreateDepartmentRequest,
  type Department,
  type DepartmentTreeNode,
} from '../services/departmentsApi';
import type { ExportFormat } from '../types/paging';
import { ConfirmDialog } from './ui/ConfirmDialog';
import { DataToolbar } from './ui/DataToolbar';
import { ImportModal } from './ui/ImportModal';
import { Modal } from './ui/Modal';
import { Pagination } from './ui/Pagination';

type ViewMode = 'tree' | 'chart' | 'list';

type FormState = {
  code: string;
  name: string;
  parentId: string;
  phone: string;
  location: string;
};

const emptyForm = (): FormState => ({
  code: '',
  name: '',
  parentId: '',
  phone: '',
  location: '',
});

function collectDescendantIds(node: DepartmentTreeNode): Set<string> {
  const ids = new Set<string>();
  const walk = (n: DepartmentTreeNode) => {
    for (const c of n.children) {
      ids.add(c.id);
      walk(c);
    }
  };
  walk(node);
  return ids;
}

export function DepartmentManagement() {
  const {
    items: flat, page, q, totalPages, totalCount, loading: listLoading, error: listError,
    setPage, setSearch, setError, reload: reloadList,
  } = usePagedList(departmentsApi.getPaged);
  const [tree, setTree] = useState<DepartmentTreeNode[]>([]);
  const [allFlat, setAllFlat] = useState<Department[]>([]);
  const [treeLoading, setTreeLoading] = useState(true);
  const [localError, setLocalError] = useState<string | null>(null);
  const [view, setView] = useState<ViewMode>('tree');
  const [expanded, setExpanded] = useState<Set<string>>(new Set());
  const [modalOpen, setModalOpen] = useState(false);
  const [importOpen, setImportOpen] = useState(false);
  const [editing, setEditing] = useState<Department | null>(null);
  const [form, setForm] = useState<FormState>(emptyForm());
  const [saving, setSaving] = useState(false);
  const [deleteTarget, setDeleteTarget] = useState<Department | null>(null);

  const error = localError ?? listError;

  const loadTree = useCallback(async () => {
    setTreeLoading(true);
    try {
      const [org, list] = await Promise.all([
        departmentsApi.getTree(),
        departmentsApi.getAll(),
      ]);
      setTree(org);
      setAllFlat(list);
      setExpanded(prev => {
        if (prev.size > 0) return prev;
        return new Set(org.map(n => n.id));
      });
    } catch (err) {
      setLocalError(err instanceof Error ? err.message : 'Không thể tải phòng ban');
    } finally {
      setTreeLoading(false);
    }
  }, []);

  useEffect(() => { void loadTree(); }, [loadTree]);

  const load = async () => {
    setLocalError(null);
    setError(null);
    await Promise.all([reloadList(), loadTree()]);
  };

  const loading = view === 'list' ? listLoading : treeLoading;

  const filteredTree = useMemo(() => {
    if (!q.trim()) return tree;
    const needle = q.trim().toLowerCase();
    const filterNodes = (nodes: DepartmentTreeNode[]): DepartmentTreeNode[] =>
      nodes.flatMap(node => {
        const childMatches = filterNodes(node.children);
        const selfMatch = node.name.toLowerCase().includes(needle) || node.code.toLowerCase().includes(needle);
        if (selfMatch || childMatches.length > 0) {
          return [{ ...node, children: childMatches.length > 0 ? childMatches : node.children }];
        }
        return [];
      });
    return filterNodes(tree);
  }, [tree, q]);

  const openCreate = (parentId = '') => {
    setEditing(null);
    setForm({ ...emptyForm(), parentId });
    setModalOpen(true);
  };

  const openEdit = (dept: Department | DepartmentTreeNode) => {
    const flatDept = allFlat.find(d => d.id === dept.id) ?? flat.find(d => d.id === dept.id);
    setEditing(flatDept ?? {
      id: dept.id,
      code: dept.code,
      name: dept.name,
      parentId: dept.parentId,
      phone: dept.phone,
      location: dept.location,
      createdAt: dept.createdAt,
      updatedAt: dept.updatedAt,
      childCount: 'children' in dept ? dept.children.length : 0,
    });
    setForm({
      code: dept.code,
      name: dept.name,
      parentId: dept.parentId ?? '',
      phone: dept.phone ?? '',
      location: dept.location ?? '',
    });
    setModalOpen(true);
  };

  const toggleExpand = (id: string) => {
    setExpanded(prev => {
      const next = new Set(prev);
      if (next.has(id)) next.delete(id);
      else next.add(id);
      return next;
    });
  };

  const handleSave = async () => {
    setSaving(true);
    setLocalError(null);
    setError(null);
    try {
      if (editing) {
        await departmentsApi.update(editing.id, {
          code: form.code,
          name: form.name,
          parentId: form.parentId || null,
          updateParent: true,
          phone: form.phone || null,
          location: form.location || null,
        });
      } else {
        const payload: CreateDepartmentRequest = {
          code: form.code,
          name: form.name,
          parentId: form.parentId || null,
          phone: form.phone || null,
          location: form.location || null,
        };
        await departmentsApi.create(payload);
      }
      setModalOpen(false);
      await load();
    } catch (err) {
      setLocalError(err instanceof Error ? err.message : 'Lưu thất bại');
    } finally {
      setSaving(false);
    }
  };

  const handleDelete = async () => {
    if (!deleteTarget) return;
    await departmentsApi.delete(deleteTarget.id);
    setDeleteTarget(null);
    await load();
  };

  const parentOptions = useMemo(() => {
    if (!editing) return allFlat;
    const node = findNode(tree, editing.id);
    const blocked = node ? collectDescendantIds(node) : new Set<string>();
    blocked.add(editing.id);
    return allFlat.filter(d => !blocked.has(d.id));
  }, [allFlat, tree, editing]);

  const viewToggle = (
    <div className="flex rounded-lg border border-slate-200 bg-white p-0.5">
      {([
        { id: 'tree' as const, label: 'Cây', icon: faSitemap },
        { id: 'chart' as const, label: 'Sơ đồ', icon: faDiagramProject },
        { id: 'list' as const, label: 'Danh sách', icon: faList },
      ]).map(v => (
        <button
          key={v.id}
          type="button"
          onClick={() => setView(v.id)}
          className={`inline-flex items-center gap-1.5 rounded-md px-2.5 py-1.5 text-xs font-medium transition ${
            view === v.id ? 'bg-cyan-50 text-cyan-700' : 'text-slate-500 hover:bg-slate-50'
          }`}
        >
          <FontAwesomeIcon icon={v.icon} className="h-3 w-3" />
          {v.label}
        </button>
      ))}
    </div>
  );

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
            title="Quản lý phòng ban"
            description="Cấu trúc cây · sơ đồ tổ chức · nền tảng phân quyền / báo cáo theo phòng ban"
            search={q}
            onSearchChange={setSearch}
            searchPlaceholder="Tìm theo mã, tên phòng ban..."
            filters={viewToggle}
            onImport={() => setImportOpen(true)}
            onExport={(format: ExportFormat) => void departmentsApi.exportFile(format, q || undefined)}
            onDownloadTemplate={(format: ExportFormat) => void departmentsApi.downloadTemplate(format)}
            primaryAction={(
              <button type="button" onClick={() => openCreate()} className="admin-btn-primary">
                <FontAwesomeIcon icon={faPlus} className="h-3.5 w-3.5" />
                Thêm phòng ban
              </button>
            )}
          />
          {loading ? (
            <div className="flex justify-center py-16 text-slate-400">
              <FontAwesomeIcon icon={faSpinner} spin className="h-8 w-8" />
            </div>
          ) : tree.length === 0 && flat.length === 0 ? (
            <p className="py-12 text-center text-sm text-slate-400">Chưa có phòng ban</p>
          ) : view === 'list' ? (
            <>
              <ListView
                departments={flat}
                onEdit={openEdit}
                onDelete={setDeleteTarget}
                onAddChild={id => openCreate(id)}
              />
              <Pagination page={page} totalPages={totalPages} totalCount={totalCount} onPageChange={setPage} />
            </>
          ) : view === 'chart' ? (
            <div className="overflow-x-auto py-4">
              <div className="inline-flex min-w-full flex-col items-center gap-6">
                {filteredTree.map(node => (
                  <OrgNode
                    key={node.id}
                    node={node}
                    onEdit={openEdit}
                    onAddChild={id => openCreate(id)}
                  />
                ))}
              </div>
            </div>
          ) : (
            <div className="space-y-1 py-2">
              {filteredTree.map(node => (
                <TreeRow
                  key={node.id}
                  node={node}
                  depth={0}
                  expanded={expanded}
                  onToggle={toggleExpand}
                  onEdit={openEdit}
                  onDelete={d => setDeleteTarget({
                    id: d.id,
                    code: d.code,
                    name: d.name,
                    parentId: d.parentId,
                    phone: d.phone,
                    location: d.location,
                    createdAt: d.createdAt,
                    updatedAt: d.updatedAt,
                    childCount: d.children.length,
                  })}
                  onAddChild={id => openCreate(id)}
                />
              ))}
            </div>
          )}
        </div>
      </div>

      <ImportModal
        open={importOpen}
        onClose={() => setImportOpen(false)}
        title="Import phòng ban"
        onUpload={async file => {
          const result = await departmentsApi.importFile(file);
          await load();
          return result;
        }}
      />

      <Modal
        open={modalOpen}
        onClose={() => setModalOpen(false)}
        title={editing ? 'Cập nhật phòng ban' : 'Thêm phòng ban mới'}
        description="ParentId tạo cấu trúc cây cho sơ đồ tổ chức"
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
              <label className="admin-label">Mã phòng</label>
              <input
                className="admin-input font-mono"
                value={form.code}
                onChange={e => setForm(f => ({ ...f, code: e.target.value.toUpperCase() }))}
                placeholder="ACADEMIC"
              />
            </div>
            <div>
              <label className="admin-label">Tên phòng</label>
              <input
                className="admin-input"
                value={form.name}
                onChange={e => setForm(f => ({ ...f, name: e.target.value }))}
                placeholder="Phòng Đào tạo"
              />
            </div>
            <div className="sm:col-span-2">
              <label className="admin-label">Phòng cha (Parent)</label>
              <select
                className="admin-input"
                value={form.parentId}
                onChange={e => setForm(f => ({ ...f, parentId: e.target.value }))}
              >
                <option value="">— Gốc (không có phòng cha) —</option>
                {parentOptions.map(d => (
                  <option key={d.id} value={d.id}>{d.name} ({d.code})</option>
                ))}
              </select>
            </div>
            <div>
              <label className="admin-label">Số điện thoại</label>
              <input
                className="admin-input"
                value={form.phone}
                onChange={e => setForm(f => ({ ...f, phone: e.target.value }))}
              />
            </div>
            <div>
              <label className="admin-label">Vị trí</label>
              <input
                className="admin-input"
                value={form.location}
                onChange={e => setForm(f => ({ ...f, location: e.target.value }))}
                placeholder="Tầng 3"
              />
            </div>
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
        title="Xóa phòng ban"
        message={`Xóa phòng ban "${deleteTarget?.name}"? Phòng còn phòng con sẽ không xóa được.`}
        confirmText="Xóa"
        variant="danger"
      />
    </div>
  );
}

function findNode(nodes: DepartmentTreeNode[], id: string): DepartmentTreeNode | null {
  for (const n of nodes) {
    if (n.id === id) return n;
    const found = findNode(n.children, id);
    if (found) return found;
  }
  return null;
}

function TreeRow({
  node,
  depth,
  expanded,
  onToggle,
  onEdit,
  onDelete,
  onAddChild,
}: {
  node: DepartmentTreeNode;
  depth: number;
  expanded: Set<string>;
  onToggle: (id: string) => void;
  onEdit: (n: DepartmentTreeNode) => void;
  onDelete: (n: DepartmentTreeNode) => void;
  onAddChild: (parentId: string) => void;
}) {
  const hasChildren = node.children.length > 0;
  const isOpen = expanded.has(node.id);

  return (
    <div>
      <div
        className="group flex items-center gap-2 rounded-lg px-2 py-2 hover:bg-cyan-50/60"
        style={{ paddingLeft: 8 + depth * 20 }}
      >
        <button
          type="button"
          className="flex h-6 w-6 items-center justify-center text-slate-400"
          onClick={() => hasChildren && onToggle(node.id)}
          disabled={!hasChildren}
        >
          {hasChildren ? (
            <FontAwesomeIcon icon={isOpen ? faChevronDown : faChevronRight} className="h-3 w-3" />
          ) : (
            <span className="h-1.5 w-1.5 rounded-full bg-slate-300" />
          )}
        </button>
        <button type="button" className="min-w-0 flex-1 text-left" onClick={() => onEdit(node)}>
          <span className="font-medium text-slate-800">{node.name}</span>
          <span className="ml-2 font-mono text-[11px] text-slate-400">{node.code}</span>
          {node.location && (
            <span className="ml-2 text-[11px] text-slate-400">· {node.location}</span>
          )}
        </button>
        <div className="flex opacity-0 transition group-hover:opacity-100">
          <button type="button" className="admin-btn-icon" title="Thêm phòng con" onClick={() => onAddChild(node.id)}>
            <FontAwesomeIcon icon={faPlus} />
          </button>
          <button type="button" className="admin-btn-icon" title="Sửa" onClick={() => onEdit(node)}>
            <FontAwesomeIcon icon={faPenToSquare} />
          </button>
          <button type="button" className="admin-btn-icon text-red-500" title="Xóa" onClick={() => onDelete(node)}>
            <FontAwesomeIcon icon={faTrash} />
          </button>
        </div>
      </div>
      {hasChildren && isOpen && node.children.map(child => (
        <TreeRow
          key={child.id}
          node={child}
          depth={depth + 1}
          expanded={expanded}
          onToggle={onToggle}
          onEdit={onEdit}
          onDelete={onDelete}
          onAddChild={onAddChild}
        />
      ))}
    </div>
  );
}

function OrgNode({
  node,
  onEdit,
  onAddChild,
}: {
  node: DepartmentTreeNode;
  onEdit: (n: DepartmentTreeNode) => void;
  onAddChild: (parentId: string) => void;
}) {
  return (
    <div className="flex flex-col items-center">
      <div
        className="group relative min-w-[160px] max-w-[220px] cursor-pointer rounded-xl border border-cyan-100 bg-white px-4 py-3 text-center shadow-sm ring-1 ring-slate-100 transition hover:border-cyan-300 hover:shadow-md"
        onClick={() => onEdit(node)}
      >
        <p className="text-sm font-bold text-slate-800">{node.name}</p>
        <p className="mt-0.5 font-mono text-[10px] text-cyan-600">{node.code}</p>
        {node.location && <p className="mt-1 text-[11px] text-slate-400">{node.location}</p>}
        <button
          type="button"
          className="absolute -right-2 -top-2 hidden h-6 w-6 items-center justify-center rounded-full bg-cyan-600 text-white shadow group-hover:flex"
          title="Thêm phòng con"
          onClick={e => { e.stopPropagation(); onAddChild(node.id); }}
        >
          <FontAwesomeIcon icon={faPlus} className="h-2.5 w-2.5" />
        </button>
      </div>
      {node.children.length > 0 && (
        <>
          <div className="h-4 w-px bg-slate-200" />
          <div className="flex items-start gap-4">
            {node.children.map((child, i) => (
              <div key={child.id} className="relative flex flex-col items-center">
                {node.children.length > 1 && (
                  <div
                    className={`absolute top-0 h-px bg-slate-200 ${
                      i === 0 ? 'left-1/2 right-0' : i === node.children.length - 1 ? 'left-0 right-1/2' : 'left-0 right-0'
                    }`}
                  />
                )}
                <div className="h-4 w-px bg-slate-200" />
                <OrgNode node={child} onEdit={onEdit} onAddChild={onAddChild} />
              </div>
            ))}
          </div>
        </>
      )}
    </div>
  );
}

function ListView({
  departments,
  onEdit,
  onDelete,
  onAddChild,
}: {
  departments: Department[];
  onEdit: (d: Department) => void;
  onDelete: (d: Department) => void;
  onAddChild: (parentId: string) => void;
}) {
  return (
    <div className="overflow-x-auto rounded-lg border border-slate-200">
      <table className="admin-table w-full min-w-[720px]">
        <thead>
          <tr>
            {['Mã', 'Tên phòng', 'Phòng cha', 'Điện thoại', 'Vị trí', 'Con', ''].map(h => (
              <th key={h}>{h}</th>
            ))}
          </tr>
        </thead>
        <tbody>
          {departments.map(d => (
            <tr key={d.id} className="cursor-pointer hover:bg-cyan-50/40" onClick={() => onEdit(d)}>
              <td className="font-mono text-sm font-semibold">{d.code}</td>
              <td className="font-medium text-slate-800">{d.name}</td>
              <td className="text-sm text-slate-500">{d.parentName ?? '—'}</td>
              <td className="text-sm text-slate-600">{d.phone ?? '—'}</td>
              <td className="text-sm text-slate-600">{d.location ?? '—'}</td>
              <td className="text-xs font-semibold text-slate-500">{d.childCount}</td>
              <td className="text-right" onClick={e => e.stopPropagation()}>
                <button className="admin-btn-icon" title="Thêm con" onClick={() => onAddChild(d.id)}>
                  <FontAwesomeIcon icon={faPlus} />
                </button>
                <button className="admin-btn-icon" title="Sửa" onClick={() => onEdit(d)}>
                  <FontAwesomeIcon icon={faPenToSquare} />
                </button>
                <button className="admin-btn-icon text-red-500" title="Xóa" onClick={() => onDelete(d)}>
                  <FontAwesomeIcon icon={faTrash} />
                </button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
