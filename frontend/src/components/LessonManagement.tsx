import { useEffect, useMemo, useState } from 'react';
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import {
  faCirclePlay,
  faFileArrowDown,
  faPenToSquare,
  faPlus,
  faSpinner,
  faTrash,
} from '@fortawesome/free-solid-svg-icons';
import { usePagedList } from '../hooks/usePagedList';
import { chaptersApi, type Chapter } from '../services/chaptersApi';
import {
  LESSON_STATUSES,
  lessonsApi,
  type Lesson,
  type SaveLessonRequest,
} from '../services/lessonsApi';
import type { ExportFormat } from '../types/paging';
import { ConfirmDialog } from './ui/ConfirmDialog';
import { DataToolbar } from './ui/DataToolbar';
import { ImportModal } from './ui/ImportModal';
import { Modal } from './ui/Modal';
import { Pagination } from './ui/Pagination';

type FormState = {
  chapterId: string;
  lessonNumber: string;
  title: string;
  summary: string;
  content: string;
  videoUrl: string;
  materialUrl: string;
  durationMinutes: string;
  sortOrder: string;
  status: number;
  isPreview: boolean;
  isRequired: boolean;
  note: string;
};

const emptyForm = (): FormState => ({
  chapterId: '',
  lessonNumber: '1',
  title: '',
  summary: '',
  content: '',
  videoUrl: '',
  materialUrl: '',
  durationMinutes: '',
  sortOrder: '1',
  status: 1,
  isPreview: false,
  isRequired: true,
  note: '',
});

const badgeClass = (status: number) =>
  status === 2
    ? 'bg-emerald-100 text-emerald-800'
    : status === 3
      ? 'bg-slate-100 text-slate-600'
      : 'bg-amber-100 text-amber-800';

export function LessonManagement() {
  const [chapters, setChapters] = useState<Chapter[]>([]);
  const [chapterFilter, setChapterFilter] = useState<string | 'all'>('all');
  const [statusFilter, setStatusFilter] = useState<number | 'all'>('all');
  const filters = useMemo(() => {
    const value: { chapterId?: string; status?: number } = {};
    if (chapterFilter !== 'all') value.chapterId = chapterFilter;
    if (statusFilter !== 'all') value.status = statusFilter;
    return Object.keys(value).length ? value : undefined;
  }, [chapterFilter, statusFilter]);

  const {
    items, page, q, totalPages, totalCount, loading, error,
    setPage, setSearch, setError, reload,
  } = usePagedList(lessonsApi.getPaged, 20, filters);

  const [modalOpen, setModalOpen] = useState(false);
  const [importOpen, setImportOpen] = useState(false);
  const [editing, setEditing] = useState<Lesson | null>(null);
  const [form, setForm] = useState<FormState>(emptyForm());
  const [saving, setSaving] = useState(false);
  const [deleteTarget, setDeleteTarget] = useState<Lesson | null>(null);

  useEffect(() => {
    void chaptersApi.getAll().then(setChapters).catch(() => setChapters([]));
  }, []);

  const openCreate = () => {
    const next = emptyForm();
    next.chapterId = chapterFilter !== 'all' ? chapterFilter : chapters[0]?.id ?? '';
    setEditing(null);
    setForm(next);
    setModalOpen(true);
  };

  const openEdit = (item: Lesson) => {
    setEditing(item);
    setForm({
      chapterId: item.chapterId,
      lessonNumber: String(item.lessonNumber),
      title: item.title,
      summary: item.summary ?? '',
      content: item.content ?? '',
      videoUrl: item.videoUrl ?? '',
      materialUrl: item.materialUrl ?? '',
      durationMinutes: item.durationMinutes == null ? '' : String(item.durationMinutes),
      sortOrder: String(item.sortOrder),
      status: item.status,
      isPreview: item.isPreview,
      isRequired: item.isRequired,
      note: item.note ?? '',
    });
    setModalOpen(true);
  };

  const payload = (): SaveLessonRequest => ({
    chapterId: form.chapterId,
    lessonNumber: Number(form.lessonNumber),
    title: form.title,
    summary: form.summary || null,
    content: form.content || null,
    videoUrl: form.videoUrl || null,
    materialUrl: form.materialUrl || null,
    durationMinutes: form.durationMinutes ? Number(form.durationMinutes) : null,
    sortOrder: form.sortOrder ? Number(form.sortOrder) : Number(form.lessonNumber),
    status: form.status,
    isPreview: form.isPreview,
    isRequired: form.isRequired,
    note: form.note || null,
  });

  const save = async () => {
    setSaving(true);
    setError(null);
    try {
      if (editing) await lessonsApi.update(editing.id, payload());
      else await lessonsApi.create(payload());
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
        className="admin-input w-auto min-w-[220px]"
        value={chapterFilter}
        onChange={e => { setChapterFilter(e.target.value); setPage(1); }}
      >
        <option value="all">Tất cả chương</option>
        {chapters.map(chapter => (
          <option key={chapter.id} value={chapter.id}>
            {chapter.courseName} — Chương {chapter.chapterNumber}: {chapter.title}
          </option>
        ))}
      </select>
      <select
        className="admin-input w-auto min-w-[150px]"
        value={statusFilter}
        onChange={e => {
          setStatusFilter(e.target.value === 'all' ? 'all' : Number(e.target.value));
          setPage(1);
        }}
      >
        <option value="all">Tất cả trạng thái</option>
        {LESSON_STATUSES.map(x => <option key={x.value} value={x.value}>{x.label}</option>)}
      </select>
    </>
  );

  return (
    <div>
      {!chapters.length && !loading && (
        <div className="mb-4 rounded-lg border border-amber-200 bg-amber-50 px-4 py-3 text-sm text-amber-800">
          Chưa có chương học. Tạo chương trước khi thêm bài học.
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
            title="Quản lý bài học"
            description="Nội dung, video và tài liệu của từng bài trong chương"
            search={q}
            onSearchChange={setSearch}
            searchPlaceholder="Tìm tiêu đề hoặc nội dung bài học..."
            filters={filterControls}
            onImport={() => setImportOpen(true)}
            onExport={(format: ExportFormat) =>
              void lessonsApi.exportFile(format, q || undefined, filters)}
            onDownloadTemplate={(format: ExportFormat) =>
              void lessonsApi.downloadTemplate(format)}
            primaryAction={(
              <button
                type="button"
                className="admin-btn-primary"
                onClick={openCreate}
                disabled={!chapters.length}
              >
                <FontAwesomeIcon icon={faPlus} /> Thêm bài học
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
                      {['Bài', 'Tiêu đề', 'Chương / Khoá học', 'Thời lượng', 'Tài nguyên', 'Thuộc tính', 'Trạng thái', ''].map(h =>
                        <th key={h || 'actions'}>{h}</th>)}
                    </tr>
                  </thead>
                  <tbody>
                    {items.map(item => (
                      <tr
                        key={item.id}
                        className="cursor-pointer transition hover:bg-indigo-50/50"
                        onClick={() => openEdit(item)}
                      >
                        <td className="font-mono font-semibold">#{item.lessonNumber}</td>
                        <td className="max-w-[220px] truncate font-medium">{item.title}</td>
                        <td className="max-w-[240px] text-sm">
                          <div className="truncate">{item.chapterTitle || '—'}</div>
                          <div className="truncate text-xs text-slate-400">{item.courseName || '—'}</div>
                        </td>
                        <td className="text-sm">{item.durationMinutes ? `${item.durationMinutes} phút` : '—'}</td>
                        <td className="space-x-2 text-indigo-500">
                          {item.videoUrl && <FontAwesomeIcon icon={faCirclePlay} title="Video" />}
                          {item.materialUrl && <FontAwesomeIcon icon={faFileArrowDown} title="Tài liệu" />}
                          {!item.videoUrl && !item.materialUrl && '—'}
                        </td>
                        <td className="text-xs text-slate-600">
                          {item.isRequired ? 'Bắt buộc' : 'Tự chọn'}
                          {item.isPreview && ' · Xem thử'}
                        </td>
                        <td>
                          <span className={`rounded-md px-2 py-0.5 text-xs font-medium ${badgeClass(item.status)}`}>
                            {item.statusLabel}
                          </span>
                        </td>
                        <td className="text-right" onClick={e => e.stopPropagation()}>
                          <button className="admin-btn-icon mr-1" onClick={() => openEdit(item)} title="Sửa">
                            <FontAwesomeIcon icon={faPenToSquare} />
                          </button>
                          <button className="admin-btn-icon text-red-500" onClick={() => setDeleteTarget(item)} title="Xoá">
                            <FontAwesomeIcon icon={faTrash} />
                          </button>
                        </td>
                      </tr>
                    ))}
                    {!items.length && (
                      <tr><td colSpan={8} className="py-10 text-center text-slate-400">Chưa có bài học</td></tr>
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
        title="Import bài học"
        onUpload={async file => {
          const result = await lessonsApi.importFile(file);
          await reload();
          return result;
        }}
      />

      <Modal
        open={modalOpen}
        onClose={() => setModalOpen(false)}
        title={editing ? 'Cập nhật bài học' : 'Thêm bài học'}
        description="Bài học thuộc một chương"
        size="lg"
      >
        <div className="space-y-4">
          {error && (
            <div className="rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">{error}</div>
          )}
          <div className="grid gap-3 sm:grid-cols-2">
            <div className="sm:col-span-2">
              <label className="admin-label">Chương học</label>
              <select
                className="admin-input"
                value={form.chapterId}
                onChange={e => setForm(x => ({ ...x, chapterId: e.target.value }))}
              >
                <option value="">— Chọn chương —</option>
                {chapters.map(x => (
                  <option key={x.id} value={x.id}>
                    {x.courseName} — Chương {x.chapterNumber}: {x.title}
                  </option>
                ))}
              </select>
            </div>
            <Field label="Số bài">
              <input type="number" min={1} className="admin-input" value={form.lessonNumber}
                onChange={e => setForm(x => ({ ...x, lessonNumber: e.target.value }))} />
            </Field>
            <Field label="Thứ tự hiển thị">
              <input type="number" min={0} className="admin-input" value={form.sortOrder}
                onChange={e => setForm(x => ({ ...x, sortOrder: e.target.value }))} />
            </Field>
            <div className="sm:col-span-2">
              <label className="admin-label">Tiêu đề</label>
              <input className="admin-input" maxLength={200} value={form.title}
                onChange={e => setForm(x => ({ ...x, title: e.target.value }))} />
            </div>
            <div className="sm:col-span-2">
              <label className="admin-label">Tóm tắt</label>
              <input className="admin-input" maxLength={500} value={form.summary}
                onChange={e => setForm(x => ({ ...x, summary: e.target.value }))} />
            </div>
            <div className="sm:col-span-2">
              <label className="admin-label">Nội dung bài học</label>
              <textarea className="admin-input" rows={5} maxLength={8000} value={form.content}
                onChange={e => setForm(x => ({ ...x, content: e.target.value }))} />
            </div>
            <Field label="URL video">
              <input className="admin-input" maxLength={500} value={form.videoUrl}
                onChange={e => setForm(x => ({ ...x, videoUrl: e.target.value }))} />
            </Field>
            <Field label="URL tài liệu">
              <input className="admin-input" maxLength={500} value={form.materialUrl}
                onChange={e => setForm(x => ({ ...x, materialUrl: e.target.value }))} />
            </Field>
            <Field label="Thời lượng (phút)">
              <input type="number" min={0} className="admin-input" value={form.durationMinutes}
                onChange={e => setForm(x => ({ ...x, durationMinutes: e.target.value }))} />
            </Field>
            <Field label="Trạng thái">
              <select className="admin-input" value={form.status}
                onChange={e => setForm(x => ({ ...x, status: Number(e.target.value) }))}>
                {LESSON_STATUSES.map(x => <option key={x.value} value={x.value}>{x.label}</option>)}
              </select>
            </Field>
            <label className="inline-flex items-center gap-2 text-sm">
              <input type="checkbox" checked={form.isRequired}
                onChange={e => setForm(x => ({ ...x, isRequired: e.target.checked }))} />
              Bài học bắt buộc
            </label>
            <label className="inline-flex items-center gap-2 text-sm">
              <input type="checkbox" checked={form.isPreview}
                onChange={e => setForm(x => ({ ...x, isPreview: e.target.checked }))} />
              Cho phép xem thử
            </label>
            <div className="sm:col-span-2">
              <label className="admin-label">Ghi chú</label>
              <textarea className="admin-input" rows={2} maxLength={500} value={form.note}
                onChange={e => setForm(x => ({ ...x, note: e.target.value }))} />
            </div>
          </div>
          <div className="flex justify-end gap-2">
            <button className="admin-btn-secondary" onClick={() => setModalOpen(false)}>Huỷ</button>
            <button className="admin-btn-primary" disabled={saving || !form.chapterId || !form.title}
              onClick={() => void save()}>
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
          await lessonsApi.delete(deleteTarget.id);
          setDeleteTarget(null);
          await reload();
        }}
        title="Xoá bài học"
        message={`Xoá bài “${deleteTarget?.title}”?`}
        confirmText="Xoá"
        variant="danger"
      />
    </div>
  );
}

function Field({ label, children }: { label: string; children: React.ReactNode }) {
  return <div><label className="admin-label">{label}</label>{children}</div>;
}
