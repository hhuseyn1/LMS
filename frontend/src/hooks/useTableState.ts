import { useCallback, useMemo, useState } from 'react'
import { useDebouncedValue } from './useDebouncedValue'

export interface SortState {
  key: string
  desc: boolean
}

interface Options {
  pageSize?: number
  sort?: SortState
}

/** State for a server-paged, sortable, searchable table. */
export function useTableState({ pageSize: initialPageSize = 20, sort: initialSort }: Options = {}) {
  const [page, setPage] = useState(1)
  const [pageSize, setPageSizeState] = useState(initialPageSize)
  const [search, setSearchState] = useState('')
  const [sort, setSortState] = useState<SortState | undefined>(initialSort)
  const debouncedSearch = useDebouncedValue(search.trim(), 300)

  const setSearch = useCallback((value: string) => {
    setSearchState(value)
    setPage(1)
  }, [])

  const setPageSize = useCallback((value: number) => {
    setPageSizeState(value)
    setPage(1)
  }, [])

  const setSort = useCallback((value: SortState | undefined) => {
    setSortState(value)
    setPage(1)
  }, [])

  /** Resets paging when any outside filter changes. */
  const resetPage = useCallback(() => setPage(1), [])

  const params = useMemo(
    () => ({
      skip: (page - 1) * pageSize,
      take: pageSize,
      orderBy: sort?.key,
      isDescending: sort?.desc,
    }),
    [page, pageSize, sort],
  )

  return { page, setPage, pageSize, setPageSize, search, setSearch, debouncedSearch, sort, setSort, resetPage, params }
}
