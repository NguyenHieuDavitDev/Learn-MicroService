import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import {
  faAnglesLeft,
  faAnglesRight,
  faGraduationCap,
  faRightFromBracket,
  faServer,
  faWaveSquare,
} from '@fortawesome/free-solid-svg-icons';
import type { IconDefinition } from '@fortawesome/fontawesome-svg-core';
import { ROLE_LABELS } from '../../types/auth';
import type { AuthUser } from '../../types/auth';

export type AppTab = 'students' | 'classes' | 'users' | 'roles' | 'permissions' | 'positions' | 'departments' | 'types' | 'contracts' | 'insurance' | 'certificates' | 'experiences' | 'research' | 'courses' | 'chapters' | 'lessons' | 'articles' | 'qa' | 'profiles' | 'sessions' | 'audit';

interface NavItem {
  id: AppTab;
  label: string;
  icon: IconDefinition;
}

interface Props {
  collapsed: boolean;
  onToggle: () => void;
  tab: AppTab;
  onTabChange: (tab: AppTab) => void;
  navItems: NavItem[];
  user: AuthUser | null;
  onLogout: () => void | Promise<void>;
}

export function Sidebar({ collapsed, onToggle, tab, onTabChange, navItems, user, onLogout }: Props) {
  const initials = user?.fullName.split(' ').slice(-2).map(w => w[0]).join('').toUpperCase() ?? '?';

  return (
    <aside
      className={`sidebar fixed inset-y-0 left-0 z-30 flex flex-col bg-[var(--color-sidebar)] transition-[width] duration-300 ease-in-out ${
        collapsed ? 'sidebar--collapsed w-[72px]' : 'w-[260px]'
      }`}
    >
      <div className="absolute inset-0 bg-gradient-to-b from-indigo-600/5 to-transparent pointer-events-none" />

      {/* Header */}
      <div className={`relative flex items-center border-b border-[var(--color-sidebar-border)] ${collapsed ? 'justify-center px-2 py-4' : 'gap-3 px-5 py-5'}`}>
        <div className="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-gradient-to-br from-indigo-500 to-violet-600 text-white shadow-lg shadow-indigo-900/40">
          <FontAwesomeIcon icon={faGraduationCap} className="h-5 w-5" />
        </div>
        {!collapsed && (
          <div className="min-w-0 flex-1">
            <p className="truncate text-sm font-bold text-white">Student Admin</p>
            <p className="text-[11px] text-slate-500">Microservice v2</p>
          </div>
        )}
        <button
          type="button"
          onClick={onToggle}
          title={collapsed ? 'Mở rộng sidebar' : 'Thu gọn sidebar'}
          className={`admin-btn-ghost shrink-0 text-slate-400 hover:bg-white/10 hover:text-white ${collapsed ? 'absolute -right-3 top-6 z-10 h-6 w-6 rounded-full bg-slate-800 ring-2 ring-[var(--color-sidebar)]' : ''}`}
        >
          <FontAwesomeIcon icon={collapsed ? faAnglesRight : faAnglesLeft} className="h-3.5 w-3.5" />
        </button>
      </div>

      {/* Nav */}
      <nav className="relative flex-1 space-y-1 overflow-y-auto admin-scroll px-2 py-4">
        {!collapsed && (
          <p className="mb-3 px-3 text-[10px] font-bold uppercase tracking-widest text-slate-600">Điều hướng</p>
        )}
        {navItems.map(({ id, label, icon }) => (
          <button
            key={id}
            type="button"
            onClick={() => onTabChange(id)}
            title={collapsed ? label : undefined}
            className={`nav-item ${tab === id ? 'nav-item--active' : 'nav-item--inactive'} ${collapsed ? 'justify-center px-0' : ''}`}
          >
            <FontAwesomeIcon icon={icon} className={`h-4 w-4 shrink-0 ${tab === id ? 'text-indigo-300' : ''}`} />
            {!collapsed && <span className="truncate">{label}</span>}
          </button>
        ))}
      </nav>

      {/* Footer */}
      <div className={`relative border-t border-[var(--color-sidebar-border)] ${collapsed ? 'p-2' : 'p-4'}`}>
        <div className={`rounded-xl bg-white/5 ring-1 ring-white/5 ${collapsed ? 'p-2' : 'p-3'}`}>
          <div className={`flex items-center ${collapsed ? 'justify-center' : 'gap-3'}`}>
            <div className="flex h-9 w-9 shrink-0 items-center justify-center rounded-lg bg-gradient-to-br from-indigo-500 to-violet-600 text-xs font-bold text-white">
              {initials}
            </div>
            {!collapsed && (
              <div className="min-w-0 flex-1">
                <p className="truncate text-sm font-semibold text-white">{user?.fullName}</p>
                <p className="truncate text-[11px] text-slate-500">
                  {user ? ROLE_LABELS[user.role] : ''}
                </p>
              </div>
            )}
          </div>
          <button
            type="button"
            onClick={onLogout}
            title={collapsed ? 'Đăng xuất' : undefined}
            className={`mt-3 flex w-full items-center justify-center gap-2 rounded-lg bg-white/5 py-2 text-xs font-medium text-slate-400 ring-1 ring-white/5 transition hover:bg-white/10 hover:text-white ${collapsed ? 'px-0' : ''}`}
          >
            <FontAwesomeIcon icon={faRightFromBracket} className="h-3 w-3" />
            {!collapsed && 'Đăng xuất'}
          </button>
        </div>

        {!collapsed && (
          <div className="mt-3 space-y-1">
            <div className="flex items-center justify-between rounded-lg px-3 py-1.5 text-xs">
              <span className="flex items-center gap-2 text-slate-500">
                <FontAwesomeIcon icon={faServer} className="h-3 w-3" /> Gateway
              </span>
              <span className="font-mono text-slate-400">:5080</span>
            </div>
            <div className="flex items-center justify-between rounded-lg px-3 py-1.5 text-xs">
              <span className="flex items-center gap-2 text-slate-500">
                <FontAwesomeIcon icon={faWaveSquare} className="h-3 w-3" /> RabbitMQ
              </span>
              <span className="badge badge--success text-[10px] py-0">
                <span className="h-1.5 w-1.5 animate-pulse rounded-full bg-emerald-500" />
                Live
              </span>
            </div>
          </div>
        )}
      </div>
    </aside>
  );
}
