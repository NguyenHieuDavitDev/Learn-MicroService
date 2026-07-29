import { useEffect, useMemo, useState } from 'react';
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import {
  faNewspaper,
  faPenToSquare,
  faPlus,
  faSpinner,
  faStar,
  faTrash,
} from '@fortawesome/free-solid-svg-icons';
import { usePagedList } from '../hooks/usePagedList';
import {
  ARTICLE_CATEGORIES,
  ARTICLE_STATUSES,
  articlesApi,
  type Article,
  type SaveArticleRequest,
} from '../services/articlesApi';
import { userProfilesApi } from '../services/userProfilesApi';
import type { ExportFormat } from '../types/paging';
import type { UserProfile } from '../types/userProfile';
import { ConfirmDialog } from './ui/ConfirmDialog';
import { DataToolbar } from './ui/DataToolbar';
import { ImportModal } from './ui/ImportModal';
import { Modal } from './ui/Modal';
import { Pagination } from './ui/Pagination';

type FormState = {
  authorId: string;
  title: string;
  slug: string;
  summary: string;
  content: string;
  category: number;
  status: number;
  coverImageUrl: string;
  tags: string;
  isFeatured: boolean;
  publishedAt: string;
};

const emptyForm = (): FormState => ({
  authorId: '',
  title: '',
  slug: '',
  summary: '',
  content: '',
  category: 1,
  status: 1,
  coverImageUrl: '',
  tags: '',
  isFeatured: false,
  publishedAt: '',
});

function statusBadgeClass(status: number) {
  switch (status) {
    case 2: return 'bg-emerald-100 text-emerald-800';
    case 3: return 'bg-slate-100 text-slate-600';
    default: return 'bg-amber-100 text-amber-800';
  }
}

export function ArticleManagement() {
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
  } = usePagedList(articlesApi.getPaged, 20, listFilters);

  const [profiles, setProfiles] = useState<UserProfile[]>([]);
  const [modalOpen, setModalOpen] = useState(false);
  const [importOpen, setImportOpen] = useState(false);
  const [editing, setEditing] = useState<Article | null>(null);
  const [form, setForm] = useState<FormState>(emptyForm());
  const [saving, setSaving] = useState(false);
  const [deleteTarget, setDeleteTarget] = useState<Article | null>(null);

  useEffect(() => {
    void userProfilesApi.getAll().then(setProfiles).catch(() => setProfiles([]));
  }, []);

  const openCreate = () => {
    setEditing(null);
    const base = emptyForm();
    if (profiles[0]) base.authorId = profiles[0].userId;
    setForm(base);
    setModalOpen(true);
  };

  const openEdit = (item: Article) => {
    setEditing(item);
    setForm({
      authorId: item.authorId,
      title: item.title,
      slug: item.slug,
      summary: item.summary ?? '',
      content: item.content,
      category: item.category,
      status: item.status,
      coverImageUrl: item.coverImageUrl ?? '',
      tags: item.tags ?? '',
      isFeatured: item.isFeatured,
      publishedAt: item.publishedAt ? item.publishedAt.slice(0, 16) : '',
    });
    setModalOpen(true);
  };

  const toPayload = (): SaveArticleRequest => ({
    authorId: form.authorId,
    title: form.title,
    slug: form.slug || null,
    summary: form.summary || null,
    content: form.content,
    category: form.category,
    status: form.status,
    coverImageUrl: form.coverImageUrl || null,
    tags: form.tags || null,
    isFeatured: form.isFeatured,
    publishedAt: form.publishedAt ? new Date(form.publishedAt).toISOString() : null,
  });

  const handleSave = async () => {
    setSaving(true);
    setError(null);
    try {
      const payload = toPayload();
      if (editing) await articlesApi.update(editing.id, payload);
      else await articlesApi.create(payload);
      setModalOpen(false);
      await reload();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Lưu thất bại');
    } finally {
      setSaving(false);
    }
  };

  const handleDelete = async () => {
    if (!deleteTarget) return;
    await articlesApi.delete(deleteTarget.id);
    setDeleteTarget(null);
    await reload();
  };

  const filterControls = (
    <>
      <select
        className="admin-input w-auto min-w-[150px]"
        value={categoryFilter === 'all' ? 'all' : String(categoryFilter)}
        onChange={e => {
          setCategoryFilter(e.target.value === 'all' ? 'all' : Number(e.target.value));
          setPage(1);
        }}
      >
        <option value="all">Tất cả loại</option>
        {ARTICLE_CATEGORIES.map(c => (
          <option key={c.value} value={c.value}>{c.label}</option>
        ))}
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
        {ARTICLE_STATUSES.map(s => (
          <option key={s.value} value={s.value}>{s.label}</option>
        ))}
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
          Chưa có hồ sơ nhân sự. Tạo hồ sơ trước khi thêm bài viết.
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
            title="Quản lý bài viết"
            description="Tin tức · thông báo · hướng dẫn · blog"
            search={q}
            onSearchChange={setSearch}
            searchPlaceholder="Tìm theo tiêu đề, slug, tags..."
            filters={filterControls}
            onImport={() => setImportOpen(true)}
            onExport={(format: ExportFormat) =>
              void articlesApi.exportFile(format, q || undefined, listFilters)}
            onDownloadTemplate={(format: ExportFormat) =>
              void articlesApi.downloadTemplate(format)}
            primaryAction={(
              <button
                type="button"
                onClick={openCreate}
                className="admin-btn-primary"
                disabled={profiles.length === 0}
              >
                <FontAwesomeIcon icon={faPlus} className="h-3.5 w-3.5" />
                Thêm bài viết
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
                      {['Tiêu đề', 'Tác giả', 'Loại', 'Slug', 'Xuất bản', 'Trạng thái', ''].map(h => (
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
                        <td className="max-w-[260px] truncate text-sm font-medium text-slate-800">
                          <FontAwesomeIcon icon={faNewspaper} className="mr-1.5 text-indigo-400" />
                          {item.title}
                          {item.isFeatured && (
                            <FontAwesomeIcon
                              icon={faStar}
                              className="ml-1.5 text-amber-400"
                              title="Nổi bật"
                            />
                          )}
                        </td>
                        <td className="text-sm text-slate-700">{item.authorFullName || '—'}</td>
                        <td className="text-sm font-medium text-slate-700">{item.categoryLabel}</td>
                        <td className="max-w-[160px] truncate font-mono text-xs text-slate-500">
                          {item.slug}
                        </td>
                        <td className="whitespace-nowrap text-xs text-slate-600">
                          {item.publishedAt
                            ? new Date(item.publishedAt).toLocaleString('vi-VN')
                            : '—'}
                        </td>
                        <td>
                          <span className={`inline-flex rounded-md px-2 py-0.5 text-xs font-medium ${statusBadgeClass(item.status)}`}>
                            {item.statusLabel}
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
                        <td colSpan={7} className="py-10 text-center text-sm text-slate-400">
                          Chưa có bài viết nào
                        </td>
                      </tr>
                    )}
                  </tbody>
                </table>
              </div>
              <Pagination
                page={page}
                totalPages={totalPages}
                totalCount={totalCount}
                onPageChange={setPage}
              />
            </>
          )}
        </div>
      </div>

      <ImportModal
        open={importOpen}
        onClose={() => setImportOpen(false)}
        title="Import bài viết"
        onUpload={async file => {
          const result = await articlesApi.importFile(file);
          await reload();
          return result;
        }}
      />

      <Modal
        open={modalOpen}
        onClose={() => setModalOpen(false)}
        title={editing ? 'Cập nhật bài viết' : 'Thêm bài viết'}
        description="Tin tức, thông báo hoặc hướng dẫn"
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
              <label className="admin-label">Tác giả</label>
              <select
                className="admin-input"
                value={form.authorId}
                onChange={e => setForm(f => ({ ...f, authorId: e.target.value }))}
              >
                <option value="">— Chọn tác giả —</option>
                {profiles.map(p => (
                  <option key={p.userId} value={p.userId}>
                    {p.fullName} (@{p.username ?? '—'})
                  </option>
                ))}
              </select>
            </div>
            <div>
              <label className="admin-label">Loại bài viết</label>
              <select
                className="admin-input"
                value={form.category}
                onChange={e => setForm(f => ({ ...f, category: Number(e.target.value) }))}
              >
                {ARTICLE_CATEGORIES.map(c => (
                  <option key={c.value} value={c.value}>{c.label}</option>
                ))}
              </select>
            </div>
            <div className="sm:col-span-2">
              <label className="admin-label">Tiêu đề</label>
              <input
                className="admin-input"
                value={form.title}
                onChange={e => setForm(f => ({ ...f, title: e.target.value }))}
                placeholder="Thông báo khai giảng năm học mới"
                maxLength={250}
              />
            </div>
            <div className="sm:col-span-2">
              <label className="admin-label">Slug (để trống sẽ tự tạo)</label>
              <input
                className="admin-input font-mono"
                value={form.slug}
                onChange={e => setForm(f => ({ ...f, slug: e.target.value }))}
                placeholder="thong-bao-khai-giang"
                maxLength={280}
              />
            </div>
            <div className="sm:col-span-2">
              <label className="admin-label">Tóm tắt</label>
              <input
                className="admin-input"
                value={form.summary}
                onChange={e => setForm(f => ({ ...f, summary: e.target.value }))}
                maxLength={500}
              />
            </div>
            <div className="sm:col-span-2">
              <label className="admin-label">Nội dung</label>
              <textarea
                className="admin-input"
                rows={6}
                value={form.content}
                onChange={e => setForm(f => ({ ...f, content: e.target.value }))}
                maxLength={16000}
              />
            </div>
            <div>
              <label className="admin-label">Trạng thái</label>
              <select
                className="admin-input"
                value={form.status}
                onChange={e => setForm(f => ({ ...f, status: Number(e.target.value) }))}
              >
                {ARTICLE_STATUSES.map(s => (
                  <option key={s.value} value={s.value}>{s.label}</option>
                ))}
              </select>
            </div>
            <div>
              <label className="admin-label">Ngày xuất bản</label>
              <input
                type="datetime-local"
                className="admin-input"
                value={form.publishedAt}
                onChange={e => setForm(f => ({ ...f, publishedAt: e.target.value }))}
              />
            </div>
            <div className="sm:col-span-2">
              <label className="admin-label">URL ảnh bìa</label>
              <input
                className="admin-input"
                value={form.coverImageUrl}
                onChange={e => setForm(f => ({ ...f, coverImageUrl: e.target.value }))}
                placeholder="https://..."
                maxLength={500}
              />
            </div>
            <div className="sm:col-span-2">
              <label className="admin-label">Tags (phân tách bằng dấu phẩy)</label>
              <input
                className="admin-input"
                value={form.tags}
                onChange={e => setForm(f => ({ ...f, tags: e.target.value }))}
                placeholder="tuyển sinh, khai giảng"
                maxLength={300}
              />
            </div>
            <div className="flex items-end">
              <label className="inline-flex cursor-pointer items-center gap-2 text-sm text-slate-700">
                <input
                  type="checkbox"
                  className="h-4 w-4 rounded border-slate-300"
                  checked={form.isFeatured}
                  onChange={e => setForm(f => ({ ...f, isFeatured: e.target.checked }))}
                />
                Bài viết nổi bật
              </label>
            </div>
          </div>

          <div className="flex justify-end gap-2 pt-2">
            <button onClick={() => setModalOpen(false)} className="admin-btn-secondary">Hủy</button>
            <button
              onClick={() => void handleSave()}
              disabled={saving || !form.authorId || !form.title || !form.content}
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
        title="Xóa bài viết"
        message={`Xóa bài viết "${deleteTarget?.title}"?`}
        confirmText="Xóa"
        variant="danger"
      />
    </div>
  );
}
