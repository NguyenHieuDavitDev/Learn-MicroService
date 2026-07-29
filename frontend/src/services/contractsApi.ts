import { apiFetch, handleResponse } from './apiClient';
import { createPagedListApi } from './pagedListHelpers';
import { buildQueryString } from '../types/paging';

export interface Contract {
  id: string;
  contractCode: string;
  userId?: string | null;
  userFullName?: string | null;
  typeItemId: string;
  typeItemName?: string | null;
  startDate: string;
  endDate?: string | null;
  salary: number;
  allowance: number;
  workingHours: number;
  status: number;
  statusLabel: string;
  signedDate?: string | null;
  notes: string;
  daysUntilEnd?: number | null;
  isExpiringSoon: boolean;
  createdAt: string;
  updatedAt?: string | null;
}

export interface CreateContractRequest {
  contractCode: string;
  userId?: string | null;
  typeItemId: string;
  startDate: string;
  endDate?: string | null;
  salary: number;
  allowance: number;
  workingHours: number;
  status: number;
  signedDate?: string | null;
  notes?: string;
}

export type UpdateContractRequest = CreateContractRequest;

export const CONTRACT_STATUS = [
  { value: 0, label: 'Nháp' },
  { value: 1, label: 'Đang hiệu lực' },
  { value: 2, label: 'Hết hạn' },
  { value: 3, label: 'Chấm dứt' },
] as const;

export type ContractListFilters = {
  status?: number;
  typeItemId?: string;
  userId?: string;
  unassignedOnly?: boolean;
  expiringDays?: number;
};

const paged = createPagedListApi<Contract>('/api/contracts', 'contracts');

export const contractsApi = {
  getPaged: paged.getPaged,
  getMany: paged.getMany,

  getAll: async (params?: {
    status?: number;
    typeItemId?: string;
    userId?: string;
    unassignedOnly?: boolean;
  }): Promise<Contract[]> => paged.getAll(params),

  getExpiring: async (days = 30): Promise<Contract[]> =>
    handleResponse(await apiFetch(`/api/contracts/expiring${buildQueryString({ days })}`)),

  create: async (data: CreateContractRequest): Promise<Contract> =>
    handleResponse(await apiFetch('/api/contracts', {
      method: 'POST',
      body: JSON.stringify(data),
    })),

  update: async (id: string, data: UpdateContractRequest): Promise<Contract> =>
    handleResponse(await apiFetch(`/api/contracts/${id}`, {
      method: 'PUT',
      body: JSON.stringify(data),
    })),

  assign: async (id: string, userId: string | null): Promise<Contract> =>
    handleResponse(await apiFetch(`/api/contracts/${id}/assign`, {
      method: 'PUT',
      body: JSON.stringify({ userId }),
    })),

  delete: async (id: string): Promise<void> =>
    handleResponse(await apiFetch(`/api/contracts/${id}`, { method: 'DELETE' })),

  exportFile: paged.exportFile,
  downloadTemplate: paged.downloadTemplate,
  importFile: paged.importFile,
};
