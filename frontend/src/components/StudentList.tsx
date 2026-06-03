import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import {
  faChevronLeft,
  faChevronRight,
  faEnvelope,
  faPenToSquare,
  faSpinner,
  faTrash,
  faUserGroup,
} from '@fortawesome/free-solid-svg-icons';
import type { Student } from '../types/student';

interface Props {
  students: Student[];
  loading: boolean;
  page: number;
  totalPages: number;
  onPageChange: (page: number) => void;
  onEdit: (s: Student) => void;
  onDelete: (student: Student) => void;
}

function Avatar({ name }: { name: string }) {
  const initials = name.split(' ').slice(-2).map(w => w[0]).join('').toUpperCase();
  return (
    <div className="flex h-9 w-9 shrink-0 items-center justify-center rounded-full bg-blue-600 text-xs font-semibold text-white">
      {initials}
    </div>
  );
}

export function StudentList({ students, loading, page, totalPages, onPageChange, onEdit, onDelete }: Props) {
  if (loading) {
    return (
      <div className="flex flex-col items-center justify-center gap-3 py-16 text-slate-400">
        <FontAwesomeIcon icon={faSpinner} spin className="h-8 w-8 text-blue-500" />
        <p className="text-sm">Đang tải danh sách sinh viên...</p>
      </div>
    );
  }

  if (students.length === 0) {
    return (
      <div className="flex flex-col items-center justify-center gap-3 py-16 text-slate-400">
        <div className="flex h-14 w-14 items-center justify-center rounded-xl bg-slate-100">
          <FontAwesomeIcon icon={faUserGroup} className="h-6 w-6 text-slate-300" />
        </div>
        <p className="text-sm font-medium text-slate-600">Chưa có sinh viên nào</p>
        <p className="text-xs text-slate-400">Nhấn &quot;Thêm sinh viên&quot; để tạo mới</p>
      </div>
    );
  }

  return (
    <div>
      <div className="overflow-x-auto rounded-lg border border-slate-200">
        <table className="admin-table w-full min-w-[640px]">
          <thead>
            <tr>
              {['Sinh viên', 'Liên hệ', 'Ngày sinh', 'Lớp', ''].map(h => (
                <th key={h}>{h}</th>
              ))}
            </tr>
          </thead>
          <tbody>
            {students.map(s => (
              <tr key={s.id} className="group">
                <td>
                  <div className="flex items-center gap-3">
                    <Avatar name={s.fullName} />
                    <div>
                      <p className="font-medium text-slate-800">{s.fullName}</p>
                      <p className="text-xs font-mono text-blue-600">{s.studentCode}</p>
                    </div>
                  </div>
                </td>
                <td>
                  <p className="flex items-center gap-1.5 text-slate-600">
                    <FontAwesomeIcon icon={faEnvelope} className="h-3 w-3 text-slate-300" />
                    {s.email}
                  </p>
                  <p className="mt-0.5 text-xs text-slate-400">{s.phone ?? '—'}</p>
                </td>
                <td className="text-slate-600">{s.dateOfBirth}</td>
                <td>
                  {s.className ? (
                    <span className="inline-flex rounded-md bg-slate-100 px-2 py-1 text-xs font-medium text-slate-700" title={s.classCode}>
                      {s.className}
                    </span>
                  ) : (
                    <span className="text-slate-300">—</span>
                  )}
                </td>
                <td>
                  <div className="flex justify-end gap-1">
                    <button
                      onClick={() => onEdit(s)}
                      title="Sửa"
                      className="flex h-8 w-8 items-center justify-center rounded-md text-slate-500 transition hover:bg-blue-50 hover:text-blue-600"
                    >
                      <FontAwesomeIcon icon={faPenToSquare} className="h-3.5 w-3.5" />
                    </button>
                    <button
                      onClick={() => onDelete(s)}
                      title="Xóa"
                      className="flex h-8 w-8 items-center justify-center rounded-md text-slate-500 transition hover:bg-red-50 hover:text-red-600"
                    >
                      <FontAwesomeIcon icon={faTrash} className="h-3.5 w-3.5" />
                    </button>
                  </div>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      {totalPages > 1 && (
        <div className="mt-4 flex items-center justify-between border-t border-slate-100 pt-4">
          <p className="text-xs text-slate-500">Trang {page} / {totalPages}</p>
          <div className="flex gap-2">
            <button
              disabled={page <= 1}
              onClick={() => onPageChange(page - 1)}
              className="admin-btn-secondary py-1.5 text-xs disabled:opacity-40"
            >
              <FontAwesomeIcon icon={faChevronLeft} className="h-3 w-3" /> Trước
            </button>
            <button
              disabled={page >= totalPages}
              onClick={() => onPageChange(page + 1)}
              className="admin-btn-secondary py-1.5 text-xs disabled:opacity-40"
            >
              Sau <FontAwesomeIcon icon={faChevronRight} className="h-3 w-3" />
            </button>
          </div>
        </div>
      )}
    </div>
  );
}
