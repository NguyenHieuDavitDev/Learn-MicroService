import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import {
  faEnvelope,
  faLink,
  faPenToSquare,
  faSpinner,
  faTrash,
  faUserGroup,
} from '@fortawesome/free-solid-svg-icons';
import { EmptyState } from './ui/EmptyState';
import { Pagination } from './ui/Pagination';
import type { Student } from '../types/student';

interface Props {
  students: Student[];
  loading: boolean;
  page: number;
  totalPages: number;
  totalCount?: number;
  onPageChange: (page: number) => void;
  onEdit: (s: Student) => void;
  onDelete: (student: Student) => void;
  canWrite?: boolean;
  linkedAccounts?: Map<number, { username: string }>;
  highlightStudentId?: number | null;
}

const avatarColors = [
  'from-indigo-500 to-violet-600',
  'from-blue-500 to-cyan-600',
  'from-violet-500 to-purple-600',
  'from-emerald-500 to-teal-600',
];

function Avatar({ name, index }: { name: string; index: number }) {
  const initials = name.split(' ').slice(-2).map(w => w[0]).join('').toUpperCase();
  const color = avatarColors[index % avatarColors.length];
  return (
    <div className={`flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-gradient-to-br ${color} text-xs font-bold text-white shadow-sm`}>
      {initials}
    </div>
  );
}

export function StudentList({
  students, loading, page, totalPages, totalCount, onPageChange, onEdit, onDelete,
  canWrite = true, linkedAccounts, highlightStudentId,
}: Props) {
  if (loading) {
    return (
      <div className="flex flex-col items-center justify-center gap-3 py-20 text-slate-400">
        <FontAwesomeIcon icon={faSpinner} spin className="h-8 w-8 text-indigo-500" />
        <p className="text-sm">Đang tải danh sách học viên...</p>
      </div>
    );
  }

  if (students.length === 0) {
    return (
      <EmptyState
        icon={faUserGroup}
        title="Không có học viên phù hợp"
        description='Thử đổi từ khóa tìm kiếm hoặc nhấn "Thêm học viên"'
        accent="blue"
      />
    );
  }

  return (
    <div>
      <div className="overflow-hidden rounded-xl border border-slate-100">
        <table className="admin-table w-full min-w-[760px]">
          <thead>
            <tr>
              {['Học viên', 'Liên hệ', 'Ngày sinh', 'Lớp', 'Tài khoản', ''].map(h => (
                <th key={h}>{h}</th>
              ))}
            </tr>
          </thead>
          <tbody>
            {students.map((s, i) => {
              const linked = linkedAccounts?.get(s.id);
              const isMine = highlightStudentId === s.id;
              return (
              <tr key={s.id} className={`group ${isMine ? 'bg-indigo-50/40' : ''}`}>
                <td>
                  <div className="flex items-center gap-3">
                    <Avatar name={s.fullName} index={i} />
                    <div>
                      <p className="font-semibold text-slate-800">{s.fullName}</p>
                      <p className="text-xs font-mono text-indigo-600">{s.studentCode}</p>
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
                    <span className="badge badge--neutral">{s.className}</span>
                  ) : (
                    <span className="text-xs text-slate-300">Chưa xếp lớp</span>
                  )}
                </td>
                <td>
                  {linked ? (
                    <span className="badge badge--info text-[10px]">
                      <FontAwesomeIcon icon={faLink} className="h-2.5 w-2.5" />
                      @{linked.username}
                    </span>
                  ) : (
                    <span className="text-xs text-slate-300">—</span>
                  )}
                </td>
                <td>
                  {canWrite ? (
                    <div className="flex justify-end gap-1 opacity-60 transition group-hover:opacity-100">
                      <button onClick={() => onEdit(s)} title="Sửa" className="admin-btn-icon hover:bg-indigo-50 hover:text-indigo-600">
                        <FontAwesomeIcon icon={faPenToSquare} className="h-3.5 w-3.5" />
                      </button>
                      <button onClick={() => onDelete(s)} title="Xóa" className="admin-btn-icon hover:bg-red-50 hover:text-red-600">
                        <FontAwesomeIcon icon={faTrash} className="h-3.5 w-3.5" />
                      </button>
                    </div>
                  ) : (
                    <span className="badge badge--neutral text-[10px]">Chỉ xem</span>
                  )}
                </td>
              </tr>
            );})}
          </tbody>
        </table>
      </div>

      <Pagination page={page} totalPages={totalPages} totalCount={totalCount} onPageChange={onPageChange} />
    </div>
  );
}
