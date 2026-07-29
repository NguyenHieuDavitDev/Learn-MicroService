import { apiFetch, handleResponse } from './apiClient';
import { createPagedListApi } from './pagedListHelpers';

export interface CatalogType {
  id: string;
  name: string;
  description: string;
  createdAt: string;
  updatedAt?: string | null;
}

export interface CreateTypeRequest {
  name: string;
  description?: string;
}

export interface UpdateTypeRequest {
  name?: string;
  description?: string;
}

const paged = createPagedListApi<CatalogType>('/api/types', 'types');

export const typesApi = {
  getPaged: paged.getPaged,
  getMany: paged.getMany,
  getAll: paged.getAll,

  create: async (data: CreateTypeRequest): Promise<CatalogType> =>
    handleResponse(await apiFetch('/api/types', {
      method: 'POST',
      body: JSON.stringify(data),
    })),

  update: async (id: string, data: UpdateTypeRequest): Promise<CatalogType> =>
    handleResponse(await apiFetch(`/api/types/${id}`, {
      method: 'PUT',
      body: JSON.stringify(data),
    })),

  delete: async (id: string): Promise<void> =>
    handleResponse(await apiFetch(`/api/types/${id}`, { method: 'DELETE' })),

  exportFile: paged.exportFile,
  downloadTemplate: paged.downloadTemplate,
  importFile: paged.importFile,
};
