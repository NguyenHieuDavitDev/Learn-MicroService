import type { ClassRoom, ClassRoomDetail, CreateClassRequest, UpdateClassRequest } from '../types/classRoom';

const API_BASE = import.meta.env.VITE_API_URL ?? 'http://localhost:5000';

async function handleResponse<T>(response: Response): Promise<T> {
  if (!response.ok) {
    const error = await response.json().catch(() => ({ message: 'Đã xảy ra lỗi' }));
    throw new Error(error.message ?? `HTTP ${response.status}`);
  }
  if (response.status === 204) return undefined as T;
  return response.json();
}

export const classApi = {
  getAll: async (): Promise<ClassRoom[]> =>
    handleResponse(await fetch(`${API_BASE}/api/classes`)),

  getById: async (id: number): Promise<ClassRoomDetail> =>
    handleResponse(await fetch(`${API_BASE}/api/classes/${id}`)),

  create: async (data: CreateClassRequest): Promise<ClassRoom> =>
    handleResponse(await fetch(`${API_BASE}/api/classes`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(data),
    })),

  update: async (id: number, data: UpdateClassRequest): Promise<ClassRoom> =>
    handleResponse(await fetch(`${API_BASE}/api/classes/${id}`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(data),
    })),

  delete: async (id: number): Promise<void> =>
    handleResponse(await fetch(`${API_BASE}/api/classes/${id}`, { method: 'DELETE' })),

  enrollStudents: async (classId: number, studentIds: number[]): Promise<ClassRoomDetail> =>
    handleResponse(await fetch(`${API_BASE}/api/classes/${classId}/students`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ studentIds }),
    })),

  unenrollStudent: async (classId: number, studentId: number): Promise<void> =>
    handleResponse(await fetch(`${API_BASE}/api/classes/${classId}/students/${studentId}`, {
      method: 'DELETE',
    })),
};
