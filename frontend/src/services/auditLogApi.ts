import type { AuditLog } from '../types/auditLog';
import { apiFetch, handleResponse } from './apiClient';

export const auditLogApi = {
  getAll: async (limit = 50): Promise<AuditLog[]> =>
    handleResponse(await apiFetch(`/api/auditlogs?limit=${limit}`)),
};
