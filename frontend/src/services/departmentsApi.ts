import { apiFetch, handleResponse } from './apiClient';
import { createPagedListApi } from './pagedListHelpers';

export interface Department {
  id: string;
  code: string;
  name: string;
  parentId?: string | null;
  parentName?: string | null;
  phone?: string | null;
  location?: string | null;
  createdAt: string;
  updatedAt?: string | null;
  childCount: number;
}

export interface DepartmentTreeNode {
  id: string;
  code: string;
  name: string;
  parentId?: string | null;
  phone?: string | null;
  location?: string | null;
  createdAt: string;
  updatedAt?: string | null;
  children: DepartmentTreeNode[];
}

export interface CreateDepartmentRequest {
  code: string;
  name: string;
  parentId?: string | null;
  phone?: string | null;
  location?: string | null;
}

export interface UpdateDepartmentRequest {
  code?: string;
  name?: string;
  parentId?: string | null;
  updateParent?: boolean;
  phone?: string | null;
  location?: string | null;
}

const paged = createPagedListApi<Department>('/api/departments', 'departments');

export const departmentsApi = {
  getPaged: paged.getPaged,
  getMany: paged.getMany,
  getAll: paged.getAll,

  getTree: async (): Promise<DepartmentTreeNode[]> =>
    handleResponse(await apiFetch('/api/departments/tree')),

  create: async (data: CreateDepartmentRequest): Promise<Department> =>
    handleResponse(await apiFetch('/api/departments', {
      method: 'POST',
      body: JSON.stringify(data),
    })),

  update: async (id: string, data: UpdateDepartmentRequest): Promise<Department> =>
    handleResponse(await apiFetch(`/api/departments/${id}`, {
      method: 'PUT',
      body: JSON.stringify(data),
    })),

  delete: async (id: string): Promise<void> =>
    handleResponse(await apiFetch(`/api/departments/${id}`, { method: 'DELETE' })),

  exportFile: paged.exportFile,
  downloadTemplate: paged.downloadTemplate,
  importFile: paged.importFile,
};
