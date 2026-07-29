import { useEffect, useMemo, useState } from 'react';
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import {
  faComments,
  faPenToSquare,
  faPlus,
  faSpinner,
  faStar,
  faTrash,
} from '@fortawesome/free-solid-svg-icons';
import { usePagedList } from '../hooks/usePagedList';
import {
  QA_CATEGORIES,
  QA_STATUSES,
  qaApi,
  type QaItem,
  type SaveQaRequest,
} from '../services/qaApi';
import { userProfilesApi } from '../services/userProfilesApi';
import type { ExportFormat } from '../types/paging';
import type { UserProfile } from '../types/userProfile';
import { ConfirmDialog } from './ui/ConfirmDialog';
import { DataToolbar } from './ui/DataToolbar';
import { ImportModal } from './ui/ImportModal';
import { Modal } from './ui/Modal';
import { Pagination } from './ui/Pagination';

type FormState = {
  askerId: string;
  responderId: string;
  question: string;
  answer: string;
  category: number;
  status: number;
  sortOrder: string;
  isFeatured: boolean;
  isPublic: boolean;
  tags: string;
  note: string;
};

const emptyForm = (): FormState => ({
  askerId: '',
  responderId: '',
  question: '',
  answer: '',
  category: 1,
  status: 1,
  sortOrder: '0',
  isFeatured: false,
  isPublic: true,
  tags: '',
  note: '',
});

function statusBadgeClass(status: number) {
  switch (status) {
    case 2: return 'bg-blue-100 text-blue-800';
    case 3: return 'bg-emerald-100 text-emerald-800';
    case 4: return 'bg-slate-100 text-slate-600';
    default: return 'bg-amber-100 text-amber-800';
  }
}

export function QaManagement() {
  const [categoryFilter, setCategoryFilter] = useState<number | 'all'>('all');
  const [statusFilter, setStatusFilter] = useState<number | 'all'>('all');
  const [featuredOnly, setFeaturedOnly] = useState(false);

  const listFilters = useMemo(() => {
    const filters: { category?: number; status?: number; isFeatured?: boolean } = {};
    if (categoryFilter !== 'all') filters.category = categoryFilter;
    if (statusFilter !== 'all') filters.status = statusFilter;
    if (featuredOnly) filters.isFeatured = true;
    return Object.keys(filters).length ? filters : undefined;
  }, [categoryFilter, statusFilter, featuredOnly]);

  const {
    items, page, q, totalPages, totalCount, loading, error,
    setPage, setSearch, setError, reload,
  } = usePagedList(qaApi.getPaged, 20, listFilters);

  const [profiles, setProfiles] = useState<UserProfile[]>([]);
  const [modalOpen, setModalOpen] = useState(false);
  const [importOpen, setImportOpen] = useState(false);
  const [editing, setEditing] = useState<QaItem | null>(null);
  const [form, setForm] = useState<FormState>(emptyForm());
  const [saving, setSaving] = useState(false);
  const [deleteTarget, setDeleteTarget] = useState<QaItem | null>(null);

  useEffect(() => {
    void userProfilesApi.getAll().then(setProfiles).catch(() => setProfiles([]));
  }, []);

  const openCreate = () => {
    setEditing(null);
    const base = emptyForm();
    if (profiles[0]) base.askerId = profiles[0].userId;
    setForm(base);
    setModalOpen(true);
  };

  const openEdit = (item: QaItem) => {
    setEditing(item);
    setForm({
      askerId: item.askerId,
      responderId: item.responderId ?? '',
      question: item.question,
      answer: item.answer ?? '',
      category: item.category,
      status: item.status,
      sortOrder: String(item.sortOrder),
      isFeatured: item.isFeatured,
      isPublic: item.isPublic,
      tags: item.tags ?? '',
      note: item.note ?? '',
    });
    setModalOpen(true);
  };

  const toPayload = (): SaveQaRequest => ({
    askerId: form.askerId,
    responderId: form.responderId || null,
    question: form.question,
    answer: form.answer || null,
    category: form.category,
    status: form.status,
    sortOrder: form.sortOrder ? Number(form.sortOrder) : 0,
    isFeatured: form.isFeatured,
    isPublic: form.isPublic,
    tags: form.tags || null,
    note: form.note || null,
  });

  const handleSave = async () => {
    setSaving(true);
    setError(null);
    try {
      if (editing) await qaApi.update(editing.id, toPayload());
      else await qaApi.create(toPayload());
      setModalOpen(false);
      await reload();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Lưu thất bại');
    } finally {
      setSaving(false);
    }
  };

  const filterControls = (
    <>
      <select
        className="admin-input w-auto min-w-[140px]"
        value={categoryFilter === 'all' ? 'all' : String(categoryFilter)}
        onChange={e => {
          setCategoryFilter(e.target.value === 'all' ? 'all' : Number(e.target.value));
          setPage(1);
        }}
      >
        <option value="all">Tất cả chủ đề</option>
        {QA_CATEGORIES.map(c => <option key={c.value} value={c.value}>{c.label}</option>)}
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
        {QA_STATUSES.map(s => <option key={s.value} value={s.value}>{s.label}</option>)}
      </select>
      <button
        type="button"
        className={`admin-btn-secondary ${featuredOnly ? 'ring-2 ring-amber-300' : ''}`}
        onClick={() => { setFeaturedOnly(v => !v); setPage(1); }}
      >
        <FontAwesomeIcon icon={faStar} />
        {featuredOnly ? 'Đang lọc nổi bật' : 'Nổi bật'}
      </button>
    </>
  );

  return (
    <div>
      {profiles.length === 0 && !loading && (
        <div className="mb-4 rounded-lg border border-amber-200 bg-amber-50 px-4 py-3 text-sm text-amber-800">
          Chưa có hồ sơ nhân sự. Tạo hồ sơ trước khi thêm hỏi đáp.
        </div>
      )}
      {error && !modalOpen && (
        <div className="mb-4 rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">{error}</div>
      )}

      <div className="admin-card">
        <div className="admin-card-body">
          <DataToolbar
            title="Quản lý hỏi đáp"
            description="Câu hỏi thường gặp · tuyển sinh · đào tạo · kỹ thuật"
            search={q}
            onSearchChange={setSearch}
            searchPlaceholder="Tìm theo câu hỏi, câu trả lời, tags..."
            filters={filterControls}
            onImport={() => setImportOpen(true)}
            onExport={(format: ExportFormat) => void qaApi.exportFile(format, q || undefined, listFilters)}
            onDownloadTemplate={(format: ExportFormat) => void qaApi.downloadTemplate(format)}
            primaryAction={(
              <button type="button" className="admin-btn-primary" onClick={openCreate} disabled={!profiles.length}>
                <FontAwesomeIcon icon={faPlus} /> Thêm hỏi đáp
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
                      {['Câu hỏi', 'Người hỏi', 'Chủ đề', 'Trả lời', 'Trạng thái', ''].map(h => (
                        <th key={h || 'actions'}>{h}</th>
                      ))}
                    </tr>
                  </thead>
                  <tbody>
                    {items.map(item => (
                      <tr key={item.id} className="cursor-pointer transition hover:bg-indigo-50/50" onClick={() => openEdit(item)}>
                        <td className="max-w-[320px] truncate text-sm font-medium text-slate-800">
                          <FontAwesomeIcon icon={faComments} className="mr-1.5 text-indigo-400" />
                          {item.question}
                          {item.isFeatured && <FontAwesomeIcon icon={faStar} className="ml-1.5 text-amber-400" title="Nổi bật" />}
                        </td>
                        <td className="text-sm text-slate-700">{item.askerFullName || '—'}</td>
                        <td className="text-sm font-medium text-slate-700">{item.categoryLabel}</td>
                        <td className="max-w-[220px] truncate text-sm text-slate-600">
                          {item.answer || '—'}
                          {item.responderFullName && (
                            <div className="text-xs text-slate-400">bởi {item.responderFullName}</div>
                          )}
                        </td>
                        <td>
                          <span className={`inline-flex rounded-md px-2 py-0.5 text-xs font-medium ${statusBadgeClass(item.status)}`}>
                            {item.statusLabel}
                          </span>
                        </td>
                        <td className="text-right" onClick={e => e.stopPropagation()}>
                          <button className="admin-btn-icon mr-1" onClick={() => openEdit(item)} title="Sửa">
                            <FontAwesomeIcon icon={faPenToSquare} />
                          </button>
                          <button className="admin-btn-icon text-red-500" onClick={() => setDeleteTarget(item)} title="Xóa">
                            <FontAwesomeIcon icon={faTrash} />
                          </button>
                        </td>
                      </tr>
                    ))}
                    {!items.length && (
                      <tr><td colSpan={6} className="py-10 text-center text-sm text-slate-400">Chưa có hỏi đáp nào</td></tr>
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
        title="Import hỏi đáp"
        onUpload={async file => {
          const result = await qaApi.importFile(file);
          await reload();
          return result;
        }}
      />

      <Modal
        open={modalOpen}
        onClose={() => setModalOpen(false)}
        title={editing ? 'Cập nhật hỏi đáp' : 'Thêm hỏi đáp'}
        description="Câu hỏi và câu trả lời"
        size="lg"
      >
        <div className="space-y-4">
          {error && modalOpen && (
            <div className="rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">{error}</div>
          )}
          <div className="grid gap-3 sm:grid-cols-2">
            <div>
              <label className="admin-label">Người hỏi</label>
              <select className="admin-input" value={form.askerId}
                onChange={e => setForm(f => ({ ...f, askerId: e.target.value }))}>
                <option value="">— Chọn —</option>
                {profiles.map(p => (
                  <option key={p.userId} value={p.userId}>{p.fullName} (@{p.username ?? '—'})</option>
                ))}
              </select>
            </div>
            <div>
              <label className="admin-label">Người trả lời</label>
              <select className="admin-input" value={form.responderId}
                onChange={e => setForm(f => ({ ...f, responderId: e.target.value }))}>
                <option value="">— Chưa có —</option>
                {profiles.map(p => (
                  <option key={p.userId} value={p.userId}>{p.fullName} (@{p.username ?? '—'})</option>
                ))}
              </select>
            </div>
            <div className="sm:col-span-2">
              <label className="admin-label">Câu hỏi</label>
              <textarea className="admin-input" rows={3} maxLength={1000} value={form.question}
                onChange={e => setForm(f => ({ ...f, question: e.target.value }))} />
            </div>
            <div className="sm:col-span-2">
              <label className="admin-label">Câu trả lời</label>
              <textarea className="admin-input" rows={5} maxLength={8000} value={form.answer}
                onChange={e => setForm(f => ({ ...f, answer: e.target.value }))} />
            </div>
            <div>
              <label className="admin-label">Chủ đề</label>
              <select className="admin-input" value={form.category}
                onChange={e => setForm(f => ({ ...f, category: Number(e.target.value) }))}>
                {QA_CATEGORIES.map(c => <option key={c.value} value={c.value}>{c.label}</option>)}
              </select>
            </div>
            <div>
              <label className="admin-label">Trạng thái</label>
              <select className="admin-input" value={form.status}
                onChange={e => setForm(f => ({ ...f, status: Number(e.target.value) }))}>
                {QA_STATUSES.map(s => <option key={s.value} value={s.value}>{s.label}</option>)}
              </select>
            </div>
            <div>
              <label className="admin-label">Thứ tự</label>
              <input type="number" min={0} className="admin-input" value={form.sortOrder}
                onChange={e => setForm(f => ({ ...f, sortOrder: e.target.value }))} />
            </div>
            <div>
              <label className="admin-label">Tags</label>
              <input className="admin-input" maxLength={300} value={form.tags}
                onChange={e => setForm(f => ({ ...f, tags: e.target.value }))}
                placeholder="tuyển sinh, học phí" />
            </div>
            <label className="inline-flex items-center gap-2 text-sm">
              <input type="checkbox" checked={form.isPublic}
                onChange={e => setForm(f => ({ ...f, isPublic: e.target.checked }))} />
              Công khai
            </label>
            <label className="inline-flex items-center gap-2 text-sm">
              <input type="checkbox" checked={form.isFeatured}
                onChange={e => setForm(f => ({ ...f, isFeatured: e.target.checked }))} />
              Nổi bật
            </label>
            <div className="sm:col-span-2">
              <label className="admin-label">Ghi chú</label>
              <textarea className="admin-input" rows={2} maxLength={500} value={form.note}
                onChange={e => setForm(f => ({ ...f, note: e.target.value }))} />
            </div>
          </div>
          <div className="flex justify-end gap-2">
            <button className="admin-btn-secondary" onClick={() => setModalOpen(false)}>Hủy</button>
            <button className="admin-btn-primary"
              disabled={saving || !form.askerId || !form.question}
              onClick={() => void handleSave()}>
              {saving ? 'Đang lưu...' : 'Lưu'}
            </button>
          </div>
        </div>
      </Modal>

      <ConfirmDialog
        open={deleteTarget !== null}
        onClose={() => setDeleteTarget(null)}
        onConfirm={async () => {
          if (!deleteTarget) return;
          await qaApi.delete(deleteTarget.id);
          setDeleteTarget(null);
          await reload();
        }}
        title="Xóa hỏi đáp"
        message={`Xóa câu hỏi "${deleteTarget?.question}"?`}
        confirmText="Xóa"
        variant="danger"
      />
    </div>
  );
}
