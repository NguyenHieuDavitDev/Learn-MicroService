import { useCallback, useEffect, useState } from 'react';
import type { AuditLog } from '../types/auditLog';
import { auditLogApi } from '../services/auditLogApi';

export function useAuditLogs() {
  const [logs, setLogs] = useState<AuditLog[]>([]);
  const [loading, setLoading] = useState(true);

  const fetchLogs = useCallback(async () => {
    setLoading(true);
    try {
      setLogs(await auditLogApi.getAll());
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => { fetchLogs(); }, [fetchLogs]);

  return { logs, loading, refetch: fetchLogs };
}
