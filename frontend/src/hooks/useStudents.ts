import { useCallback, useEffect, useState } from 'react';
import type { CreateStudentRequest, Student, UpdateStudentRequest } from '../types/student';
import { studentApi } from '../services/studentApi';

export function useStudents(pageSize = 20) {
  const [students, setStudents] = useState<Student[]>([]);
  const [pickerStudents, setPickerStudents] = useState<Student[]>([]);
  const [page, setPage] = useState(1);
  const [q, setQ] = useState('');
  const [totalPages, setTotalPages] = useState(1);
  const [totalCount, setTotalCount] = useState(0);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const fetchStudents = useCallback(async (p: number, search: string) => {
    setLoading(true);
    setError(null);
    try {
      const result = await studentApi.getPaged(p, pageSize, search || undefined);
      const items = Array.isArray(result?.items) ? result.items : [];
      setStudents(items);
      setPage(result?.page ?? p);
      setTotalPages(Math.max(result?.totalPages ?? 1, 1));
      setTotalCount(result?.totalCount ?? items.length);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Không thể tải danh sách học viên');
    } finally {
      setLoading(false);
    }
  }, [pageSize]);

  const fetchPickerStudents = useCallback(async () => {
    try {
      setPickerStudents(await studentApi.getMany(100));
    } catch {
      setPickerStudents([]);
    }
  }, []);

  useEffect(() => { void fetchStudents(page, q); }, [page, q, fetchStudents]);
  useEffect(() => { void fetchPickerStudents(); }, [fetchPickerStudents]);

  const setSearch = useCallback((value: string) => {
    setPage(1);
    setQ(value);
  }, []);

  const refetch = async () => {
    await Promise.all([fetchStudents(page, q), fetchPickerStudents()]);
  };

  return {
    students,
    pickerStudents,
    page,
    totalPages,
    totalCount,
    q,
    loading,
    error,
    setPage,
    setSearch,
    refetch,
    createStudent: async (data: CreateStudentRequest) => {
      await studentApi.create(data);
      setPage(1);
      await refetch();
    },
    updateStudent: async (id: number, data: UpdateStudentRequest) => {
      await studentApi.update(id, data);
      await refetch();
    },
    deleteStudent: async (id: number) => {
      await studentApi.delete(id);
      await refetch();
    },
  };
}
