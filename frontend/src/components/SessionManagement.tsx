import { useCallback, useEffect, useState } from 'react';
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import {
  faBan,
  faDesktop,
  faRightFromBracket,
  faSpinner,
} from '@fortawesome/free-solid-svg-icons';
import { authApi } from '../services/authApi';
import type { AuthSession } from '../types/auth';
import { ConfirmDialog } from './ui/ConfirmDialog';

function formatDt(iso: string) {
  try {
    return new Date(iso).toLocaleString('vi-VN');
  } catch {
    return iso;
  }
}

export function SessionManagement() {
  const [sessions, setSessions] = useState<AuthSession[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [revokeTarget, setRevokeTarget] = useState<AuthSession | null>(null);
  const [logoutAllOpen, setLogoutAllOpen] = useState(false);
  const [busy, setBusy] = useState(false);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      setSessions(await authApi.getSessions());
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Không tải được danh sách phiên');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => { void load(); }, [load]);

  const handleRevoke = async () => {
    if (!revokeTarget) return;
    setBusy(true);
    try {
      await authApi.revokeSession(revokeTarget.id);
      setRevokeTarget(null);
      if (revokeTarget.isCurrent) {
        window.location.reload();
        return;
      }
      await load();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Thu hồi thất bại');
    } finally {
      setBusy(false);
    }
  };

  const handleLogoutAll = async () => {
    setBusy(true);
    try {
      await authApi.logoutAll(true);
      setLogoutAllOpen(false);
      await load();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Đăng xuất tất cả thất bại');
    } finally {
      setBusy(false);
    }
  };

  return (
    <div>
      <div className="mb-4 flex items-center justify-between gap-3">
        <div>
          <h2 className="flex items-center gap-2 text-sm font-bold text-slate-800">
            <FontAwesomeIcon icon={faDesktop} className="text-indigo-600" />
            Phiên đăng nhập
          </h2>
          <p className="mt-0.5 text-xs text-slate-400">
            Theo dõi JWT / refresh token theo thiết bị — thu hồi hoặc đăng xuất đa thiết bị
          </p>
        </div>
        <button
          type="button"
          onClick={() => setLogoutAllOpen(true)}
          className="admin-btn-secondary text-red-600"
          disabled={busy}
        >
          <FontAwesomeIcon icon={faRightFromBracket} className="h-3.5 w-3.5" />
          Đăng xuất thiết bị khác
        </button>
      </div>

      {error && <div className="alert-error mb-4">{error}</div>}

      <div className="admin-card">
        <div className="admin-card-body pt-0">
          {loading ? (
            <div className="flex justify-center py-16 text-slate-400">
              <FontAwesomeIcon icon={faSpinner} spin className="h-8 w-8" />
            </div>
          ) : sessions.length === 0 ? (
            <p className="py-10 text-center text-sm text-slate-400">Chưa có phiên nào</p>
          ) : (
            <div className="overflow-x-auto rounded-xl border border-slate-100">
              <table className="admin-table w-full min-w-[640px]">
                <thead>
                  <tr>
                    {['Phiên (Token Id)', 'Tạo lúc', 'Hết hạn refresh', 'Trạng thái', ''].map(h => (
                      <th key={h}>{h}</th>
                    ))}
                  </tr>
                </thead>
                <tbody>
                  {sessions.map(s => (
                    <tr key={s.id} className={s.isCurrent ? 'bg-indigo-50/40' : undefined}>
                      <td>
                        <p className="font-mono text-xs text-slate-700">{s.id}</p>
                        {s.isCurrent && (
                          <span className="mt-1 inline-block text-[10px] font-bold uppercase tracking-wide text-indigo-600">
                            Thiết bị hiện tại
                          </span>
                        )}
                      </td>
                      <td className="text-sm text-slate-600">{formatDt(s.createdAt)}</td>
                      <td className="text-sm text-slate-600">{formatDt(s.expiredAt)}</td>
                      <td>
                        {s.isActive ? (
                          <span className="text-xs font-semibold text-emerald-600">Đang hoạt động</span>
                        ) : s.revokedAt ? (
                          <span className="text-xs font-semibold text-red-500">
                            Đã thu hồi · {formatDt(s.revokedAt)}
                          </span>
                        ) : (
                          <span className="text-xs font-semibold text-slate-400">Hết hạn</span>
                        )}
                      </td>
                      <td className="text-right">
                        {s.isActive && (
                          <button
                            type="button"
                            className="admin-btn-icon text-red-500"
                            title="Thu hồi token"
                            onClick={() => setRevokeTarget(s)}
                          >
                            <FontAwesomeIcon icon={faBan} />
                          </button>
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>
      </div>

      <ConfirmDialog
        open={revokeTarget !== null}
        onClose={() => setRevokeTarget(null)}
        onConfirm={handleRevoke}
        title="Thu hồi phiên"
        message={
          revokeTarget?.isCurrent
            ? 'Thu hồi phiên hiện tại sẽ đăng xuất ngay trên thiết bị này.'
            : `Thu hồi phiên ${revokeTarget?.id.slice(0, 8)}…? Thiết bị đó sẽ không refresh được token.`
        }
        confirmText="Thu hồi"
        variant="danger"
      />

      <ConfirmDialog
        open={logoutAllOpen}
        onClose={() => setLogoutAllOpen(false)}
        onConfirm={handleLogoutAll}
        title="Đăng xuất thiết bị khác"
        message="Thu hồi mọi phiên đăng nhập trừ thiết bị hiện tại?"
        confirmText="Đăng xuất các thiết bị khác"
        variant="danger"
      />
    </div>
  );
}
