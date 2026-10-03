import { ChevronLeft, ChevronRight } from 'lucide-react'
import { IconButton } from './Button'
import { Select } from './controls'
import { t } from '@/i18n'

interface PaginationProps {
  page: number
  pageSize: number
  total: number
  onPageChange: (page: number) => void
  onPageSizeChange?: (size: number) => void
  pageSizes?: number[]
}

export function Pagination({ page, pageSize, total, onPageChange, onPageSizeChange, pageSizes = [10, 20, 30] }: PaginationProps) {
  const pageCount = Math.max(1, Math.ceil(total / pageSize))
  const from = total === 0 ? 0 : (page - 1) * pageSize + 1
  const to = Math.min(page * pageSize, total)

  if (total === 0) return null

  return (
    <nav aria-label={t('Pagination')} className="flex flex-wrap items-center justify-between gap-3 border-t border-line px-4 py-3">
      <p className="text-[13px] text-ink-3">
        {t('Showing {{from}}–{{to}} of {{total}}', { from, to, total })}
      </p>
      <div className="flex items-center gap-3">
        {onPageSizeChange && (
          <label className="flex items-center gap-2 text-[13px] text-ink-3 max-sm:hidden">
            {t('Rows')}
            <div className="w-[4.5rem]">
              <Select
                aria-label={t('Rows per page')}
                value={pageSize}
                onChange={(event) => onPageSizeChange(Number(event.target.value))}
                className="h-8 text-[13px]"
              >
                {pageSizes.map((size) => (
                  <option key={size} value={size}>
                    {size}
                  </option>
                ))}
              </Select>
            </div>
          </label>
        )}
        <div className="flex items-center gap-1">
          <IconButton label={t('Previous page')} variant="secondary" size="sm" disabled={page <= 1} onClick={() => onPageChange(page - 1)}>
            <ChevronLeft className="size-4" />
          </IconButton>
          <span className="min-w-16 text-center text-[13px] text-ink-2">
            {page} / {pageCount}
          </span>
          <IconButton label={t('Next page')} variant="secondary" size="sm" disabled={page >= pageCount} onClick={() => onPageChange(page + 1)}>
            <ChevronRight className="size-4" />
          </IconButton>
        </div>
      </div>
    </nav>
  )
}
