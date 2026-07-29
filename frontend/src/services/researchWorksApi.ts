import { apiFetch, handleResponse } from './apiClient';
import { createPagedListApi } from './pagedListHelpers';

export interface ResearchWork {
  id: string;
  staffId: string;
  staffFullName?: string | null;
  title: string;
  researchType: number;
  researchTypeLabel: string;
  role: string;
  organization: string;
  publishedDate?: string | null;
  description: string;
  fileUrl?: string | null;
  createdAt: string;
}

export interface CreateResearchWorkRequest {
  staffId: string;
  title: string;
  researchType: number;
  role?: string;
  organization?: string;
  publishedDate?: string | null;
  description?: string;
  fileUrl?: string | null;
}

export type UpdateResearchWorkRequest = CreateResearchWorkRequest;

export const RESEARCH_TYPES = [
  { value: 1, label: 'Bài báo khoa học' },
  { value: 2, label: 'Đề tài / NCKH' },
  { value: 3, label: 'Sách / chương sách' },
  { value: 4, label: 'Hội nghị / hội thảo' },
  { value: 5, label: 'Khác' },
] as const;

export type ResearchWorkListFilters = {
  staffId?: string;
  researchType?: number;
};

const paged = createPagedListApi<ResearchWork>('/api/research-works', 'research-works');

export const researchWorksApi = {
  getPaged: paged.getPaged,
  getMany: paged.getMany,

  getAll: async (params?: {
    staffId?: string;
    researchType?: number;
  }): Promise<ResearchWork[]> => paged.getAll(params),

  create: async (data: CreateResearchWorkRequest): Promise<ResearchWork> =>
    handleResponse(await apiFetch('/api/research-works', {
      method: 'POST',
      body: JSON.stringify(data),
    })),

  update: async (id: string, data: UpdateResearchWorkRequest): Promise<ResearchWork> =>
    handleResponse(await apiFetch(`/api/research-works/${id}`, {
      method: 'PUT',
      body: JSON.stringify(data),
    })),

  delete: async (id: string): Promise<void> =>
    handleResponse(await apiFetch(`/api/research-works/${id}`, { method: 'DELETE' })),

  exportFile: paged.exportFile,
  downloadTemplate: paged.downloadTemplate,
  importFile: paged.importFile,
};
