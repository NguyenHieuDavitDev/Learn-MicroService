import { apiFetch, downloadBlob, handleResponse, uploadImportFile } from './apiClient';
import type { ExportFormat, ImportResult, PagedResult } from '../types/paging';
import { buildQueryString } from '../types/paging';

export interface Permission {
  id: string;
  code: string;
  description: string;
  createdAt: string;
  updatedAt?: string | null;
}

export interface CreatePermissionRequest {
  code: string;
  description: string;
}

export interface UpdatePermissionRequest {
  code?: string;
  description?: string;
}

export const permissionsApi = {
  /** Full catalog for Role/Position matrices (unpaged). */
  getAll: async (): Promise<Permission[]> =>
    handleResponse(await apiFetch('/api/permissions')),

  getPaged: async (page = 1, pageSize = 20, q?: string): Promise<PagedResult<Permission>> =>
    handleResponse(await apiFetch(`/api/permissions/paged${buildQueryString({ page, pageSize, q })}`)),

  create: async (data: CreatePermissionRequest): Promise<Permission> =>
    handleResponse(await apiFetch('/api/permissions', {
      method: 'POST',
      body: JSON.stringify(data),
    })),

  update: async (id: string, data: UpdatePermissionRequest): Promise<Permission> =>
    handleResponse(await apiFetch(`/api/permissions/${id}`, {
      method: 'PUT',
      body: JSON.stringify(data),
    })),

  delete: async (id: string): Promise<void> =>
    handleResponse(await apiFetch(`/api/permissions/${id}`, { method: 'DELETE' })),

  exportFile: async (format: ExportFormat, q?: string): Promise<void> =>
    downloadBlob(`/api/permissions/export${buildQueryString({ format, q })}`, `permissions.${format}`),

  downloadTemplate: async (format: ExportFormat): Promise<void> =>
    downloadBlob(`/api/permissions/import-template${buildQueryString({ format })}`, `permissions-template.${format}`),

  importFile: async (file: File): Promise<ImportResult> =>
    uploadImportFile('/api/permissions/import', file),
};
