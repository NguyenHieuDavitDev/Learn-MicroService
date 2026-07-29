import type { ExportFormat, ImportResult, PagedResult } from '../types/paging';
import { buildQueryString } from '../types/paging';
import { apiFetch, downloadBlob, handleResponse, uploadImportFile } from './apiClient';

type FilterParams = Record<string, string | number | boolean | null | undefined>;

function normalizePaged<T>(raw: PagedResult<T> | T[] | null | undefined): PagedResult<T> {
  if (Array.isArray(raw)) {
    return {
      items: raw,
      page: 1,
      pageSize: raw.length,
      totalCount: raw.length,
      totalPages: 1,
    };
  }
  const items = raw?.items ?? [];
  const page = raw?.page ?? 1;
  const pageSize = raw?.pageSize ?? items.length;
  const totalCount = raw?.totalCount ?? items.length;
  const totalPages = Math.max(raw?.totalPages ?? 1, 1);
  return { items, page, pageSize, totalCount, totalPages };
}

export function createPagedListApi<T>(basePath: string, fileStem: string) {
  const getPaged = async (
    page = 1,
    pageSize = 20,
    q?: string,
    filters?: FilterParams,
  ): Promise<PagedResult<T>> => {
    const raw = await handleResponse<PagedResult<T> | T[]>(
      await apiFetch(`${basePath}/paged${buildQueryString({ page, pageSize, q, ...filters })}`),
    );
    return normalizePaged(raw);
  };

  const getAll = async (filters?: FilterParams): Promise<T[]> =>
    handleResponse(await apiFetch(`${basePath}${buildQueryString({ ...filters })}`));

  return {
    getPaged,
    getAll,
    getMany: async (pageSize = 100): Promise<T[]> => {
      const result = await getPaged(1, pageSize);
      return result.items;
    },
    exportFile: async (format: ExportFormat, q?: string, filters?: FilterParams): Promise<void> =>
      downloadBlob(`${basePath}/export${buildQueryString({ format, q, ...filters })}`, `${fileStem}.${format}`),
    downloadTemplate: async (format: ExportFormat): Promise<void> =>
      downloadBlob(`${basePath}/import-template${buildQueryString({ format })}`, `${fileStem}-template.${format}`),
    importFile: async (file: File): Promise<ImportResult> =>
      uploadImportFile(`${basePath}/import`, file),
  };
}
