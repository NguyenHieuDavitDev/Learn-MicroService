import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import {
  faBookOpen,
  faPenToSquare,
  faSpinner,
  faTrash,
  faUserGroup,
  faUsers,
} from '@fortawesome/free-solid-svg-icons';
import type { ClassRoom } from '../types/classRoom';

interface Props {
  classes: ClassRoom[];
  loading: boolean;
  selectedId: number | null;
  onSelect: (c: ClassRoom) => void;
  onEdit: (c: ClassRoom) => void;
  onDelete: (classRoom: ClassRoom) => void;
}

export function ClassList({ classes, loading, selectedId, onSelect, onEdit, onDelete }: Props) {
  if (loading) {
    return (
      <div className="flex flex-col items-center gap-3 py-16 text-slate-400">
        <FontAwesomeIcon icon={faSpinner} spin className="h-8 w-8 text-violet-500" />
        <p className="text-sm">Đang tải danh sách lớp...</p>
      </div>
    );
  }

  if (classes.length === 0) {
    return (
      <div className="flex flex-col items-center gap-3 py-16 text-slate-400">
        <div className="flex h-14 w-14 items-center justify-center rounded-xl bg-violet-50">
          <FontAwesomeIcon icon={faBookOpen} className="h-6 w-6 text-violet-300" />
        </div>
        <p className="text-sm font-medium text-slate-600">Chưa có lớp học nào</p>
      </div>
    );
  }

  return (
    <div className="grid gap-3 sm:grid-cols-2">
      {classes.map(c => {
        const pct = Math.round((c.studentCount / c.maxCapacity) * 100);
        const isSelected = selectedId === c.id;
        return (
          <div
            key={c.id}
            onClick={() => onSelect(c)}
            className={`cursor-pointer rounded-xl border p-4 transition ${
              isSelected
                ? 'border-blue-500 bg-blue-50/50 ring-2 ring-blue-100'
                : 'border-slate-200 bg-white hover:border-slate-300 hover:shadow-sm'
            }`}
          >
            <div className="flex items-start justify-between gap-2">
              <div>
                <p className="text-xs font-mono font-semibold text-blue-600">{c.classCode}</p>
                <h3 className="mt-0.5 font-semibold text-slate-800">{c.name}</h3>
                {c.department && <p className="mt-1 text-xs text-slate-500">{c.department}</p>}
              </div>
              <div className="flex gap-1" onClick={e => e.stopPropagation()}>
                <button onClick={() => onEdit(c)} className="flex h-8 w-8 items-center justify-center rounded-md text-slate-500 hover:bg-blue-50 hover:text-blue-600">
                  <FontAwesomeIcon icon={faPenToSquare} className="h-3.5 w-3.5" />
                </button>
                <button onClick={() => onDelete(c)}
                  className="flex h-8 w-8 items-center justify-center rounded-md text-slate-500 hover:bg-red-50 hover:text-red-600">
                  <FontAwesomeIcon icon={faTrash} className="h-3.5 w-3.5" />
                </button>
              </div>
            </div>

            <div className="mt-4">
              <div className="mb-1.5 flex justify-between text-xs text-slate-500">
                <span className="flex items-center gap-1">
                  <FontAwesomeIcon icon={faUsers} className="h-3 w-3" />
                  {c.studentCount}/{c.maxCapacity}
                </span>
                <span className={pct >= 90 ? 'font-medium text-red-600' : pct >= 70 ? 'font-medium text-amber-600' : ''}>
                  {pct}%
                </span>
              </div>
              <div className="h-1.5 overflow-hidden rounded-full bg-slate-100">
                <div
                  className={`h-full rounded-full transition-all ${pct >= 90 ? 'bg-red-500' : pct >= 70 ? 'bg-amber-500' : 'bg-blue-500'}`}
                  style={{ width: `${Math.min(pct, 100)}%` }}
                />
              </div>
            </div>

            <button
              className="mt-3 flex w-full items-center justify-center gap-1.5 rounded-lg border border-slate-200 bg-slate-50 py-2 text-xs font-medium text-slate-700 transition hover:border-blue-200 hover:bg-blue-50 hover:text-blue-700"
              onClick={e => { e.stopPropagation(); onSelect(c); }}
            >
              <FontAwesomeIcon icon={faUserGroup} className="h-3 w-3" />
              Quản lý sinh viên
            </button>
          </div>
        );
      })}
    </div>
  );
}
