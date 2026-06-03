import type { CreateStudentRequest, PagedResult, Student, UpdateStudentRequest } from '../types/student';

const API_BASE = import.meta.env.VITE_API_URL ?? 'http://localhost:5000';

async function handleResponse<T>(response: Response): Promise<T> {
  if (!response.ok) {
    const error = await response.json().catch(() => ({ message: 'Đã xảy ra lỗi' }));
    throw new Error(error.message ?? `HTTP ${response.status}`);
  }
  if (response.status === 204) return undefined as T;
  return response.json();
}

export const studentApi = {
  getPaged: async (page = 1, pageSize = 20): Promise<PagedResult<Student>> =>
    handleResponse(await fetch(`${API_BASE}/api/students?page=${page}&pageSize=${pageSize}`)),

  /** Lấy nhiều SV cho dropdown ghi danh lớp */
  getMany: async (pageSize = 100): Promise<Student[]> => {
    const result = await studentApi.getPaged(1, pageSize);
    return result.items;
  },

  getNextCode: async (): Promise<string> => {
    const data = await handleResponse<{ studentCode: string }>(
      await fetch(`${API_BASE}/api/students/next-code`),
    );
    return data.studentCode;
  },

  create: async (data: CreateStudentRequest): Promise<Student> =>
    handleResponse(await fetch(`${API_BASE}/api/students`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(data),
    })),

  update: async (id: number, data: UpdateStudentRequest): Promise<Student> =>
    handleResponse(await fetch(`${API_BASE}/api/students/${id}`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(data),
    })),

  delete: async (id: number): Promise<void> =>
    handleResponse(await fetch(`${API_BASE}/api/students/${id}`, { method: 'DELETE' })),
};
