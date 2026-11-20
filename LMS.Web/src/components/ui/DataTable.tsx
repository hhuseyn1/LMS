import type { ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { ArrowDown, ArrowUp, ChevronsUpDown } from 'lucide-react'
import { cn } from '@/lib/cn'
import type { SortState } from '@/hooks/useTableState'
import { TableSkeleton } from './Skeleton'

export interface Column<T> {
  key: string
  header: string
  cell: (row: T) => ReactNode
  /** Server-side sort key. Its presence makes the header sortable. */
  sortKey?: string
  align?: 'left' | 'right' | 'center'
  className?: string
  /** Hide this column on the desktop table below the given breakpoint. */
  hideBelow?: 'md' | 'lg' | 'xl'
  /**
   * How the stacked mobile layout treats this column:
   * "hide" drops it, "footer" puts it in a row of actions under the card.
   * The first column is always the card title.
   */
  mobile?: 'hide' | 'footer'
  /** Screen-reader-only header, e.g. for an actions column. */
  srOnlyHeader?: boolean
}

interface DataTableProps<T> {
  columns: Column<T>[]
  rows: T[]
  getKey: (row: T) => string
  loading?: boolean
  /** Makes each row navigable: the first cell becomes a link covering the row. */
  rowHref?: (row: T) => string
  onRowClick?: (row: T) => void
  sort?: SortState
  onSortChange?: (sort: SortState | undefined) => void
  empty?: ReactNode
  caption: string
  rowClassName?: (row: T) => string | undefined
}

const hideClass = { md: 'max-md:hidden', lg: 'max-lg:hidden', xl: 'max-xl:hidden' } as const
const alignClass = { left: 'text-left', right: 'text-right', center: 'text-center' } as const

export function DataTable<T>({
  columns,
  rows,
  getKey,
  loading,
  rowHref,
  onRowClick,
  sort,
  onSortChange,
  empty,
  caption,
  rowClassName,
}: DataTableProps<T>) {
  if (loading) return <TableSkeleton columns={Math.min(columns.length, 5)} />
  if (rows.length === 0 && empty) return <>{empty}</>

  const clickable = Boolean(rowHref || onRowClick)

  function cycleSort(key: string) {
    if (!onSortChange) return
    if (sort?.key !== key) onSortChange({ key, desc: false })
    else if (!sort.desc) onSortChange({ key, desc: true })
    else onSortChange(undefined)
  }

  function titleCell(row: T, content: ReactNode) {
    const linkClass = 'rounded-xs outline-offset-2 after:absolute after:inset-0 after:content-[""] focus-visible:after:outline-2 focus-visible:after:outline-brand-500'
    if (rowHref) {
      return (
        <Link to={rowHref(row)} className={cn('font-medium text-ink hover:text-brand-700', linkClass)}>
          {content}
        </Link>
      )
    }
    if (onRowClick) {
      return (
        <button type="button" onClick={() => onRowClick(row)} className={cn('text-left font-medium text-ink hover:text-brand-700', linkClass)}>
          {content}
        </button>
      )
    }
    return content
  }

  const [first, ...rest] = columns
  const mobileDetails = rest.filter((column) => !column.mobile)
  const mobileFooter = rest.filter((column) => column.mobile === 'footer')

  return (
    <>
      {/* Desktop and tablet */}
      <div className="max-md:hidden">
        <div className="overflow-x-auto">
          <table className="w-full border-collapse text-left text-[13px]">
            <caption className="sr-only">{caption}</caption>
            <thead>
              <tr className="border-b border-line bg-canvas/60">
                {columns.map((column) => {
                  const active = column.sortKey && sort?.key === column.sortKey
                  return (
                    <th
                      key={column.key}
                      scope="col"
                      aria-sort={active ? (sort?.desc ? 'descending' : 'ascending') : undefined}
                      className={cn(
                        'px-4 py-3 text-xs font-semibold tracking-[0.05em] text-ink-3 uppercase first:pl-5 last:pr-5',
                        alignClass[column.align ?? 'left'],
                        column.hideBelow && hideClass[column.hideBelow],
                      )}
                    >
                      {column.srOnlyHeader ? (
                        <span className="sr-only">{column.header}</span>
                      ) : column.sortKey && onSortChange ? (
                        <button
                          type="button"
                          onClick={() => cycleSort(column.sortKey!)}
                          className={cn(
                            '-mx-1.5 inline-flex items-center gap-1 rounded-sm px-1.5 py-0.5 uppercase hover:bg-sunken hover:text-ink',
                            active && 'text-ink',
                          )}
                        >
                          {column.header}
                          {active ? (
                            sort?.desc ? <ArrowDown className="size-3.5" /> : <ArrowUp className="size-3.5" />
                          ) : (
                            <ChevronsUpDown className="size-3.5 opacity-50" />
                          )}
                        </button>
                      ) : (
                        column.header
                      )}
                    </th>
                  )
                })}
              </tr>
            </thead>
            <tbody className="divide-y divide-sunken">
              {rows.map((row) => (
                <tr
                  key={getKey(row)}
                  className={cn('relative', clickable && 'hover:bg-canvas/70', rowClassName?.(row))}
                >
                  {columns.map((column, index) => (
                    <td
                      key={column.key}
                      className={cn(
                        'px-4 py-4 align-middle text-sm text-ink-2 first:pl-5 last:pr-5',
                        alignClass[column.align ?? 'left'],
                        column.hideBelow && hideClass[column.hideBelow],
                        column.className,
                      )}
                    >
                      {index === 0 && clickable ? titleCell(row, column.cell(row)) : column.cell(row)}
                    </td>
                  ))}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      {/* Phones: one stacked entry per row */}
      <ul className="divide-y divide-line md:hidden">
        {rows.map((row) => (
          <li key={getKey(row)} className={cn('relative px-4 py-3.5', clickable && 'active:bg-canvas', rowClassName?.(row))}>
            <div className="text-sm">{clickable ? titleCell(row, first.cell(row)) : first.cell(row)}</div>
            {mobileDetails.length > 0 && (
              <dl className="mt-2 grid grid-cols-[auto_1fr] gap-x-4 gap-y-1 text-[13px]">
                {mobileDetails.map((column) => (
                  <div key={column.key} className="contents">
                    <dt className="text-ink-3">{column.header}</dt>
                    <dd className="min-w-0 text-ink-2">{column.cell(row)}</dd>
                  </div>
                ))}
              </dl>
            )}
            {mobileFooter.length > 0 && (
              <div className="relative z-10 mt-3 flex flex-wrap gap-2">{mobileFooter.map((column) => <span key={column.key}>{column.cell(row)}</span>)}</div>
            )}
          </li>
        ))}
      </ul>
    </>
  )
}
