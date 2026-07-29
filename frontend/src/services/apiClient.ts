const API_BASE = import.meta.env.VITE_API_URL ?? 'http://localhost:5080';
const TOKEN_KEY = 'sm_auth_token';
const REFRESH_KEY = 'sm_refresh_token';
const TOKEN_ID_KEY = 'sm_token_id';

export function getStoredToken(): string | null {
  return localStorage.getItem(TOKEN_KEY);
}

export function getStoredRefreshToken(): string | null {
  return localStorage.getItem(REFRESH_KEY);
}

export function getStoredTokenId(): string | null {
  return localStorage.getItem(TOKEN_ID_KEY);
}

export function setStoredSession(session: {
  accessToken: string;
  refreshToken: string;
  tokenId: string;
} | null): void {
  if (session) {
    localStorage.setItem(TOKEN_KEY, session.accessToken);
    localStorage.setItem(REFRESH_KEY, session.refreshToken);
    localStorage.setItem(TOKEN_ID_KEY, session.tokenId);
  } else {
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(REFRESH_KEY);
    localStorage.removeItem(TOKEN_ID_KEY);
  }
}

/** @deprecated dùng setStoredSession */
export function setStoredToken(token: string | null): void {
  if (token) localStorage.setItem(TOKEN_KEY, token);
  else setStoredSession(null);
}

let refreshInFlight: Promise<boolean> | null = null;

async function tryRefreshToken(): Promise<boolean> {
  const refreshToken = getStoredRefreshToken();
  if (!refreshToken) return false;

  if (!refreshInFlight) {
    refreshInFlight = (async () => {
      try {
        const response = await fetch(`${API_BASE}/api/auth/refresh`, {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({ refreshToken }),
        });
        if (!response.ok) {
          setStoredSession(null);
          return false;
        }
        const data = await response.json();
        setStoredSession({
          accessToken: data.accessToken ?? data.token,
          refreshToken: data.refreshToken,
          tokenId: data.tokenId,
        });
        return true;
      } catch {
        setStoredSession(null);
        return false;
      } finally {
        refreshInFlight = null;
      }
    })();
  }

  return refreshInFlight;
}

export async function apiFetch(path: string, init: RequestInit = {}): Promise<Response> {
  const headers = new Headers(init.headers);
  const token = getStoredToken();
  if (token) headers.set('Authorization', `Bearer ${token}`);
  if (init.body && !(init.body instanceof FormData) && !headers.has('Content-Type'))
    headers.set('Content-Type', 'application/json');

  let response = await fetch(`${API_BASE}${path}`, { ...init, headers });

  if (response.status === 401 && !path.includes('/api/auth/login') && !path.includes('/api/auth/refresh')) {
    const refreshed = await tryRefreshToken();
    if (refreshed) {
      const retryHeaders = new Headers(init.headers);
      const newToken = getStoredToken();
      if (newToken) retryHeaders.set('Authorization', `Bearer ${newToken}`);
      if (init.body && !(init.body instanceof FormData) && !retryHeaders.has('Content-Type'))
        retryHeaders.set('Content-Type', 'application/json');
      response = await fetch(`${API_BASE}${path}`, { ...init, headers: retryHeaders });
    }
  }

  return response;
}

/** Absolute URL cho media (avatar) — path tương đối qua Gateway. */
export function resolveMediaUrl(url?: string | null): string | null {
  if (!url?.trim()) return null;
  const trimmed = url.trim();
  if (/^https?:\/\//i.test(trimmed) || trimmed.startsWith('blob:') || trimmed.startsWith('data:'))
    return trimmed;
  const base = API_BASE.replace(/\/$/, '');
  return trimmed.startsWith('/') ? `${base}${trimmed}` : `${base}/${trimmed}`;
}

export async function handleResponse<T>(response: Response): Promise<T> {
  if (response.status === 401) {
    setStoredSession(null);
    throw new Error('Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.');
  }
  if (!response.ok) {
    const error = await response.json().catch(() => ({ message: 'Đã xảy ra lỗi' }));
    throw new Error(error.message ?? `HTTP ${response.status}`);
  }
  if (response.status === 204) return undefined as T;
  return response.json();
}

export async function downloadBlob(path: string, fallbackFileName: string): Promise<void> {
  const response = await apiFetch(path);
  if (response.status === 401) {
    setStoredSession(null);
    throw new Error('Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.');
  }
  if (!response.ok) {
    const error = await response.json().catch(() => ({ message: 'Tải file thất bại' }));
    throw new Error(error.message ?? `HTTP ${response.status}`);
  }

  const blob = await response.blob();
  const disposition = response.headers.get('Content-Disposition') ?? '';
  const match = /filename\*?=(?:UTF-8''|")?([^\";]+)/i.exec(disposition);
  const fileName = match ? decodeURIComponent(match[1].replace(/"/g, '')) : fallbackFileName;

  const url = URL.createObjectURL(blob);
  const a = document.createElement('a');
  a.href = url;
  a.download = fileName;
  document.body.appendChild(a);
  a.click();
  a.remove();
  URL.revokeObjectURL(url);
}

export async function uploadImportFile<T>(path: string, file: File): Promise<T> {
  const form = new FormData();
  form.append('file', file);
  return handleResponse<T>(await apiFetch(path, { method: 'POST', body: form }));
}

