import type { ClassRoom, ClassRoomDetail, CreateClassRequest, UpdateClassRequest } from '../types/classRoom';
import type { ExportFormat, ImportResult } from '../types/paging';
import { apiFetch, handleResponse } from './apiClient';
import { createPagedListApi } from './pagedListHelpers';

const paged = createPagedListApi<ClassRoom>('/api/classes', 'classes');

export const classApi = {
  getPaged: paged.getPaged,
  getMany: paged.getMany,
  getAll: paged.getAll,

  getById: async (id: number): Promise<ClassRoomDetail> =>
    handleResponse(await apiFetch(`/api/classes/${id}`)),

  create: async (data: CreateClassRequest): Promise<ClassRoom> =>
    handleResponse(await apiFetch('/api/classes', {
      method: 'POST',
      body: JSON.stringify(data),
    })),

  update: async (id: number, data: UpdateClassRequest): Promise<ClassRoom> =>
    handleResponse(await apiFetch(`/api/classes/${id}`, {
      method: 'PUT',
      body: JSON.stringify(data),
    })),

  delete: async (id: number): Promise<void> =>
    handleResponse(await apiFetch(`/api/classes/${id}`, { method: 'DELETE' })),

  enrollStudents: async (classId: number, studentIds: number[]): Promise<ClassRoomDetail> =>
    handleResponse(await apiFetch(`/api/classes/${classId}/students`, {
      method: 'POST',
      body: JSON.stringify({ studentIds }),
    })),

  unenrollStudent: async (classId: number, studentId: number): Promise<void> =>
    handleResponse(await apiFetch(`/api/classes/${classId}/students/${studentId}`, {
      method: 'DELETE',
    })),

  exportFile: paged.exportFile,
  downloadTemplate: paged.downloadTemplate,
  importFile: paged.importFile,
};
