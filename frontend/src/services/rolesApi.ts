import { apiFetch, handleResponse } from './apiClient';
import { createPagedListApi } from './pagedListHelpers';

export interface RolePermissionItem {
  id: string;
  code: string;
  description: string;
}

export interface Role {
  id: number;
  name: string;
  description: string;
  isActive: boolean;
  createdAt: string;
  permissionIds: string[];
  permissions: RolePermissionItem[];
}

export interface CreateRoleRequest {
  name: string;
  description: string;
  permissionIds?: string[];
}

export interface UpdateRoleRequest {
  name?: string;
  description?: string;
  isActive?: boolean;
  permissionIds?: string[];
}

const paged = createPagedListApi<Role>('/api/roles', 'roles');

export const rolesApi = {
  getPaged: paged.getPaged,
  getMany: paged.getMany,
  getAll: paged.getAll,

  create: async (data: CreateRoleRequest): Promise<Role> =>
    handleResponse(await apiFetch('/api/roles', {
      method: 'POST',
      body: JSON.stringify(data),
    })),

  update: async (id: number, data: UpdateRoleRequest): Promise<Role> =>
    handleResponse(await apiFetch(`/api/roles/${id}`, {
      method: 'PUT',
      body: JSON.stringify(data),
    })),

  delete: async (id: number): Promise<void> =>
    handleResponse(await apiFetch(`/api/roles/${id}`, { method: 'DELETE' })),

  exportFile: paged.exportFile,
  downloadTemplate: paged.downloadTemplate,
  importFile: paged.importFile,
};
