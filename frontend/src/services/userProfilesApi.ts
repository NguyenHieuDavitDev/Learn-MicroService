import type { UpsertUserProfileRequest, UserProfile } from '../types/userProfile';
import { apiFetch, handleResponse } from './apiClient';
import { createPagedListApi } from './pagedListHelpers';

const paged = createPagedListApi<UserProfile>('/api/userprofiles', 'userprofiles');

export const userProfilesApi = {
  getPaged: paged.getPaged,
  getMany: paged.getMany,
  getAll: paged.getAll,

  getMine: async (): Promise<UserProfile> =>
    handleResponse(await apiFetch('/api/userprofiles/me')),

  getByUserId: async (userId: string): Promise<UserProfile> =>
    handleResponse(await apiFetch(`/api/userprofiles/by-user/${userId}`)),

  upsertMine: async (data: UpsertUserProfileRequest): Promise<UserProfile> =>
    handleResponse(await apiFetch('/api/userprofiles/me', {
      method: 'PUT',
      body: JSON.stringify(data),
    })),

  upsertByUserId: async (userId: string, data: UpsertUserProfileRequest): Promise<UserProfile> =>
    handleResponse(await apiFetch(`/api/userprofiles/by-user/${userId}`, {
      method: 'PUT',
      body: JSON.stringify(data),
    })),

  uploadAvatar: async (userId: string | 'me', file: File): Promise<UserProfile> => {
    const form = new FormData();
    form.append('file', file);
    const path = userId === 'me'
      ? '/api/userprofiles/me/avatar'
      : `/api/userprofiles/by-user/${userId}/avatar`;
    return handleResponse(await apiFetch(path, { method: 'POST', body: form }));
  },

  removeAvatar: async (userId: string | 'me'): Promise<UserProfile> => {
    const path = userId === 'me'
      ? '/api/userprofiles/me/avatar'
      : `/api/userprofiles/by-user/${userId}/avatar`;
    return handleResponse(await apiFetch(path, { method: 'DELETE' }));
  },

  updateCvLayout: async (userId: string, cvLayoutJson: string): Promise<UserProfile> =>
    handleResponse(await apiFetch(`/api/userprofiles/by-user/${userId}/cv-layout`, {
      method: 'PUT',
      body: JSON.stringify({ cvLayoutJson }),
    })),

  updateCv: async (
    userId: string,
    data: { cvLayoutJson?: string | null; cvContentJson?: string | null },
  ): Promise<UserProfile> =>
    handleResponse(await apiFetch(`/api/userprofiles/by-user/${userId}/cv-layout`, {
      method: 'PUT',
      body: JSON.stringify(data),
    })),

  exportFile: paged.exportFile,
  downloadTemplate: paged.downloadTemplate,
  importFile: paged.importFile,
};
