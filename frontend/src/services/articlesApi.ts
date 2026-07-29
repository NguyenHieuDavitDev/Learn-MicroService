import { apiFetch, handleResponse } from './apiClient';
import { createPagedListApi } from './pagedListHelpers';

export interface Article {
  id: string;
  authorId: string;
  authorFullName?: string | null;
  title: string;
  slug: string;
  summary?: string | null;
  content: string;
  category: number;
  categoryLabel: string;
  status: number;
  statusLabel: string;
  coverImageUrl?: string | null;
  tags?: string | null;
  isFeatured: boolean;
  publishedAt?: string | null;
  createdAt: string;
  updatedAt?: string | null;
}

export interface SaveArticleRequest {
  authorId: string;
  title: string;
  slug?: string | null;
  summary?: string | null;
  content: string;
  category: number;
  status: number;
  coverImageUrl?: string | null;
  tags?: string | null;
  isFeatured: boolean;
  publishedAt?: string | null;
}

export const ARTICLE_CATEGORIES = [
  { value: 1, label: 'Tin tức' },
  { value: 2, label: 'Thông báo' },
  { value: 3, label: 'Hướng dẫn' },
  { value: 4, label: 'Blog' },
  { value: 5, label: 'Khác' },
] as const;

export const ARTICLE_STATUSES = [
  { value: 1, label: 'Nháp' },
  { value: 2, label: 'Đã xuất bản' },
  { value: 3, label: 'Lưu trữ' },
] as const;

export type ArticleListFilters = {
  authorId?: string;
  category?: number;
  status?: number;
  isFeatured?: boolean;
};

const paged = createPagedListApi<Article>('/api/articles', 'articles');

export const articlesApi = {
  getPaged: paged.getPaged,
  getAll: async (filters?: ArticleListFilters): Promise<Article[]> => paged.getAll(filters),

  create: async (data: SaveArticleRequest): Promise<Article> =>
    handleResponse(await apiFetch('/api/articles', {
      method: 'POST',
      body: JSON.stringify(data),
    })),

  update: async (id: string, data: SaveArticleRequest): Promise<Article> =>
    handleResponse(await apiFetch(`/api/articles/${id}`, {
      method: 'PUT',
      body: JSON.stringify(data),
    })),

  delete: async (id: string): Promise<void> =>
    handleResponse(await apiFetch(`/api/articles/${id}`, { method: 'DELETE' })),

  exportFile: paged.exportFile,
  downloadTemplate: paged.downloadTemplate,
  importFile: paged.importFile,
};
