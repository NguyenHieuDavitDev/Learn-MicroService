import type { CreateStudentRequest, Student, UpdateStudentRequest, PagedResult } from '../types/student';
import type { ExportFormat, ImportResult } from '../types/paging';
import { buildQueryString } from '../types/paging';
import { apiFetch, downloadBlob, handleResponse, uploadImportFile } from './apiClient';

export const studentApi = {
  getPaged: async (page = 1, pageSize = 20, q?: string): Promise<PagedResult<Student>> =>
    handleResponse(await apiFetch(`/api/students/paged${buildQueryString({ page, pageSize, q })}`)),

  getAll: async (): Promise<Student[]> =>
    handleResponse(await apiFetch('/api/students')),

  getMany: async (pageSize = 100): Promise<Student[]> => {
    const result = await studentApi.getPaged(1, pageSize);
    return result.items ?? [];
  },

  getNextCode: async (): Promise<string> => {
    const data = await handleResponse<{ studentCode: string }>(
      await apiFetch('/api/students/next-code'),
    );
    return data.studentCode;
  },

  create: async (data: CreateStudentRequest): Promise<Student> =>
    handleResponse(await apiFetch('/api/students', {
      method: 'POST',
      body: JSON.stringify(data),
    })),

  update: async (id: number, data: UpdateStudentRequest): Promise<Student> =>
    handleResponse(await apiFetch(`/api/students/${id}`, {
      method: 'PUT',
      body: JSON.stringify(data),
    })),

  delete: async (id: number): Promise<void> =>
    handleResponse(await apiFetch(`/api/students/${id}`, { method: 'DELETE' })),

  exportFile: async (format: ExportFormat, q?: string): Promise<void> =>
    downloadBlob(`/api/students/export${buildQueryString({ format, q })}`, `students.${format}`),

  downloadTemplate: async (format: ExportFormat): Promise<void> =>
    downloadBlob(`/api/students/import-template${buildQueryString({ format })}`, `students-template.${format}`),

  importFile: async (file: File): Promise<ImportResult> =>
    uploadImportFile('/api/students/import', file),
};
