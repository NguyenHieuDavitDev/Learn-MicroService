import { useCallback, useEffect, useState } from 'react';
import type { ClassRoom, ClassRoomDetail, CreateClassRequest, UpdateClassRequest } from '../types/classRoom';
import { classApi } from '../services/classApi';

export function useClasses() {
  const [classes, setClasses] = useState<ClassRoom[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const fetchClasses = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      setClasses(await classApi.getAll());
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Không thể tải danh sách lớp');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => { fetchClasses(); }, [fetchClasses]);

  return {
    classes, loading, error, refetch: fetchClasses,
    createClass: async (data: CreateClassRequest) => { await classApi.create(data); await fetchClasses(); },
    updateClass: async (id: number, data: UpdateClassRequest) => { await classApi.update(id, data); await fetchClasses(); },
    deleteClass: async (id: number) => { await classApi.delete(id); await fetchClasses(); },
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
