import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react';
import { authApi } from '../services/authApi';
import { getStoredToken, setStoredSession } from '../services/apiClient';
import type { AuthUser, LoginRequest } from '../types/auth';
import { canManageUsers, canViewAuditLogs, canWrite, hasPermission } from '../types/auth';

interface AuthContextValue {
  user: AuthUser | null;
  loading: boolean;
  login: (data: LoginRequest) => Promise<void>;
  logout: () => Promise<void>;
  logoutAll: (keepCurrent?: boolean) => Promise<void>;
  canWrite: boolean;
  canManageUsers: boolean;
  canViewAuditLogs: boolean;
  hasPermission: (code: string) => boolean;
  positions: AuthUser['positions'];
  permissionCodes: string[];
}

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<AuthUser | null>(null);
  const [loading, setLoading] = useState(true);

  const logout = useCallback(async () => {
    try {
      await authApi.logout();
    } catch {
      setStoredSession(null);
    }
    setUser(null);
  }, []);

  const logoutAll = useCallback(async (keepCurrent = false) => {
    await authApi.logoutAll(keepCurrent);
    if (!keepCurrent) {
      setStoredSession(null);
      setUser(null);
    }
  }, []);

  const login = useCallback(async (data: LoginRequest) => {
    const result = await authApi.login(data);
    setUser(result.user);
  }, []);

  useEffect(() => {
    const token = getStoredToken();
    if (!token) {
      setLoading(false);
      return;
    }

    authApi.me()
      .then(setUser)
      .catch(() => {
        setStoredSession(null);
        setUser(null);
      })
      .finally(() => setLoading(false));
  }, []);

  const value = useMemo<AuthContextValue>(() => ({
    user,
    loading,
    login,
    logout,
    logoutAll,
    canWrite: canWrite(user?.role ?? null),
    canManageUsers: canManageUsers(user?.role ?? null),
    canViewAuditLogs: canViewAuditLogs(user?.role ?? null),
    hasPermission: (code: string) => hasPermission(user, code),
    positions: user?.positions ?? [],
    permissionCodes: user?.permissionCodes ?? [],
  }), [user, loading, login, logout, logoutAll]);

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthContextValue {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth phải dùng trong AuthProvider');
  return ctx;
}
