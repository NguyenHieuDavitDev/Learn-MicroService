import { apiFetch, handleResponse } from './apiClient';
import { createPagedListApi } from './pagedListHelpers';

export interface Experience {
  id: string;
  staffId: string;
  staffFullName?: string | null;
  workplace: string;
  position: string;
  icuExperienceYears: number;
  startDate: string;
  endDate?: string | null;
  description: string;
  isCurrent: boolean;
  durationMonths?: number | null;
  createdAt: string;
}

export interface CreateExperienceRequest {
  staffId: string;
  workplace: string;
  position: string;
  icuExperienceYears: number;
  startDate: string;
  endDate?: string | null;
  description?: string;
}

export type UpdateExperienceRequest = CreateExperienceRequest;

export type ExperienceListFilters = {
  staffId?: string;
  currentOnly?: boolean;
};

const paged = createPagedListApi<Experience>('/api/experiences', 'experiences');

export const experiencesApi = {
  getPaged: paged.getPaged,
  getMany: paged.getMany,

  getAll: async (params?: {
    staffId?: string;
    currentOnly?: boolean;
  }): Promise<Experience[]> =>
    paged.getAll({
      ...params,
      currentOnly: params?.currentOnly ? true : undefined,
    }),

  create: async (data: CreateExperienceRequest): Promise<Experience> =>
    handleResponse(await apiFetch('/api/experiences', {
      method: 'POST',
      body: JSON.stringify(data),
    })),

  update: async (id: string, data: UpdateExperienceRequest): Promise<Experience> =>
    handleResponse(await apiFetch(`/api/experiences/${id}`, {
      method: 'PUT',
      body: JSON.stringify(data),
    })),

  delete: async (id: string): Promise<void> =>
    handleResponse(await apiFetch(`/api/experiences/${id}`, { method: 'DELETE' })),

  exportFile: paged.exportFile,
  downloadTemplate: paged.downloadTemplate,
  importFile: paged.importFile,
};
