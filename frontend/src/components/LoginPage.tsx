import { useState } from 'react';
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import {
  faArrowRight,
  faBook,
  faGraduationCap,
  faLock,
  faShieldHalved,
  faSpinner,
  faUser,
  faUsers,
} from '@fortawesome/free-solid-svg-icons';
import { useAuth } from '../context/AuthContext';

const demoAccounts = [
  { user: 'admin', pass: 'Admin@123', role: 'Quản trị', color: 'from-violet-500 to-purple-600' },
  { user: 'teacher', pass: 'Teacher@123', role: 'Giáo viên', color: 'from-blue-500 to-indigo-600' },
  { user: 'student', pass: 'Student@123', role: 'Học viên', color: 'from-emerald-500 to-teal-600' },
];

export function LoginPage() {
  const { login } = useAuth();
  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setSubmitting(true);
    try {
      await login({ username, password });
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Đăng nhập thất bại');
    } finally {
      setSubmitting(false);
    }
  };

  const fillDemo = (user: string, pass: string) => {
    setUsername(user);
    setPassword(pass);
    setError(null);
  };

  return (
    <div className="flex min-h-screen">
      {/* Brand panel */}
      <div className="relative hidden w-[45%] overflow-hidden bg-[#0c0f1a] lg:flex lg:flex-col lg:justify-between">
        <div className="absolute inset-0 bg-gradient-to-br from-indigo-600/20 via-transparent to-violet-600/10" />
        <div className="absolute -left-20 -top-20 h-72 w-72 rounded-full bg-indigo-500/10 blur-3xl" />
        <div className="absolute -bottom-20 -right-10 h-80 w-80 rounded-full bg-violet-500/10 blur-3xl" />

        <div className="relative z-10 p-10">
          <div className="flex items-center gap-3">
            <div className="flex h-11 w-11 items-center justify-center rounded-xl bg-gradient-to-br from-indigo-500 to-violet-600 text-white shadow-lg shadow-indigo-500/30">
              <FontAwesomeIcon icon={faGraduationCap} className="h-5 w-5" />
            </div>
            <div>
              <p className="text-base font-bold text-white">Student Management</p>
              <p className="text-xs text-slate-400">Microservice Platform</p>
            </div>
          </div>
        </div>

        <div className="relative z-10 px-10 pb-16">
          <h2 className="text-3xl font-bold leading-tight text-white">
            Quản lý học viên<br />
            <span className="bg-gradient-to-r from-indigo-400 to-violet-400 bg-clip-text text-transparent">
              thông minh & hiện đại
            </span>
          </h2>
          <p className="mt-4 max-w-sm text-sm leading-relaxed text-slate-400">
            Hệ thống microservice với phân quyền theo vai trò, đồng bộ sự kiện qua RabbitMQ và giao diện trực quan.
          </p>

          <div className="mt-10 space-y-4">
            {[
              { icon: faUsers, text: 'Quản lý hồ sơ học viên' },
              { icon: faBook, text: 'Ghi danh & quản lý lớp học' },
              { icon: faShieldHalved, text: 'Phân quyền Admin · Teacher · Student' },
            ].map(({ icon, text }) => (
              <div key={text} className="flex items-center gap-3 text-sm text-slate-300">
                <div className="flex h-8 w-8 items-center justify-center rounded-lg bg-white/5 ring-1 ring-white/10">
                  <FontAwesomeIcon icon={icon} className="h-3.5 w-3.5 text-indigo-400" />
                </div>
                {text}
              </div>
            ))}
          </div>
        </div>
      </div>

      {/* Form panel */}
      <div className="flex flex-1 items-center justify-center p-6 sm:p-10">
        <div className="w-full max-w-md animate-fade-in-up">
          <div className="mb-8 lg:hidden">
            <div className="flex items-center gap-3">
              <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-gradient-to-br from-indigo-600 to-violet-600 text-white">
                <FontAwesomeIcon icon={faGraduationCap} className="h-5 w-5" />
              </div>
              <p className="text-lg font-bold text-slate-900">Student Management</p>
            </div>
          </div>

          <div className="mb-8">
            <h1 className="text-2xl font-bold text-slate-900">Chào mừng trở lại</h1>
            <p className="mt-1.5 text-sm text-slate-500">Đăng nhập để truy cập bảng điều khiển</p>
          </div>

          <form onSubmit={handleSubmit} className="space-y-5">
            <div>
              <label className="admin-label">Tên đăng nhập</label>
              <div className="relative">
                <FontAwesomeIcon icon={faUser} className="pointer-events-none absolute left-3.5 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
                <input
                  type="text"
                  value={username}
                  onChange={e => setUsername(e.target.value)}
                  className="admin-input pl-10"
                  placeholder="Nhập tên đăng nhập"
                  required
                  autoFocus
                />
              </div>
            </div>

            <div>
              <label className="admin-label">Mật khẩu</label>
              <div className="relative">
                <FontAwesomeIcon icon={faLock} className="pointer-events-none absolute left-3.5 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
                <input
                  type="password"
                  value={password}
                  onChange={e => setPassword(e.target.value)}
                  className="admin-input pl-10"
                  placeholder="••••••••"
                  required
                />
              </div>
            </div>

            {error && (
              <div className="alert-error">
                <span className="h-1.5 w-1.5 shrink-0 rounded-full bg-red-500" />
                {error}
              </div>
            )}

            <button type="submit" disabled={submitting} className="admin-btn-primary w-full py-3">
              {submitting ? (
                <><FontAwesomeIcon icon={faSpinner} spin /> Đang đăng nhập...</>
              ) : (
                <>Đăng nhập <FontAwesomeIcon icon={faArrowRight} className="h-3.5 w-3.5" /></>
              )}
            </button>
          </form>

          <div className="mt-8">
            <p className="mb-3 text-xs font-semibold uppercase tracking-wider text-slate-400">Tài khoản demo</p>
            <div className="space-y-2">
              {demoAccounts.map(({ user, pass, role, color }) => (
                <button
                  key={user}
                  type="button"
                  onClick={() => fillDemo(user, pass)}
                  className="group flex w-full items-center gap-3 rounded-xl border border-slate-200/80 bg-white p-3 text-left transition hover:border-indigo-200 hover:shadow-sm"
                >
                  <div className={`flex h-9 w-9 shrink-0 items-center justify-center rounded-lg bg-gradient-to-br ${color} text-xs font-bold text-white`}>
                    {user[0].toUpperCase()}
                  </div>
                  <div className="min-w-0 flex-1">
                    <p className="text-sm font-medium text-slate-800">{user}</p>
                    <p className="text-xs text-slate-400">{role}</p>
                  </div>
                  <FontAwesomeIcon icon={faArrowRight} className="h-3 w-3 text-slate-300 transition group-hover:text-indigo-500" />
                </button>
              ))}
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
