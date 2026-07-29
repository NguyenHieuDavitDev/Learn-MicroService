import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import {
  faBook,
  faClockRotateLeft,
  faPenToSquare,
  faPlus,
  faSpinner,
  faTrash,
  faUserMinus,
  faUserPlus,
} from '@fortawesome/free-solid-svg-icons';
import type { IconDefinition } from '@fortawesome/fontawesome-svg-core';
import { EmptyState } from './ui/EmptyState';
import type { AuditLog } from '../types/auditLog';

const config: Record<string, { label: string; icon: IconDefinition; dot: string; badge: string }> = {
  StudentCreated: { label: 'HV mới', icon: faPlus, dot: 'bg-emerald-500 shadow-emerald-200', badge: 'bg-emerald-50 text-emerald-700 ring-emerald-200/80' },
  StudentUpdated: { label: 'HV cập nhật', icon: faPenToSquare, dot: 'bg-indigo-500 shadow-indigo-200', badge: 'bg-indigo-50 text-indigo-700 ring-indigo-200/80' },
  StudentDeleted: { label: 'HV xóa', icon: faTrash, dot: 'bg-red-500 shadow-red-200', badge: 'bg-red-50 text-red-700 ring-red-200/80' },
  ClassCreated: { label: 'Lớp mới', icon: faBook, dot: 'bg-violet-500 shadow-violet-200', badge: 'bg-violet-50 text-violet-700 ring-violet-200/80' },
  ClassUpdated: { label: 'Lớp cập nhật', icon: faPenToSquare, dot: 'bg-blue-500 shadow-blue-200', badge: 'bg-blue-50 text-blue-700 ring-blue-200/80' },
  ClassDeleted: { label: 'Lớp xóa', icon: faTrash, dot: 'bg-red-500 shadow-red-200', badge: 'bg-red-50 text-red-700 ring-red-200/80' },
  StudentEnrolled: { label: 'Ghi danh', icon: faUserPlus, dot: 'bg-teal-500 shadow-teal-200', badge: 'bg-teal-50 text-teal-700 ring-teal-200/80' },
  StudentUnenrolled: { label: 'Hủy ghi danh', icon: faUserMinus, dot: 'bg-amber-500 shadow-amber-200', badge: 'bg-amber-50 text-amber-700 ring-amber-200/80' },
};

export function AuditLogList({ logs, loading }: { logs: AuditLog[]; loading: boolean }) {
  if (loading) {
    return (
      <div className="flex items-center justify-center gap-3 py-12 text-slate-400">
        <FontAwesomeIcon icon={faSpinner} spin className="text-amber-500" />
        <span className="text-sm">Đang tải nhật ký sự kiện...</span>
      </div>
    );
  }

  if (logs.length === 0) {
    return (
      <EmptyState
        icon={faClockRotateLeft}
        title="Chưa có sự kiện"
        description="Thử thêm, sửa hoặc xóa học viên để xem nhật ký"
        accent="amber"
      />
    );
  }

  return (
    <div className="admin-scroll max-h-96 space-y-0 overflow-y-auto pr-1">
      {logs.map((log, i) => {
        const c = config[log.eventType] ?? {
          label: log.eventType, icon: faClockRotateLeft,
          dot: 'bg-slate-400', badge: 'bg-slate-50 text-slate-600 ring-slate-200/80',
        };
        return (
          <div
            key={log.id}
            className={`animate-fade-in flex gap-4 rounded-xl px-2 py-3.5 transition hover:bg-slate-50/80 ${i < logs.length - 1 ? 'border-b border-slate-50' : ''}`}
            style={{ animationDelay: `${i * 0.03}s` }}
          >
            <div className="flex flex-col items-center pt-1.5">
              <span className={`h-3 w-3 shrink-0 rounded-full shadow-md ${c.dot}`} />
              {i < logs.length - 1 && <div className="mt-1.5 w-px flex-1 bg-gradient-to-b from-slate-200 to-transparent" />}
            </div>
            <div className="min-w-0 flex-1 pb-0.5">
              <div className="flex flex-wrap items-center justify-between gap-2">
                <span className={`inline-flex items-center gap-1.5 rounded-full px-2.5 py-0.5 text-xs font-semibold ring-1 ${c.badge}`}>
                  <FontAwesomeIcon icon={c.icon} className="h-3 w-3" />
                  {c.label}
                </span>
                <time className="text-[11px] font-medium text-slate-400">
                  {new Date(log.occurredAt).toLocaleString('vi-VN')}
                </time>
              </div>
              <p className="mt-2 text-sm leading-relaxed text-slate-600">{log.message}</p>
            </div>
          </div>
        );
      })}
    </div>
  );
}
