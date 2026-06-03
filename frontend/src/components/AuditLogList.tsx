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
import type { AuditLog } from '../types/auditLog';

const config: Record<string, { label: string; icon: IconDefinition; dot: string; badge: string }> = {
  StudentCreated: { label: 'SV mới', icon: faPlus, dot: 'bg-emerald-500', badge: 'bg-emerald-50 text-emerald-700 ring-emerald-200' },
  StudentUpdated: { label: 'SV cập nhật', icon: faPenToSquare, dot: 'bg-blue-500', badge: 'bg-blue-50 text-blue-700 ring-blue-200' },
  StudentDeleted: { label: 'SV xóa', icon: faTrash, dot: 'bg-red-500', badge: 'bg-red-50 text-red-700 ring-red-200' },
  ClassCreated: { label: 'Lớp mới', icon: faBook, dot: 'bg-violet-500', badge: 'bg-violet-50 text-violet-700 ring-violet-200' },
  ClassUpdated: { label: 'Lớp cập nhật', icon: faPenToSquare, dot: 'bg-indigo-500', badge: 'bg-indigo-50 text-indigo-700 ring-indigo-200' },
  ClassDeleted: { label: 'Lớp xóa', icon: faTrash, dot: 'bg-red-500', badge: 'bg-red-50 text-red-700 ring-red-200' },
  StudentEnrolled: { label: 'Ghi danh', icon: faUserPlus, dot: 'bg-teal-500', badge: 'bg-teal-50 text-teal-700 ring-teal-200' },
  StudentUnenrolled: { label: 'Hủy ghi danh', icon: faUserMinus, dot: 'bg-amber-500', badge: 'bg-amber-50 text-amber-700 ring-amber-200' },
};

export function AuditLogList({ logs, loading }: { logs: AuditLog[]; loading: boolean }) {
  if (loading) {
    return (
      <div className="flex items-center justify-center gap-3 py-10 text-slate-400">
        <FontAwesomeIcon icon={faSpinner} spin className="text-amber-500" />
        <span className="text-sm">Đang tải nhật ký RabbitMQ...</span>
      </div>
    );
  }

  if (logs.length === 0) {
    return (
      <div className="flex flex-col items-center gap-2 py-10 text-slate-400">
        <FontAwesomeIcon icon={faClockRotateLeft} className="h-6 w-6 text-slate-300" />
        <p className="text-sm">Chưa có sự kiện. Thử thêm/sửa/xóa sinh viên!</p>
      </div>
    );
  }

  return (
    <div className="admin-scroll max-h-80 space-y-0 overflow-y-auto">
      {logs.map((log, i) => {
        const c = config[log.eventType] ?? {
          label: log.eventType, icon: faClockRotateLeft,
          dot: 'bg-slate-400', badge: 'bg-slate-50 text-slate-600 ring-slate-200',
        };
        return (
          <div
            key={log.id}
            className={`animate-fade-in flex gap-4 px-1 py-3 ${i < logs.length - 1 ? 'border-b border-slate-100' : ''}`}
          >
            <div className="flex flex-col items-center pt-1">
              <span className={`h-2.5 w-2.5 shrink-0 rounded-full ${c.dot}`} />
              {i < logs.length - 1 && <div className="mt-1 w-px flex-1 bg-slate-200" />}
            </div>
            <div className="min-w-0 flex-1 pb-1">
              <div className="flex flex-wrap items-center justify-between gap-2">
                <span className={`inline-flex items-center gap-1.5 rounded-md px-2 py-0.5 text-xs font-semibold ring-1 ${c.badge}`}>
                  <FontAwesomeIcon icon={c.icon} className="h-3 w-3" />
                  {c.label}
                </span>
                <time className="text-xs text-slate-400">
                  {new Date(log.occurredAt).toLocaleString('vi-VN')}
                </time>
              </div>
              <p className="mt-1.5 text-sm text-slate-700">{log.message}</p>
            </div>
          </div>
        );
      })}
    </div>
  );
}
