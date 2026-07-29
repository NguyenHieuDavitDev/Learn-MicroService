import { useEffect, useMemo, useState } from 'react';
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import {
  faBookOpen,
  faPenToSquare,
  faPlus,
  faSpinner,
  faTrash,
} from '@fortawesome/free-solid-svg-icons';
import { usePagedList } from '../hooks/usePagedList';
import {
  CHAPTER_STATUSES,
  chaptersApi,
  type Chapter,
  type CreateChapterRequest,
} from '../services/chaptersApi';
import { coursesApi, type Course } from '../services/coursesApi';
import type { ExportFormat } from '../types/paging';
import { ConfirmDialog } from './ui/ConfirmDialog';
import { DataToolbar } from './ui/DataToolbar';
import { ImportModal } from './ui/ImportModal';
import { Modal } from './ui/Modal';
import { Pagination } from './ui/Pagination';

type FormState = {
  courseId: string;
  chapterNumber: string;
  title: string;
  summary: string;
  content: string;
  durationMinutes: string;
  sortOrder: string;
  status: number;
  isRequired: boolean;
  note: string;
};

const emptyForm = (): FormState => ({
  courseId: '',
  chapterNumber: '1',
  title: '',
  summary: '',
  content: '',
  durationMinutes: '',
  sortOrder: '1',
  status: 1,
  isRequired: true,
  note: '',
});

function statusBadgeClass(status: number) {
  switch (status) {
    case 2: return 'bg-emerald-100 text-emerald-800';
    case 3: return 'bg-slate-100 text-slate-600';
    default: return 'bg-amber-100 text-amber-800';
  }
}

export function ChapterManagement() {
  const [courseFilter, setCourseFilter] = useState<string | 'all'>('all');
  const [statusFilter, setStatusFilter] = useState<number | 'all'>('all');
  const listFilters = useMemo(() => {
    const filters: { courseId?: string; status?: number } = {};
    if (courseFilter !== 'all') filters.courseId = courseFilter;
    if (statusFilter !== 'all') filters.status = statusFilter;
    return Object.keys(filters).length ? filters : undefined;
  }, [courseFilter, statusFilter]);

  const {
    items, page, q, totalPages, totalCount, loading, error, setPage, setSearch, setError, reload,
  } = usePagedList(chaptersApi.getPaged, 20, listFilters);

  const [courses, setCourses] = useState<Course[]>([]);
  const [modalOpen, setModalOpen] = useState(false);
  const [importOpen, setImportOpen] = useState(false);
  const [editing, setEditing] = useState<Chapter | null>(null);
  const [form, setForm] = useState<FormState>(emptyForm());
  const [saving, setSaving] = useState(false);
  const [deleteTarget, setDeleteTarget] = useState<Chapter | null>(null);

  useEffect(() => {
    void coursesApi.getAll().then(setCourses).catch(() => setCourses([]));
  }, []);

  const load = reload;

  const openCreate = () => {
    setEditing(null);
    const base = emptyForm();
    if (courses[0]) base.courseId = courses[0].id;
    if (courseFilter !== 'all') base.courseId = courseFilter;
    setForm(base);
    setModalOpen(true);
  };

  const openEdit = (item: Chapter) => {
    setEditing(item);
    setForm({
      courseId: item.courseId,
      chapterNumber: String(item.chapterNumber),
      title: item.title,
      summary: item.summary ?? '',
      content: item.content ?? '',
      durationMinutes: item.durationMinutes != null ? String(item.durationMinutes) : '',
      sortOrder: String(item.sortOrder),
      status: item.status,
      isRequired: item.isRequired,
      note: item.note ?? '',
    });
    setModalOpen(true);
  };

  const toPayload = (): CreateChapterRequest => ({
    courseId: form.courseId,
    chapterNumber: Number(form.chapterNumber),
    title: form.title,
    summary: form.summary || null,
    content: form.content || null,
    durationMinutes: form.durationMinutes ? Number(form.durationMinutes) : null,
    sortOrder: form.sortOrder ? Number(form.sortOrder) : Number(form.chapterNumber),
    status: form.status,
    isRequired: form.isRequired,
    note: form.note || null,
  });

  const handleSave = async () => {
    setSaving(true);
    setError(null);
    try {
      const payload = toPayload();
      if (editing) await chaptersApi.update(editing.id, payload);
      else await chaptersApi.create(payload);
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
    await chaptersApi.delete(deleteTarget.id);
    setDeleteTarget(null);
    await load();
  };

  const filterControls = (
    <>
      <select
        className="admin-input w-auto min-w-[200px]"
        value={courseFilter}
        onChange={e => {
          setCourseFilter(e.target.value === 'all' ? 'all' : e.target.value);
          setPage(1);
        }}
      >
        <option value="all">Tất cả khoá học</option>
        {courses.map(c => (
          <option key={c.id} value={c.id}>{c.courseName}</option>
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
        {CHAPTER_STATUSES.map(s => (
          <option key={s.value} value={s.value}>{s.label}</option>
        ))}
      </select>
    </>
  );

  return (
    <div>
      {courses.length === 0 && !loading && (
        <div className="mb-4 rounded-lg border border-amber-200 bg-amber-50 px-4 py-3 text-sm text-amber-800">
          Chưa có khoá học. Tạo khoá học trước khi thêm chương.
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
            title="Quản lý chương học"
            description="Nội dung chương thuộc khoá học — số chương duy nhất trong mỗi khoá"
            search={q}
            onSearchChange={setSearch}
            searchPlaceholder="Tìm theo tiêu đề, tóm tắt..."
            filters={filterControls}
            onImport={() => setImportOpen(true)}
            onExport={(format: ExportFormat) => void chaptersApi.exportFile(format, q || undefined, listFilters)}
            onDownloadTemplate={(format: ExportFormat) => void chaptersApi.downloadTemplate(format)}
            primaryAction={(
              <button type="button" onClick={openCreate} className="admin-btn-primary" disabled={courses.length === 0}>
                <FontAwesomeIcon icon={faPlus} className="h-3.5 w-3.5" />
                Thêm chương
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
                    {['Chương', 'Tiêu đề', 'Khoá học', 'Thời lượng', 'Thứ tự', 'Bắt buộc', 'Trạng thái', ''].map(h => (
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
                      <td className="font-mono text-sm font-semibold text-slate-800">
                        #{item.chapterNumber}
                      </td>
                      <td className="max-w-[220px] truncate text-sm font-medium text-slate-800">
                        <FontAwesomeIcon icon={faBookOpen} className="mr-1.5 text-indigo-400" />
                        {item.title}
                      </td>
                      <td className="max-w-[180px] truncate text-sm text-slate-700">
                        {item.courseName || '—'}
                        {item.staffFullName && (
                          <span className="ml-1 text-xs text-slate-400">({item.staffFullName})</span>
                        )}
                      </td>
                      <td className="text-sm text-slate-600">
                        {item.durationMinutes != null ? `${item.durationMinutes} phút` : '—'}
                      </td>
                      <td className="text-sm text-slate-600">{item.sortOrder}</td>
                      <td className="text-sm text-slate-600">{item.isRequired ? 'Có' : 'Không'}</td>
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
                      <td colSpan={8} className="py-10 text-center text-sm text-slate-400">
                        Chưa có chương học nào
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
        title="Import chương học"
        onUpload={async file => {
          const result = await chaptersApi.importFile(file);
          await reload();
          return result;
        }}
      />

      <Modal
        open={modalOpen}
        onClose={() => setModalOpen(false)}
        title={editing ? 'Cập nhật chương học' : 'Thêm chương học'}
        description="Nội dung chương thuộc một khoá học"
        size="lg"
      >
        <div className="space-y-4">
          {error && modalOpen && (
            <div className="rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
              {error}
            </div>
          )}

          <div className="grid gap-3 sm:grid-cols-2">
            <div className="sm:col-span-2">
              <label className="admin-label">Khoá học</label>
              <select
                className="admin-input"
                value={form.courseId}
                onChange={e => setForm(f => ({ ...f, courseId: e.target.value }))}
              >
                <option value="">— Chọn khoá học —</option>
                {courses.map(c => (
                  <option key={c.id} value={c.id}>
                    {c.courseName}{c.staffFullName ? ` (${c.staffFullName})` : ''}
                  </option>
                ))}
              </select>
            </div>
            <div>
              <label className="admin-label">Số chương</label>
              <input
                type="number"
                min={1}
                className="admin-input font-mono"
                value={form.chapterNumber}
                onChange={e => setForm(f => ({ ...f, chapterNumber: e.target.value }))}
              />
            </div>
            <div>
              <label className="admin-label">Thứ tự hiển thị</label>
              <input
                type="number"
                min={0}
                className="admin-input"
                value={form.sortOrder}
                onChange={e => setForm(f => ({ ...f, sortOrder: e.target.value }))}
              />
            </div>
            <div className="sm:col-span-2">
              <label className="admin-label">Tiêu đề</label>
              <input
                className="admin-input"
                value={form.title}
                onChange={e => setForm(f => ({ ...f, title: e.target.value }))}
                placeholder="Chương 1: Giới thiệu"
                maxLength={200}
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
                rows={4}
                value={form.content}
                onChange={e => setForm(f => ({ ...f, content: e.target.value }))}
                maxLength={4000}
              />
            </div>
            <div>
              <label className="admin-label">Thời lượng (phút)</label>
              <input
                type="number"
                min={0}
                className="admin-input"
                value={form.durationMinutes}
                onChange={e => setForm(f => ({ ...f, durationMinutes: e.target.value }))}
                placeholder="45"
              />
            </div>
            <div>
              <label className="admin-label">Trạng thái</label>
              <select
                className="admin-input"
                value={form.status}
                onChange={e => setForm(f => ({ ...f, status: Number(e.target.value) }))}
              >
                {CHAPTER_STATUSES.map(s => (
                  <option key={s.value} value={s.value}>{s.label}</option>
                ))}
              </select>
            </div>
            <div className="flex items-end">
              <label className="inline-flex cursor-pointer items-center gap-2 text-sm text-slate-700">
                <input
                  type="checkbox"
                  className="h-4 w-4 rounded border-slate-300"
                  checked={form.isRequired}
                  onChange={e => setForm(f => ({ ...f, isRequired: e.target.checked }))}
                />
                Chương bắt buộc
              </label>
            </div>
            <div className="sm:col-span-2">
              <label className="admin-label">Ghi chú</label>
              <textarea
                className="admin-input"
                rows={2}
                value={form.note}
                onChange={e => setForm(f => ({ ...f, note: e.target.value }))}
                maxLength={500}
              />
            </div>
          </div>

          <div className="flex justify-end gap-2 pt-2">
            <button onClick={() => setModalOpen(false)} className="admin-btn-secondary">Hủy</button>
            <button
              onClick={() => void handleSave()}
              disabled={saving || !form.courseId || !form.title || !form.chapterNumber}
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
        title="Xóa chương học"
        message={`Xóa chương "${deleteTarget?.title}" (#${deleteTarget?.chapterNumber})?`}
        confirmText="Xóa"
        variant="danger"
      />
    </div>
  );
}
