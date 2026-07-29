import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import { faGraduationCap } from '@fortawesome/free-solid-svg-icons';

export function PageLoader() {
  return (
    <div className="flex min-h-screen flex-col items-center justify-center gap-6 bg-[var(--color-surface)]">
      <div className="relative">
        <div className="absolute inset-0 animate-ping rounded-2xl bg-indigo-400/20" style={{ animationDuration: '2s' }} />
        <div className="relative flex h-16 w-16 items-center justify-center rounded-2xl bg-gradient-to-br from-indigo-600 to-violet-600 text-white shadow-xl shadow-indigo-500/30">
          <FontAwesomeIcon icon={faGraduationCap} className="h-8 w-8" />
        </div>
      </div>
      <div className="text-center">
        <p className="text-sm font-semibold text-slate-700">Student Management</p>
        <p className="mt-1 text-xs text-slate-400">Đang khởi tạo phiên làm việc...</p>
      </div>
      <div className="flex gap-1">
        {[0, 1, 2].map(i => (
          <span
            key={i}
            className="h-1.5 w-1.5 rounded-full bg-indigo-400"
            style={{ animation: `pulse-soft 1.2s ease-in-out ${i * 0.2}s infinite` }}
          />
        ))}
      </div>
    </div>
  );
}
