import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import { faChevronLeft, faChevronRight } from '@fortawesome/free-solid-svg-icons';

interface Props {
  page: number;
  totalPages: number;
  totalCount?: number;
  onPageChange: (page: number) => void;
}

export function Pagination({ page, totalPages, totalCount, onPageChange }: Props) {
  if (totalPages <= 1) {
    return totalCount != null ? (
      <p className="mt-4 text-xs text-slate-400">{totalCount} bản ghi</p>
    ) : null;
  }

  return (
    <div className="mt-5 flex items-center justify-between">
      <p className="text-xs text-slate-400">
        Trang <span className="font-semibold text-slate-600">{page}</span> / {totalPages}
        {totalCount != null && (
          <span className="ml-2">· {totalCount} bản ghi</span>
        )}
      </p>
      <div className="flex gap-2">
        <button
          type="button"
          disabled={page <= 1}
          onClick={() => onPageChange(page - 1)}
          className="admin-btn-secondary py-1.5 text-xs disabled:opacity-40"
        >
          <FontAwesomeIcon icon={faChevronLeft} className="h-3 w-3" /> Trước
        </button>
        <button
          type="button"
          disabled={page >= totalPages}
          onClick={() => onPageChange(page + 1)}
          className="admin-btn-secondary py-1.5 text-xs disabled:opacity-40"
        >
          Sau <FontAwesomeIcon icon={faChevronRight} className="h-3 w-3" />
        </button>
      </div>
    </div>
  );
}
