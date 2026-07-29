import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import {
  faBookOpen,
  faPenToSquare,
  faSpinner,
  faTrash,
  faUserGroup,
  faUsers,
} from '@fortawesome/free-solid-svg-icons';
import { EmptyState } from './ui/EmptyState';
import { Pagination } from './ui/Pagination';
import type { ClassRoom } from '../types/classRoom';

interface Props {
  classes: ClassRoom[];
  loading: boolean;
  page: number;
  totalPages: number;
  totalCount?: number;
  onPageChange: (page: number) => void;
  selectedId: number | null;
  onSelect: (c: ClassRoom) => void;
  onEdit: (c: ClassRoom) => void;
  onDelete: (classRoom: ClassRoom) => void;
  canWrite?: boolean;
}

export function ClassList({
  classes, loading, page, totalPages, totalCount, onPageChange,
  selectedId, onSelect, onEdit, onDelete, canWrite = true,
}: Props) {
  if (loading) {
    return (
      <div className="flex flex-col items-center gap-3 py-20 text-slate-400">
        <FontAwesomeIcon icon={faSpinner} spin className="h-8 w-8 text-violet-500" />
        <p className="text-sm">Đang tải danh sách lớp...</p>
      </div>
    );
  }

  if (classes.length === 0) {
    return (
      <EmptyState
        icon={faBookOpen}
        title="Không có lớp phù hợp"
        description='Thử đổi từ khóa tìm kiếm hoặc nhấn "Thêm lớp học"'
        accent="violet"
      />
    );
  }

  return (
    <div>
    <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-3">
      {classes.map(c => {
        const pct = Math.round((c.studentCount / c.maxCapacity) * 100);
        const isSelected = selectedId === c.id;
        const barColor = pct >= 90 ? 'from-red-500 to-rose-500' : pct >= 70 ? 'from-amber-400 to-orange-500' : 'from-indigo-500 to-violet-500';

        return (
          <div
            key={c.id}
            onClick={() => onSelect(c)}
            className={`group cursor-pointer rounded-2xl border bg-white p-5 transition-all duration-200 ${
              isSelected
                ? 'border-indigo-300 shadow-md shadow-indigo-100 ring-2 ring-indigo-100'
                : 'border-slate-200/80 hover:-translate-y-0.5 hover:border-slate-300 hover:shadow-md hover:shadow-slate-200/50'
            }`}
          >
            <div className="flex items-start justify-between gap-2">
              <div className="min-w-0">
                <span className="badge badge--info font-mono text-[10px]">{c.classCode}</span>
                <h3 className="mt-2 truncate font-bold text-slate-800">{c.name}</h3>
                {c.department && <p className="mt-0.5 text-xs text-slate-400">{c.department}</p>}
              </div>
              {canWrite && (
                <div className="flex gap-0.5 opacity-0 transition group-hover:opacity-100" onClick={e => e.stopPropagation()}>
                  <button onClick={() => onEdit(c)} className="admin-btn-icon hover:bg-indigo-50 hover:text-indigo-600">
                    <FontAwesomeIcon icon={faPenToSquare} className="h-3.5 w-3.5" />
                  </button>
                  <button onClick={() => onDelete(c)} className="admin-btn-icon hover:bg-red-50 hover:text-red-600">
                    <FontAwesomeIcon icon={faTrash} className="h-3.5 w-3.5" />
                  </button>
                </div>
              )}
            </div>

            <div className="mt-5">
              <div className="mb-2 flex justify-between text-xs">
                <span className="flex items-center gap-1.5 font-medium text-slate-500">
                  <FontAwesomeIcon icon={faUsers} className="h-3 w-3" />
                  {c.studentCount}/{c.maxCapacity} học viên
                </span>
                <span className={`font-semibold ${pct >= 90 ? 'text-red-600' : pct >= 70 ? 'text-amber-600' : 'text-indigo-600'}`}>
                  {pct}%
                </span>
              </div>
              <div className="h-2 overflow-hidden rounded-full bg-slate-100">
                <div
                  className={`h-full rounded-full bg-gradient-to-r transition-all duration-500 ${barColor}`}
                  style={{ width: `${Math.min(pct, 100)}%` }}
                />
              </div>
            </div>

            <button
              className="mt-4 flex w-full items-center justify-center gap-2 rounded-xl border border-slate-200 bg-slate-50 py-2.5 text-xs font-semibold text-slate-600 transition hover:border-indigo-200 hover:bg-indigo-50 hover:text-indigo-700"
              onClick={e => { e.stopPropagation(); onSelect(c); }}
            >
              <FontAwesomeIcon icon={faUserGroup} className="h-3 w-3" />
              Quản lý học viên
            </button>
          </div>
        );
      })}
    </div>
    <Pagination page={page} totalPages={totalPages} totalCount={totalCount} onPageChange={onPageChange} />
    </div>
  );
}
