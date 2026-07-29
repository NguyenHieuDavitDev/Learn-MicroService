import type {
  AuthSession,
  AuthUser,
  CreateUserRequest,
  LoginRequest,
  LoginResponse,
  UpdateUserRequest,
} from '../types/auth';
import type { ExportFormat, ImportResult, PagedResult } from '../types/paging';
import { apiFetch, handleResponse, setStoredSession } from './apiClient';
import { createPagedListApi } from './pagedListHelpers';

const paged = createPagedListApi<AuthUser>('/api/users', 'users');

async function handleLoginResponse(response: Response): Promise<LoginResponse> {
  if (!response.ok) {
    const error = await response.json().catch(() => ({ message: 'Đăng nhập thất bại' }));
    throw new Error(error.message ?? `HTTP ${response.status}`);
  }
  return response.json();
}

function persistLogin(data: LoginResponse): LoginResponse {
  setStoredSession({
    accessToken: data.accessToken ?? data.token,
    refreshToken: data.refreshToken,
    tokenId: data.tokenId,
  });
  return data;
}

export const authApi = {
  login: async (data: LoginRequest): Promise<LoginResponse> =>
    persistLogin(await handleLoginResponse(await apiFetch('/api/auth/login', {
      method: 'POST',
      body: JSON.stringify(data),
    }))),

  logout: async (): Promise<void> => {
    try {
      await apiFetch('/api/auth/logout', { method: 'POST' });
    } finally {
      setStoredSession(null);
    }
  },

  logoutAll: async (keepCurrent = false): Promise<{ revoked: number }> =>
    handleResponse(await apiFetch(`/api/auth/logout-all?keepCurrent=${keepCurrent}`, {
      method: 'POST',
    })),

  me: async (): Promise<AuthUser> =>
    handleResponse(await apiFetch('/api/auth/me')),

  getSessions: async (userId?: string): Promise<AuthSession[]> => {
    const qs = userId ? `?userId=${userId}` : '';
    return handleResponse(await apiFetch(`/api/auth/sessions${qs}`));
  },

  revokeSession: async (sessionId: string): Promise<void> =>
    handleResponse(await apiFetch(`/api/auth/sessions/${sessionId}/revoke`, {
      method: 'POST',
    })),

  getPaged: paged.getPaged,
  getMany: paged.getMany,

  getUsers: async (): Promise<AuthUser[]> => paged.getAll(),

  createUser: async (data: CreateUserRequest): Promise<AuthUser> =>
    handleResponse(await apiFetch('/api/users', {
      method: 'POST',
      body: JSON.stringify(data),
    })),

  updateUser: async (id: string, data: UpdateUserRequest): Promise<AuthUser> =>
    handleResponse(await apiFetch(`/api/users/${id}`, {
      method: 'PUT',
      body: JSON.stringify(data),
    })),

  deleteUser: async (id: string): Promise<void> =>
    handleResponse(await apiFetch(`/api/users/${id}`, { method: 'DELETE' })),

  exportFile: paged.exportFile,
  downloadTemplate: paged.downloadTemplate,
  importFile: paged.importFile,
};
