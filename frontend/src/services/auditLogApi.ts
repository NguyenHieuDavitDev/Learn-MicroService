import type { AuditLog } from '../types/auditLog';

const API_BASE = import.meta.env.VITE_API_URL ?? 'http://localhost:5000';

export const auditLogApi = {
  getAll: async (limit = 50): Promise<AuditLog[]> => {
    const response = await fetch(`${API_BASE}/api/auditlogs?limit=${limit}`);
    if (!response.ok) throw new Error('Không thể tải nhật ký sự kiện');
    return response.json();
  },
};
