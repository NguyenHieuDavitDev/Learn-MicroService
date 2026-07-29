import { apiFetch, handleResponse } from './apiClient';
import { createPagedListApi } from './pagedListHelpers';

export interface Course {
  id: string;
  staffId: string;
  staffFullName?: string | null;
  courseName: string;
  courseType: number;
  courseTypeLabel: string;
  trainingProvider: string;
  startDate: string;
  endDate?: string | null;
  durationHours?: number | null;
  location?: string | null;
  cost?: number | null;
  fundingSource?: string | null;
  result?: string | null;
  status: number;
  statusLabel: string;
  certificateIssued: boolean;
  note?: string | null;
  isOngoing: boolean;
  createdAt: string;
}

export interface CreateCourseRequest {
  staffId: string;
  courseName: string;
  courseType: number;
  trainingProvider?: string | null;
  startDate: string;
  endDate?: string | null;
  durationHours?: number | null;
  location?: string | null;
  cost?: number | null;
  fundingSource?: string | null;
  result?: string | null;
  status: number;
  certificateIssued: boolean;
  note?: string | null;
}

export type UpdateCourseRequest = CreateCourseRequest;

export const COURSE_TYPES = [
  { value: 1, label: 'Chuyên môn / nghiệp vụ' },
  { value: 2, label: 'Quản lý / lãnh đạo' },
  { value: 3, label: 'Ngoại ngữ' },
  { value: 4, label: 'Tin học' },
  { value: 5, label: 'Kỹ năng mềm' },
  { value: 6, label: 'Lý luận chính trị' },
  { value: 7, label: 'Khác' },
] as const;

export const COURSE_STATUSES = [
  { value: 1, label: 'Đã đăng ký' },
  { value: 2, label: 'Đang học' },
  { value: 3, label: 'Hoàn thành' },
  { value: 4, label: 'Đã huỷ' },
] as const;

export type CourseListFilters = {
  staffId?: string;
  courseType?: number;
  status?: number;
};

const paged = createPagedListApi<Course>('/api/courses', 'courses');

export const coursesApi = {
  getPaged: paged.getPaged,
  getMany: paged.getMany,

  getAll: async (params?: CourseListFilters): Promise<Course[]> => paged.getAll(params),

  create: async (data: CreateCourseRequest): Promise<Course> =>
    handleResponse(await apiFetch('/api/courses', {
      method: 'POST',
      body: JSON.stringify(data),
    })),

  update: async (id: string, data: UpdateCourseRequest): Promise<Course> =>
    handleResponse(await apiFetch(`/api/courses/${id}`, {
      method: 'PUT',
      body: JSON.stringify(data),
    })),

  delete: async (id: string): Promise<void> =>
    handleResponse(await apiFetch(`/api/courses/${id}`, { method: 'DELETE' })),

  exportFile: paged.exportFile,
  downloadTemplate: paged.downloadTemplate,
  importFile: paged.importFile,
};
