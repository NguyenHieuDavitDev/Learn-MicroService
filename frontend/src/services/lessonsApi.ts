import { apiFetch, handleResponse } from './apiClient';
import { createPagedListApi } from './pagedListHelpers';

export interface Lesson {
  id: string;
  chapterId: string;
  chapterTitle?: string | null;
  courseId?: string | null;
  courseName?: string | null;
  staffId?: string | null;
  staffFullName?: string | null;
  lessonNumber: number;
  title: string;
  summary?: string | null;
  content?: string | null;
  videoUrl?: string | null;
  materialUrl?: string | null;
  durationMinutes?: number | null;
  sortOrder: number;
  status: number;
  statusLabel: string;
  isPreview: boolean;
  isRequired: boolean;
  note?: string | null;
  createdAt: string;
}

export interface SaveLessonRequest {
  chapterId: string;
  lessonNumber: number;
  title: string;
  summary?: string | null;
  content?: string | null;
  videoUrl?: string | null;
  materialUrl?: string | null;
  durationMinutes?: number | null;
  sortOrder?: number | null;
  status: number;
  isPreview: boolean;
  isRequired: boolean;
  note?: string | null;
}

export const LESSON_STATUSES = [
  { value: 1, label: 'Nháp' },
  { value: 2, label: 'Đã xuất bản' },
  { value: 3, label: 'Lưu trữ' },
] as const;

export type LessonListFilters = { chapterId?: string; status?: number };
const paged = createPagedListApi<Lesson>('/api/lessons', 'lessons');

export const lessonsApi = {
  getPaged: paged.getPaged,
  getAll: async (filters?: LessonListFilters): Promise<Lesson[]> => paged.getAll(filters),
  create: async (data: SaveLessonRequest): Promise<Lesson> =>
    handleResponse(await apiFetch('/api/lessons', {
      method: 'POST',
      body: JSON.stringify(data),
    })),
  update: async (id: string, data: SaveLessonRequest): Promise<Lesson> =>
    handleResponse(await apiFetch(`/api/lessons/${id}`, {
      method: 'PUT',
      body: JSON.stringify(data),
    })),
  delete: async (id: string): Promise<void> =>
    handleResponse(await apiFetch(`/api/lessons/${id}`, { method: 'DELETE' })),
  exportFile: paged.exportFile,
  downloadTemplate: paged.downloadTemplate,
  importFile: paged.importFile,
};
