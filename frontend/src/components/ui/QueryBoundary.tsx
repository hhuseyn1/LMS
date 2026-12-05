import type { UseQueryResult } from '@tanstack/react-query'
import type { ReactNode } from 'react'
import { cn } from '@/lib/cn'
import { ErrorState } from './ErrorState'
import { PageSkeleton } from './Skeleton'

interface QueryBoundaryProps<T> {
  query: UseQueryResult<T>
  /** Rendered while the first load is in flight. */
  loading?: ReactNode
  /** Treat the loaded data as "nothing here" and show `empty` instead of children. */
  isEmpty?: (data: T) => boolean
  empty?: ReactNode
  children: (data: T) => ReactNode
}

/**
 * Gives every data-dependent screen the same loading / error / empty handling.
 * While a refetch keeps previous data on screen the content dims and is marked busy.
 */
export function QueryBoundary<T>({ query, loading, isEmpty, empty, children }: QueryBoundaryProps<T>) {
  if (query.isPending) return <>{loading ?? <PageSkeleton />}</>
  if (query.isError) return <ErrorState error={query.error} onRetry={() => void query.refetch()} />

  const data = query.data
  if (isEmpty?.(data) && empty) return <>{empty}</>

  const refreshing = query.isFetching && query.isPlaceholderData
  return (
    <div aria-busy={refreshing || undefined} className={cn('transition-opacity', refreshing && 'opacity-60')}>
      {children(data)}
    </div>
  )
}
