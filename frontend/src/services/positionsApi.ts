import { apiFetch, handleResponse } from './apiClient';
import { createPagedListApi } from './pagedListHelpers';

export interface PositionPermissionItem {
  id: string;
  code: string;
  description: string;
}

export interface Position {
  id: string;
  code: string;
  name: string;
  description: string;
  level: number;
  isManagement: boolean;
  defaultRoleName?: string | null;
  createdAt: string;
  updatedAt?: string | null;
  permissionIds?: string[];
  permissions?: PositionPermissionItem[];
}

export interface CreatePositionRequest {
  code: string;
  name: string;
  description?: string;
  level: number;
  isManagement: boolean;
  defaultRoleName?: string | null;
  permissionIds?: string[];
}

export interface UpdatePositionRequest {
  code?: string;
  name?: string;
  description?: string;
  level?: number;
  isManagement?: boolean;
  defaultRoleName?: string | null;
  permissionIds?: string[];
}

const paged = createPagedListApi<Position>('/api/positions', 'positions');

export const positionsApi = {
  getPaged: paged.getPaged,
  getMany: paged.getMany,
  getAll: paged.getAll,

  create: async (data: CreatePositionRequest): Promise<Position> =>
    handleResponse(await apiFetch('/api/positions', {
      method: 'POST',
      body: JSON.stringify(data),
    })),

  update: async (id: string, data: UpdatePositionRequest): Promise<Position> =>
    handleResponse(await apiFetch(`/api/positions/${id}`, {
      method: 'PUT',
      body: JSON.stringify(data),
    })),

  delete: async (id: string): Promise<void> =>
    handleResponse(await apiFetch(`/api/positions/${id}`, { method: 'DELETE' })),

  exportFile: paged.exportFile,
  downloadTemplate: paged.downloadTemplate,
  importFile: paged.importFile,
};
