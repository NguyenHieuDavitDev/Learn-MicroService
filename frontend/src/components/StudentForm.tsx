import { useEffect, useState } from 'react';
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import {
  faCalendar,
  faEnvelope,
  faIdCard,
  faLocationDot,
  faPhone,
  faSpinner,
  faUser,
  faUserGraduate,
  faWandMagicSparkles,
  faXmark,
} from '@fortawesome/free-solid-svg-icons';
import { studentApi } from '../services/studentApi';
import type { ClassRoom } from '../types/classRoom';
import type { CreateStudentRequest, Student } from '../types/student';

interface Props {
  student?: Student | null;
  classes: ClassRoom[];
  onSubmit: (data: CreateStudentRequest) => Promise<void>;
  onCancel: () => void;
  onSuccess?: () => void;
}

const emptyForm = (): CreateStudentRequest => ({
  fullName: '', email: '', phone: '',
  dateOfBirth: '', address: '', classRoomId: null,
});

function Field({
  label, icon, required, children,
}: {
  label: string;
  icon: typeof faUser;
  required?: boolean;
  children: React.ReactNode;
}) {
  return (
    <label className="block">
      <span className="mb-1.5 flex items-center gap-1.5 text-xs font-medium text-slate-600">
        <FontAwesomeIcon icon={icon} className="h-3 w-3 text-slate-400" />
        {label}{required && <span className="text-red-500">*</span>}
      </span>
      {children}
    </label>
  );
}

export function StudentForm({ student, classes, onSubmit, onCancel, onSuccess }: Props) {
  const [form, setForm] = useState<CreateStudentRequest>(emptyForm());
  const [previewCode, setPreviewCode] = useState('');
  const [loadingCode, setLoadingCode] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const isEdit = !!student;

  useEffect(() => {
    if (student) {
      setForm({
        studentCode: student.studentCode,
        fullName: student.fullName,
        email: student.email,
        phone: student.phone ?? '',
        dateOfBirth: student.dateOfBirth,
        address: student.address ?? '',
        classRoomId: student.classRoomId ?? null,
      });
      setPreviewCode(student.studentCode);
      return;
    }

    setForm(emptyForm());
    setLoadingCode(true);
    studentApi.getNextCode()
      .then(code => setPreviewCode(code))
      .catch(() => setPreviewCode('SV001'))
      .finally(() => setLoadingCode(false));
  }, [student]);

  const set = (key: keyof CreateStudentRequest, value: string | number | null) =>
    setForm(prev => ({ ...prev, [key]: value }));

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setSubmitting(true);
    setError(null);
    try {
      const payload: CreateStudentRequest = isEdit
        ? { ...form, studentCode: student!.studentCode }
        : { ...form };
      await onSubmit(payload);
      if (!student) setForm(emptyForm());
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
        <div className="mb-4 rounded-lg border border-red-200 bg-red-50 px-3.5 py-3 text-sm text-red-700">
          {error}
        </div>
      )}

      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
        <Field label="Mã sinh viên" icon={faIdCard}>
          <div className="relative">
            <input
              readOnly
              value={loadingCode && !isEdit ? 'Đang sinh mã...' : previewCode}
              className="admin-input cursor-default bg-slate-50 font-mono text-blue-700"
            />
            {!isEdit && !loadingCode && (
              <span className="pointer-events-none absolute right-3 top-1/2 -translate-y-1/2 text-slate-400">
                <FontAwesomeIcon icon={faWandMagicSparkles} className="h-3.5 w-3.5" title="Tự động" />
              </span>
            )}
          </div>
          {!isEdit && (
            <p className="mt-1 text-[11px] text-slate-400">
              Tự động theo thứ tự SV001, SV002, SV003...
            </p>
          )}
        </Field>
        <Field label="Họ và tên" icon={faUser} required>
          <input required className="admin-input" placeholder="Nguyễn Văn A" value={form.fullName} onChange={e => set('fullName', e.target.value)} />
        </Field>
        <Field label="Email" icon={faEnvelope} required>
          <input required type="email" className="admin-input" placeholder="sv@example.com" value={form.email} onChange={e => set('email', e.target.value)} />
        </Field>
        <Field label="Số điện thoại" icon={faPhone}>
          <input className="admin-input" placeholder="0901234567" value={form.phone} onChange={e => set('phone', e.target.value)} />
        </Field>
        <Field label="Ngày sinh" icon={faCalendar} required>
          <input required type="date" className="admin-input" value={form.dateOfBirth} onChange={e => set('dateOfBirth', e.target.value)} />
        </Field>
        <Field label="Lớp học" icon={faUserGraduate}>
          <select
            className="admin-input"
            value={form.classRoomId ?? ''}
            onChange={e => set('classRoomId', e.target.value === '' ? null : Number(e.target.value))}
          >
            <option value="">— Chưa có lớp —</option>
            {classes.map(c => (
              <option key={c.id} value={c.id}>
                {c.classCode} · {c.name}
              </option>
            ))}
          </select>
        </Field>
        <div className="sm:col-span-2">
          <Field label="Địa chỉ" icon={faLocationDot}>
            <input className="admin-input" placeholder="Hà Nội" value={form.address} onChange={e => set('address', e.target.value)} />
          </Field>
        </div>
      </div>

      <div className="mt-5 flex flex-wrap justify-end gap-2 border-t border-slate-100 pt-5">
        <button type="button" onClick={onCancel} disabled={submitting} className="admin-btn-secondary">
          <FontAwesomeIcon icon={faXmark} />
          Hủy
        </button>
        <button type="submit" disabled={submitting || (loadingCode && !isEdit)} className="admin-btn-primary">
          {submitting && <FontAwesomeIcon icon={faSpinner} spin />}
          {submitting ? 'Đang lưu...' : student ? 'Cập nhật' : 'Thêm sinh viên'}
        </button>
      </div>
    </form>
  );
}
