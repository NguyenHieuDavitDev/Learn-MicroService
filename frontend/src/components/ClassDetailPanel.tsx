import { useMemo, useState } from 'react';
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import {
  faCheck,
  faSpinner,
  faUserMinus,
  faUserPlus,
} from '@fortawesome/free-solid-svg-icons';
import { Modal } from './ui/Modal';
import type { ClassRoomDetail } from '../types/classRoom';
import type { Student } from '../types/student';

interface Props {
  detail: ClassRoomDetail | null;
  loading: boolean;
  allStudents: Student[];
  onEnroll: (studentIds: number[]) => Promise<void>;
  onUnenrollRequest: (studentId: number, fullName: string) => void;
}

export function ClassDetailPanel({ detail, loading, allStudents, onEnroll, onUnenrollRequest }: Props) {
  const [showEnrollModal, setShowEnrollModal] = useState(false);
  const [selected, setSelected] = useState<Set<number>>(new Set());
  const [submitting, setSubmitting] = useState(false);

  const availableStudents = useMemo(() => {
    if (!detail) return [];
    const enrolled = new Set(detail.students.map(s => s.studentId));
    return allStudents.filter(s => !enrolled.has(s.id));
  }, [detail, allStudents]);

  const toggle = (id: number) => {
    setSelected(prev => {
      const next = new Set(prev);
      if (next.has(id)) next.delete(id); else next.add(id);
      return next;
    });
  };

  const handleEnroll = async () => {
    if (selected.size === 0) return;
    setSubmitting(true);
    try {
      await onEnroll([...selected]);
      setSelected(new Set());
      setShowEnrollModal(false);
    } finally {
      setSubmitting(false);
    }
  };

  const closeEnrollModal = () => {
    setShowEnrollModal(false);
    setSelected(new Set());
  };

  if (loading) {
    return (
      <div className="flex items-center justify-center gap-3 py-12 text-slate-400">
        <FontAwesomeIcon icon={faSpinner} spin className="text-blue-500" />
        <span className="text-sm">Đang tải chi tiết lớp...</span>
      </div>
    );
  }

  if (!detail) return null;

  return (
    <>
      <div className="mb-4 flex flex-wrap items-center gap-3 rounded-lg border border-blue-100 bg-blue-50/50 px-4 py-3">
        <div className="flex-1">
          <p className="text-xs font-mono font-semibold text-blue-600">{detail.classCode}</p>
          <p className="text-sm text-slate-600">
            {detail.students.length}/{detail.maxCapacity} sinh viên
            {detail.department && ` · ${detail.department}`}
          </p>
        </div>
        <button
          onClick={() => setShowEnrollModal(true)}
          disabled={availableStudents.length === 0}
          className="admin-btn-primary py-2 disabled:opacity-50"
        >
          <FontAwesomeIcon icon={faUserPlus} />
          Ghi danh sinh viên
        </button>
      </div>

      <div className="overflow-hidden rounded-lg border border-slate-200">
        <div className="border-b border-slate-200 bg-slate-50 px-4 py-2.5">
          <h3 className="text-xs font-semibold uppercase tracking-wide text-slate-500">
            Sinh viên trong lớp ({detail.students.length})
          </h3>
        </div>
        {detail.students.length === 0 ? (
          <p className="px-4 py-10 text-center text-sm text-slate-400">Lớp chưa có sinh viên</p>
        ) : (
          <ul className="divide-y divide-slate-100">
            {detail.students.map(s => (
              <li key={s.studentId} className="flex items-center justify-between gap-3 px-4 py-3 hover:bg-slate-50">
                <div>
                  <p className="text-sm font-medium text-slate-800">{s.fullName}</p>
                  <p className="text-xs text-slate-500">{s.studentCode} · {s.email}</p>
                  <p className="mt-0.5 text-xs text-slate-400">
                    Ghi danh: {new Date(s.enrolledAt).toLocaleDateString('vi-VN')}
                  </p>
                </div>
                <button
                  onClick={() => onUnenrollRequest(s.studentId, s.fullName)}
                  className="flex h-8 w-8 shrink-0 items-center justify-center rounded-md text-slate-500 hover:bg-red-50 hover:text-red-600"
                  title="Hủy ghi danh"
                >
                  <FontAwesomeIcon icon={faUserMinus} className="h-3.5 w-3.5" />
                </button>
              </li>
            ))}
          </ul>
        )}
      </div>

      <Modal
        open={showEnrollModal}
        onClose={closeEnrollModal}
        title="Ghi danh sinh viên"
        description={`Chọn sinh viên thêm vào lớp ${detail.name}`}
        size="lg"
        closeOnBackdrop={!submitting}
      >
        {availableStudents.length === 0 ? (
          <p className="text-sm text-slate-500">Tất cả sinh viên đã có trong lớp này.</p>
        ) : (
          <div className="admin-scroll max-h-72 space-y-0.5 overflow-y-auto rounded-lg border border-slate-200 p-1">
            {availableStudents.map(s => (
              <label
                key={s.id}
                className="flex cursor-pointer items-center gap-3 rounded-md px-3 py-2.5 hover:bg-slate-50"
              >
                <input
                  type="checkbox"
                  checked={selected.has(s.id)}
                  onChange={() => toggle(s.id)}
                  className="h-4 w-4 rounded border-slate-300 text-blue-600 focus:ring-blue-500"
                />
                <div>
                  <p className="text-sm font-medium text-slate-800">{s.fullName}</p>
                  <p className="text-xs text-slate-500">{s.studentCode} · {s.email}</p>
                </div>
              </label>
            ))}
          </div>
        )}
        <div className="mt-5 flex justify-end gap-2 border-t border-slate-100 pt-4">
          <button type="button" onClick={closeEnrollModal} disabled={submitting} className="admin-btn-secondary">
            Hủy
          </button>
          <button
            type="button"
            onClick={handleEnroll}
            disabled={selected.size === 0 || submitting}
            className="admin-btn-primary disabled:opacity-50"
          >
            {submitting ? <FontAwesomeIcon icon={faSpinner} spin /> : <FontAwesomeIcon icon={faCheck} />}
            Ghi danh {selected.size > 0 ? `(${selected.size})` : ''}
          </button>
        </div>
      </Modal>
    </>
  );
}
