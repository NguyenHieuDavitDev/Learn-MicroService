import { useRef, useState } from 'react';
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import { faSpinner, faUpload } from '@fortawesome/free-solid-svg-icons';
import type { ImportResult } from '../../types/paging';
import { Modal } from './Modal';

interface Props {
  open: boolean;
  onClose: () => void;
  title?: string;
  onUpload: (file: File) => Promise<ImportResult>;
}

export function ImportModal({ open, onClose, title = 'Import dữ liệu', onUpload }: Props) {
  const inputRef = useRef<HTMLInputElement>(null);
  const [file, setFile] = useState<File | null>(null);
  const [uploading, setUploading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [result, setResult] = useState<ImportResult | null>(null);

  const reset = () => {
    setFile(null);
    setError(null);
    setResult(null);
    if (inputRef.current) inputRef.current.value = '';
  };

  const handleClose = () => {
    reset();
    onClose();
  };

  const handleUpload = async () => {
    if (!file) {
      setError('Chưa chọn file');
      return;
    }
    setUploading(true);
    setError(null);
    try {
      const res = await onUpload(file);
      setResult(res);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Import thất bại');
    } finally {
      setUploading(false);
    }
  };

  return (
    <Modal open={open} onClose={handleClose} title={title} description="Hỗ trợ CSV và Excel (.xlsx) · upsert theo khóa nghiệp vụ" size="lg">
      <div className="space-y-4">
        {error && <div className="alert-error">{error}</div>}

        {!result && (
          <>
            <input
              ref={inputRef}
              type="file"
              accept=".csv,.xlsx,application/vnd.openxmlformats-officedocument.spreadsheetml.sheet,text/csv"
              className="hidden"
              onChange={e => setFile(e.target.files?.[0] ?? null)}
            />
            <button type="button" className="admin-btn-secondary w-full justify-center py-6" onClick={() => inputRef.current?.click()}>
              <FontAwesomeIcon icon={faUpload} />
              {file ? file.name : 'Chọn file CSV / Excel'}
            </button>
            <div className="flex justify-end gap-2">
              <button type="button" className="admin-btn-secondary" onClick={handleClose}>Hủy</button>
              <button type="button" className="admin-btn-primary" disabled={!file || uploading} onClick={() => void handleUpload()}>
                {uploading ? <><FontAwesomeIcon icon={faSpinner} spin /> Đang import...</> : 'Import'}
              </button>
            </div>
          </>
        )}

        {result && (
          <>
            <div className="grid grid-cols-3 gap-2 text-center text-sm">
              <div className="rounded-lg bg-emerald-50 p-3">
                <p className="text-lg font-bold text-emerald-700">{result.created}</p>
                <p className="text-xs text-emerald-600">Tạo mới</p>
              </div>
              <div className="rounded-lg bg-sky-50 p-3">
                <p className="text-lg font-bold text-sky-700">{result.updated}</p>
                <p className="text-xs text-sky-600">Cập nhật</p>
              </div>
              <div className="rounded-lg bg-amber-50 p-3">
                <p className="text-lg font-bold text-amber-700">{result.errors?.length ?? 0}</p>
                <p className="text-xs text-amber-600">Lỗi</p>
              </div>
            </div>
            {result.errors?.length > 0 && (
              <div className="max-h-48 overflow-auto rounded-lg border border-red-100 bg-red-50/50 p-3 text-xs text-red-700">
                {result.errors.slice(0, 50).map((e, i) => (
                  <p key={`${e.rowNumber}-${i}`}>Dòng {e.rowNumber}: {e.message}</p>
                ))}
                {result.errors.length > 50 && <p>… và {result.errors.length - 50} lỗi khác</p>}
              </div>
            )}
            <div className="flex justify-end">
              <button type="button" className="admin-btn-primary" onClick={handleClose}>Đóng</button>
            </div>
          </>
        )}
      </div>
    </Modal>
  );
}
