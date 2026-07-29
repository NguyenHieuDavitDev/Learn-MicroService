import { apiFetch, handleResponse } from './apiClient';
import { createPagedListApi } from './pagedListHelpers';
import { buildQueryString } from '../types/paging';

export interface InsuranceInfo {
  id: string;
  staffId: string;
  staffFullName?: string | null;
  insuranceNumber: string;
  insuranceType: number;
  insuranceTypeLabel: string;
  provider: string;
  startDate: string;
  endDate?: string | null;
  salaryBase: number;
  status: number;
  statusLabel: string;
  daysUntilEnd?: number | null;
  isExpiringSoon: boolean;
  createdAt: string;
  updatedAt?: string | null;
}

export interface CreateInsuranceRequest {
  staffId: string;
  insuranceNumber: string;
  insuranceType: number;
  provider?: string;
  startDate: string;
  endDate?: string | null;
  salaryBase: number;
  status: number;
}

export type UpdateInsuranceRequest = CreateInsuranceRequest;

export const INSURANCE_TYPES = [
  { value: 1, label: 'BHXH' },
  { value: 2, label: 'BHYT' },
  { value: 3, label: 'Bảo hiểm nghề nghiệp' },
] as const;

export const INSURANCE_STATUS = [
  { value: 0, label: 'Nháp' },
  { value: 1, label: 'Đang hiệu lực' },
  { value: 2, label: 'Hết hạn' },
  { value: 3, label: 'Đã hủy' },
] as const;

export type InsuranceListFilters = {
  staffId?: string;
  insuranceType?: number;
  status?: number;
  expiringDays?: number;
};

const paged = createPagedListApi<InsuranceInfo>('/api/insurance-infos', 'insurance-infos');

export const insuranceApi = {
  getPaged: paged.getPaged,
  getMany: paged.getMany,

  getAll: async (params?: {
    staffId?: string;
    insuranceType?: number;
    status?: number;
  }): Promise<InsuranceInfo[]> => paged.getAll(params),

  getExpiring: async (days = 30): Promise<InsuranceInfo[]> =>
    handleResponse(await apiFetch(`/api/insurance-infos/expiring${buildQueryString({ days })}`)),

  create: async (data: CreateInsuranceRequest): Promise<InsuranceInfo> =>
    handleResponse(await apiFetch('/api/insurance-infos', {
      method: 'POST',
      body: JSON.stringify(data),
    })),

  update: async (id: string, data: UpdateInsuranceRequest): Promise<InsuranceInfo> =>
    handleResponse(await apiFetch(`/api/insurance-infos/${id}`, {
      method: 'PUT',
      body: JSON.stringify(data),
    })),

  delete: async (id: string): Promise<void> =>
    handleResponse(await apiFetch(`/api/insurance-infos/${id}`, { method: 'DELETE' })),

  exportFile: paged.exportFile,
  downloadTemplate: paged.downloadTemplate,
  importFile: paged.importFile,
};
