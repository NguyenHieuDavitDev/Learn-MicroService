import { useEffect, useState, type ReactNode } from 'react';
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import {
  faDownload,
  faFileExcel,
  faFileCsv,
  faMagnifyingGlass,
  faUpload,
} from '@fortawesome/free-solid-svg-icons';
import type { ExportFormat } from '../../types/paging';

interface Props {
  title: string;
  description?: string;
  search: string;
  onSearchChange: (value: string) => void;
  searchPlaceholder?: string;
  filters?: ReactNode;
  onImport?: () => void;
  onExport?: (format: ExportFormat) => void;
  onDownloadTemplate?: (format: ExportFormat) => void;
  primaryAction?: ReactNode;
  canImportExport?: boolean;
}

export function DataToolbar({
  title,
  description,
  search,
  onSearchChange,
  searchPlaceholder = 'Tìm kiếm gần đúng...',
  filters,
  onImport,
  onExport,
  onDownloadTemplate,
  primaryAction,
  canImportExport = true,
}: Props) {
  const [localSearch, setLocalSearch] = useState(search);

  useEffect(() => { setLocalSearch(search); }, [search]);

  useEffect(() => {
    const t = window.setTimeout(() => {
      if (localSearch !== search) onSearchChange(localSearch);
    }, 350);
    return () => window.clearTimeout(t);
  }, [localSearch, search, onSearchChange]);

  return (
    <div className="mb-4 space-y-3">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <h2 className="text-sm font-semibold text-slate-800">{title}</h2>
          {description && <p className="mt-0.5 text-xs text-slate-400">{description}</p>}
        </div>
        <div className="flex flex-wrap items-center gap-2">
          {canImportExport && onDownloadTemplate && (
            <div className="flex gap-1">
              <button type="button" className="admin-btn-secondary text-xs" onClick={() => onDownloadTemplate('xlsx')} title="Tải mẫu Excel">
                <FontAwesomeIcon icon={faFileExcel} className="text-emerald-600" /> Mẫu
              </button>
              <button type="button" className="admin-btn-secondary text-xs" onClick={() => onDownloadTemplate('csv')} title="Tải mẫu CSV">
                <FontAwesomeIcon icon={faFileCsv} className="text-sky-600" />
              </button>
            </div>
          )}
          {canImportExport && onImport && (
            <button type="button" className="admin-btn-secondary text-xs" onClick={onImport}>
              <FontAwesomeIcon icon={faUpload} /> Import
            </button>
          )}
          {canImportExport && onExport && (
            <div className="flex gap-1">
              <button type="button" className="admin-btn-secondary text-xs" onClick={() => onExport('xlsx')}>
                <FontAwesomeIcon icon={faDownload} /> Excel
              </button>
              <button type="button" className="admin-btn-secondary text-xs" onClick={() => onExport('csv')}>
                CSV
              </button>
            </div>
          )}
          {primaryAction}
        </div>
      </div>

      <div className="flex flex-wrap items-center gap-2">
        <div className="relative min-w-[220px] flex-1">
          <FontAwesomeIcon
            icon={faMagnifyingGlass}
            className="pointer-events-none absolute left-3 top-1/2 h-3.5 w-3.5 -translate-y-1/2 text-slate-400"
          />
          <input
            className="admin-input pl-9"
            value={localSearch}
            onChange={e => setLocalSearch(e.target.value)}
            placeholder={searchPlaceholder}
          />
        </div>
        {filters}
      </div>
    </div>
  );
}
