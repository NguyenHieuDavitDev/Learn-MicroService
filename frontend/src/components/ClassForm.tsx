import { useEffect, useState } from 'react';
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import { faBook, faBuilding, faHashtag, faSpinner, faUsers, faXmark } from '@fortawesome/free-solid-svg-icons';
import type { ClassRoom, CreateClassRequest } from '../types/classRoom';

interface Props {
  classRoom?: ClassRoom | null;
  onSubmit: (data: CreateClassRequest) => Promise<void>;
  onCancel: () => void;
  onSuccess?: () => void;
}

const empty: CreateClassRequest = {
  classCode: '', name: '', description: '', department: '', maxCapacity: 50,
};

export function ClassForm({ classRoom, onSubmit, onCancel, onSuccess }: Props) {
  const [form, setForm] = useState<CreateClassRequest>(empty);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    setForm(classRoom ? {
      classCode: classRoom.classCode, name: classRoom.name,
      description: classRoom.description ?? '', department: classRoom.department ?? '',
      maxCapacity: classRoom.maxCapacity,
    } : empty);
  }, [classRoom]);

  const set = (key: keyof CreateClassRequest, value: string | number) =>
    setForm(prev => ({ ...prev, [key]: value }));

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setSubmitting(true);
    setError(null);
    try {
      await onSubmit(form);
      if (!classRoom) setForm(empty);
      onSuccess?.();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Lưu thất bại');
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <form onSubmit={handleSubmit} className="animate-fade-in">
      {error && (
        <div className="mb-4 rounded-lg border border-red-200 bg-red-50 px-3.5 py-3 text-sm text-red-700">{error}</div>
      )}

      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
        <label className="block text-xs font-medium text-slate-600">
          <span className="mb-1.5 flex items-center gap-1.5"><FontAwesomeIcon icon={faHashtag} className="text-slate-400" />Mã lớp *</span>
          <input required className="admin-input" placeholder="CNTT-K64" value={form.classCode} onChange={e => set('classCode', e.target.value)} />
        </label>
        <label className="block text-xs font-medium text-slate-600">
          <span className="mb-1.5 flex items-center gap-1.5"><FontAwesomeIcon icon={faBook} className="text-slate-400" />Tên lớp *</span>
          <input required className="admin-input" placeholder="Công nghệ thông tin K64" value={form.name} onChange={e => set('name', e.target.value)} />
        </label>
        <label className="block text-xs font-medium text-slate-600">
          <span className="mb-1.5 flex items-center gap-1.5"><FontAwesomeIcon icon={faBuilding} className="text-slate-400" />Khoa / Bộ môn</span>
          <input className="admin-input" placeholder="Công nghệ thông tin" value={form.department} onChange={e => set('department', e.target.value)} />
        </label>
        <label className="block text-xs font-medium text-slate-600">
          <span className="mb-1.5 flex items-center gap-1.5"><FontAwesomeIcon icon={faUsers} className="text-slate-400" />Sức chứa *</span>
          <input required type="number" min={1} max={500} className="admin-input" value={form.maxCapacity} onChange={e => set('maxCapacity', Number(e.target.value))} />
        </label>
        <label className="block text-xs font-medium text-slate-600 sm:col-span-2">
          <span className="mb-1.5 block">Mô tả</span>
          <textarea className="admin-input min-h-[72px] resize-none" placeholder="Mô tả lớp học..." value={form.description} onChange={e => set('description', e.target.value)} />
        </label>
      </div>

      <div className="mt-5 flex flex-wrap justify-end gap-2 border-t border-slate-100 pt-5">
        <button type="button" onClick={onCancel} disabled={submitting} className="admin-btn-secondary">
          <FontAwesomeIcon icon={faXmark} /> Hủy
        </button>
        <button type="submit" disabled={submitting} className="admin-btn-primary">
          {submitting && <FontAwesomeIcon icon={faSpinner} spin />}
          {submitting ? 'Đang lưu...' : classRoom ? 'Cập nhật' : 'Thêm lớp'}
        </button>
      </div>
    </form>
  );
}
