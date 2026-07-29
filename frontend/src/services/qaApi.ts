import { apiFetch, handleResponse } from './apiClient';
import { createPagedListApi } from './pagedListHelpers';

export interface QaItem {
  id: string;
  askerId: string;
  askerFullName?: string | null;
  responderId?: string | null;
  responderFullName?: string | null;
  question: string;
  answer?: string | null;
  category: number;
  categoryLabel: string;
  status: number;
  statusLabel: string;
  sortOrder: number;
  isFeatured: boolean;
  isPublic: boolean;
  tags?: string | null;
  note?: string | null;
  createdAt: string;
  answeredAt?: string | null;
  updatedAt?: string | null;
}

export interface SaveQaRequest {
  askerId: string;
  responderId?: string | null;
  question: string;
  answer?: string | null;
  category: number;
  status: number;
  sortOrder?: number | null;
  isFeatured: boolean;
  isPublic: boolean;
  tags?: string | null;
  note?: string | null;
}

export const QA_CATEGORIES = [
  { value: 1, label: 'Chung' },
  { value: 2, label: 'Tuyển sinh' },
  { value: 3, label: 'Đào tạo' },
  { value: 4, label: 'Kỹ thuật' },
  { value: 5, label: 'Khác' },
] as const;

export const QA_STATUSES = [
  { value: 1, label: 'Chờ trả lời' },
  { value: 2, label: 'Đã trả lời' },
  { value: 3, label: 'Đã công bố' },
  { value: 4, label: 'Đã đóng' },
] as const;

export type QaListFilters = {
  askerId?: string;
  category?: number;
  status?: number;
  isFeatured?: boolean;
  isPublic?: boolean;
};

const paged = createPagedListApi<QaItem>('/api/qa', 'qa');

export const qaApi = {
  getPaged: paged.getPaged,
  getAll: async (filters?: QaListFilters): Promise<QaItem[]> => paged.getAll(filters),
  create: async (data: SaveQaRequest): Promise<QaItem> =>
    handleResponse(await apiFetch('/api/qa', {
      method: 'POST',
      body: JSON.stringify(data),
    })),
  update: async (id: string, data: SaveQaRequest): Promise<QaItem> =>
    handleResponse(await apiFetch(`/api/qa/${id}`, {
      method: 'PUT',
      body: JSON.stringify(data),
    })),
  delete: async (id: string): Promise<void> =>
    handleResponse(await apiFetch(`/api/qa/${id}`, { method: 'DELETE' })),
  exportFile: paged.exportFile,
  downloadTemplate: paged.downloadTemplate,
  importFile: paged.importFile,
};
