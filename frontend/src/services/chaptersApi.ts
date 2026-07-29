import { apiFetch, handleResponse } from './apiClient';
import { createPagedListApi } from './pagedListHelpers';

export interface Chapter {
  id: string;
  courseId: string;
  courseName?: string | null;
  staffId?: string | null;
  staffFullName?: string | null;
  chapterNumber: number;
  title: string;
  summary?: string | null;
  content?: string | null;
  durationMinutes?: number | null;
  sortOrder: number;
  status: number;
  statusLabel: string;
  isRequired: boolean;
  note?: string | null;
  createdAt: string;
}

export interface CreateChapterRequest {
  courseId: string;
  chapterNumber: number;
  title: string;
  summary?: string | null;
  content?: string | null;
  durationMinutes?: number | null;
  sortOrder?: number | null;
  status: number;
  isRequired: boolean;
  note?: string | null;
}

export type UpdateChapterRequest = CreateChapterRequest;

export const CHAPTER_STATUSES = [
  { value: 1, label: 'Nháp' },
  { value: 2, label: 'Đã xuất bản' },
  { value: 3, label: 'Lưu trữ' },
] as const;

export type ChapterListFilters = {
  courseId?: string;
  status?: number;
};

const paged = createPagedListApi<Chapter>('/api/chapters', 'chapters');

export const chaptersApi = {
  getPaged: paged.getPaged,
  getMany: paged.getMany,

  getAll: async (params?: ChapterListFilters): Promise<Chapter[]> => paged.getAll(params),

  create: async (data: CreateChapterRequest): Promise<Chapter> =>
    handleResponse(await apiFetch('/api/chapters', {
      method: 'POST',
      body: JSON.stringify(data),
    })),

  update: async (id: string, data: UpdateChapterRequest): Promise<Chapter> =>
    handleResponse(await apiFetch(`/api/chapters/${id}`, {
      method: 'PUT',
      body: JSON.stringify(data),
    })),

  delete: async (id: string): Promise<void> =>
    handleResponse(await apiFetch(`/api/chapters/${id}`, { method: 'DELETE' })),

  exportFile: paged.exportFile,
  downloadTemplate: paged.downloadTemplate,
  importFile: paged.importFile,
};
