import { useCallback, useEffect, useMemo, useState } from 'react';
import type { PagedResult } from '../types/paging';

type FilterParams = Record<string, string | number | boolean | null | undefined>;

export function usePagedList<T>(
  fetchPage: (
    page: number,
    pageSize: number,
    q?: string,
    filters?: FilterParams,
  ) => Promise<PagedResult<T>>,
  pageSize = 20,
  filters?: FilterParams,
) {
  const filterKey = useMemo(() => JSON.stringify(filters ?? {}), [filters]);
  const stableFilters = useMemo(
    () => (filters ? { ...filters } : undefined),
    [filterKey],
  );

  const [items, setItems] = useState<T[]>([]);
  const [page, setPage] = useState(1);
  const [q, setQ] = useState('');
  const [totalPages, setTotalPages] = useState(1);
  const [totalCount, setTotalCount] = useState(0);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const result = await fetchPage(page, pageSize, q || undefined, stableFilters);
      const items = Array.isArray(result?.items) ? result.items : [];
      setItems(items);
      setPage(result?.page ?? page);
      setTotalPages(Math.max(result?.totalPages ?? 1, 1));
      setTotalCount(result?.totalCount ?? items.length);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Không thể tải dữ liệu');
    } finally {
      setLoading(false);
    }
  }, [fetchPage, page, pageSize, q, stableFilters]);

  useEffect(() => { void load(); }, [load]);

  const setSearch = useCallback((value: string) => {
    setPage(1);
    setQ(value);
  }, []);

  return {
    items,
    page,
    q,
    totalPages,
    totalCount,
    loading,
    error,
    setPage,
    setSearch,
    setError,
    reload: load,
  };
}
