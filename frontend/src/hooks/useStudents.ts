import { useCallback, useEffect, useState } from 'react';
import type { CreateStudentRequest, Student, UpdateStudentRequest } from '../types/student';
import { studentApi } from '../services/studentApi';

export function useStudents(pageSize = 20) {
  const [students, setStudents] = useState<Student[]>([]);
  const [pickerStudents, setPickerStudents] = useState<Student[]>([]);
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(1);
  const [totalCount, setTotalCount] = useState(0);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const fetchStudents = useCallback(async (p: number) => {
    setLoading(true);
    setError(null);
    try {
      const result = await studentApi.getPaged(p, pageSize);
      setStudents(result.items);
      setPage(result.page);
      setTotalPages(result.totalPages);
      setTotalCount(result.totalCount);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Không thể tải danh sách sinh viên');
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

  useEffect(() => { fetchStudents(page); }, [page, fetchStudents]);
  useEffect(() => { fetchPickerStudents(); }, [fetchPickerStudents]);

  const refetch = async () => {
    await Promise.all([fetchStudents(page), fetchPickerStudents()]);
  };

  return {
    students,
    pickerStudents,
    page,
    totalPages,
    totalCount,
    loading,
    error,
    setPage,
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
