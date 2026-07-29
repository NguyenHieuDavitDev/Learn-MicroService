import { useCallback, useEffect, useState } from 'react';
import type { AuditLog } from '../types/auditLog';
import { auditLogApi } from '../services/auditLogApi';

export function useAuditLogs(enabled = true) {
  const [logs, setLogs] = useState<AuditLog[]>([]);
  const [loading, setLoading] = useState(enabled);

  const fetchLogs = useCallback(async () => {
    if (!enabled) return;
    setLoading(true);
    try {
      setLogs(await auditLogApi.getAll());
    } finally {
      setLoading(false);
    }
  }, [enabled]);

  useEffect(() => { void fetchLogs(); }, [fetchLogs]);

  return { logs, loading, refetch: fetchLogs };
}
