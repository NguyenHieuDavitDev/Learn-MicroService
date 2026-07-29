import { useState } from 'react';
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import {
  faLayerGroup,
  faPenToSquare,
  faPlus,
  faSpinner,
  faTrash,
} from '@fortawesome/free-solid-svg-icons';
import { usePagedList } from '../hooks/usePagedList';
import { typesApi, type CatalogType, type CreateTypeRequest } from '../services/typesApi';
import type { ExportFormat } from '../types/paging';
import { ConfirmDialog } from './ui/ConfirmDialog';
import { DataToolbar } from './ui/DataToolbar';
import { ImportModal } from './ui/ImportModal';
import { Modal } from './ui/Modal';
import { Pagination } from './ui/Pagination';

type FormState = {
  name: string;
  description: string;
};

const emptyForm = (): FormState => ({
  name: '',
  description: '',
});

export function TypeManagement() {
  const {
    items: types, page, q, totalPages, totalCount, loading, error, setPage, setSearch, setError, reload,
  } = usePagedList(typesApi.getPaged);
  const [modalOpen, setModalOpen] = useState(false);
  const [importOpen, setImportOpen] = useState(false);
  const [editing, setEditing] = useState<CatalogType | null>(null);
  const [form, setForm] = useState<FormState>(emptyForm());
  const [saving, setSaving] = useState(false);
  const [deleteTarget, setDeleteTarget] = useState<CatalogType | null>(null);

  const openCreate = () => {
    setEditing(null);
    setForm(emptyForm());
    setModalOpen(true);
  };

  const openEdit = (item: CatalogType) => {
    setEditing(item);
    setForm({
      name: item.name,
      description: item.description ?? '',
    });
    setModalOpen(true);
  };

  const handleSave = async () => {
    setSaving(true);
    setError(null);
    try {
      if (editing) {
        await typesApi.update(editing.id, form);
      } else {
        const payload: CreateTypeRequest = form;
        await typesApi.create(payload);
      }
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
    await typesApi.delete(deleteTarget.id);
    setDeleteTarget(null);
    await reload();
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
            title="Quản lý loại dữ liệu"
            description="Danh mục dùng chung: loại hợp đồng, bảo hiểm, bằng cấp, chứng chỉ…"
            search={q}
            onSearchChange={setSearch}
            searchPlaceholder="Tìm theo tên, mô tả..."
            onImport={() => setImportOpen(true)}
            onExport={(format: ExportFormat) => void typesApi.exportFile(format, q || undefined)}
            onDownloadTemplate={(format: ExportFormat) => void typesApi.downloadTemplate(format)}
            primaryAction={(
              <button type="button" onClick={openCreate} className="admin-btn-primary">
                <FontAwesomeIcon icon={faPlus} className="h-3.5 w-3.5" />
                Thêm loại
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
                <table className="admin-table w-full min-w-[560px]">
                  <thead>
                    <tr>
                      {['Tên loại', 'Mô tả', 'Ngày tạo', ''].map(h => (
                        <th key={h || 'actions'}>{h}</th>
                      ))}
                    </tr>
                  </thead>
                  <tbody>
                    {types.map(item => (
                      <tr
                        key={item.id}
                        className="cursor-pointer transition hover:bg-indigo-50/50"
                        onClick={() => openEdit(item)}
                      >
                        <td className="font-medium text-slate-800">{item.name}</td>
                        <td className="max-w-md truncate text-sm text-slate-600">
                          {item.description || '—'}
                        </td>
                        <td className="whitespace-nowrap text-xs text-slate-500">
                          {new Date(item.createdAt).toLocaleString('vi-VN')}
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
                    {types.length === 0 && (
                      <tr>
                        <td colSpan={4} className="py-10 text-center text-sm text-slate-400">
                          Không có loại dữ liệu phù hợp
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
        title="Import loại dữ liệu"
        onUpload={async file => {
          const result = await typesApi.importFile(file);
          await reload();
          return result;
        }}
      />

      <Modal
        open={modalOpen}
        onClose={() => setModalOpen(false)}
        title={editing ? 'Cập nhật loại dữ liệu' : 'Thêm loại dữ liệu'}
        description="Danh mục loại dùng chung trong hệ thống"
        size="md"
      >
        <div className="space-y-4">
          {error && modalOpen && (
            <div className="rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
              {error}
            </div>
          )}

          <div>
            <label className="admin-label">Tên loại</label>
            <input
              className="admin-input"
              value={form.name}
              onChange={e => setForm(f => ({ ...f, name: e.target.value }))}
              placeholder="Loại hợp đồng"
              maxLength={150}
            />
          </div>

          <div>
            <label className="admin-label">Mô tả</label>
            <input
              className="admin-input"
              value={form.description}
              onChange={e => setForm(f => ({ ...f, description: e.target.value }))}
              placeholder="Mô tả ngắn"
              maxLength={255}
            />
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
        title="Xóa loại dữ liệu"
        message={`Xóa loại "${deleteTarget?.name}"?`}
        confirmText="Xóa"
        variant="danger"
      />
    </div>
  );
}
