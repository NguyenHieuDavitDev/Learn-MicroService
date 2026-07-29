import { useCallback, useEffect, useState } from 'react';
import type { ClassRoom, ClassRoomDetail, CreateClassRequest, UpdateClassRequest } from '../types/classRoom';
import { classApi } from '../services/classApi';

export function useClasses(pageSize = 20) {
  const [classes, setClasses] = useState<ClassRoom[]>([]);
  const [pickerClasses, setPickerClasses] = useState<ClassRoom[]>([]);
  const [page, setPage] = useState(1);
  const [q, setQ] = useState('');
  const [totalPages, setTotalPages] = useState(1);
  const [totalCount, setTotalCount] = useState(0);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const fetchClasses = useCallback(async (p: number, search: string) => {
    setLoading(true);
    setError(null);
    try {
      const result = await classApi.getPaged(p, pageSize, search || undefined);
      const items = Array.isArray(result?.items) ? result.items : [];
      setClasses(items);
      setPage(result?.page ?? p);
      setTotalPages(Math.max(result?.totalPages ?? 1, 1));
      setTotalCount(result?.totalCount ?? items.length);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Không thể tải danh sách lớp');
    } finally {
      setLoading(false);
    }
  }, [pageSize]);

  const fetchPickerClasses = useCallback(async () => {
    try {
      setPickerClasses(await classApi.getMany(100));
    } catch {
      setPickerClasses([]);
    }
  }, []);

  useEffect(() => { void fetchClasses(page, q); }, [page, q, fetchClasses]);
  useEffect(() => { void fetchPickerClasses(); }, [fetchPickerClasses]);

  const setSearch = useCallback((value: string) => {
    setPage(1);
    setQ(value);
  }, []);

  const refetch = async () => {
    await Promise.all([fetchClasses(page, q), fetchPickerClasses()]);
  };

  return {
    classes,
    pickerClasses,
    page,
    totalPages,
    totalCount,
    q,
    loading,
    error,
    setPage,
    setSearch,
    refetch,
    createClass: async (data: CreateClassRequest) => {
      await classApi.create(data);
      setPage(1);
      await refetch();
    },
    updateClass: async (id: number, data: UpdateClassRequest) => {
      await classApi.update(id, data);
      await refetch();
    },
    deleteClass: async (id: number) => {
      await classApi.delete(id);
      await refetch();
    },
    getDetail: (id: number) => classApi.getById(id),
    enrollStudents: (classId: number, studentIds: number[]) => classApi.enrollStudents(classId, studentIds),
    unenrollStudent: (classId: number, studentId: number) => classApi.unenrollStudent(classId, studentId),
  };
}

export function useClassDetail(classId: number | null) {
  const [detail, setDetail] = useState<ClassRoomDetail | null>(null);
  const [loading, setLoading] = useState(false);

  const fetchDetail = useCallback(async () => {
    if (classId === null) { setDetail(null); return; }
    setLoading(true);
    try {
      setDetail(await classApi.getById(classId));
    } finally {
      setLoading(false);
    }
  }, [classId]);

  useEffect(() => { fetchDetail(); }, [fetchDetail]);

  return { detail, loading, refetch: fetchDetail };
}
