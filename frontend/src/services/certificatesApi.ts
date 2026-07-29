import { apiFetch, handleResponse } from './apiClient';
import { createPagedListApi } from './pagedListHelpers';
import { buildQueryString } from '../types/paging';

export interface Certificate {
  id: string;
  staffId: string;
  staffFullName?: string | null;
  certificateName: string;
  certificateNumber: string;
  certificateType: number;
  certificateTypeLabel: string;
  issuedBy: string;
  issuedDate: string;
  expiryDate?: string | null;
  fileUrl?: string | null;
  daysUntilExpiry?: number | null;
  isExpiringSoon: boolean;
  isExpired: boolean;
  createdAt: string;
}

export interface CreateCertificateRequest {
  staffId: string;
  certificateName: string;
  certificateNumber: string;
  certificateType: number;
  issuedBy?: string;
  issuedDate: string;
  expiryDate?: string | null;
  fileUrl?: string | null;
}

export type UpdateCertificateRequest = CreateCertificateRequest;

export const CERTIFICATE_TYPES = [
  { value: 1, label: 'Chuyên môn / nghề' },
  { value: 2, label: 'Ngoại ngữ' },
  { value: 3, label: 'Tin học' },
  { value: 4, label: 'Kỹ năng mềm' },
  { value: 5, label: 'Khác' },
] as const;

export type CertificateListFilters = {
  staffId?: string;
  certificateType?: number;
  expiringDays?: number;
};

const paged = createPagedListApi<Certificate>('/api/certificates', 'certificates');

export const certificatesApi = {
  getPaged: paged.getPaged,
  getMany: paged.getMany,

  getAll: async (params?: {
    staffId?: string;
    certificateType?: number;
  }): Promise<Certificate[]> => paged.getAll(params),

  getExpiring: async (days = 30): Promise<Certificate[]> =>
    handleResponse(await apiFetch(`/api/certificates/expiring${buildQueryString({ days })}`)),

  create: async (data: CreateCertificateRequest): Promise<Certificate> =>
    handleResponse(await apiFetch('/api/certificates', {
      method: 'POST',
      body: JSON.stringify(data),
    })),

  update: async (id: string, data: UpdateCertificateRequest): Promise<Certificate> =>
    handleResponse(await apiFetch(`/api/certificates/${id}`, {
      method: 'PUT',
      body: JSON.stringify(data),
    })),

  delete: async (id: string): Promise<void> =>
    handleResponse(await apiFetch(`/api/certificates/${id}`, { method: 'DELETE' })),

  exportFile: paged.exportFile,
  downloadTemplate: paged.downloadTemplate,
  importFile: paged.importFile,
};
