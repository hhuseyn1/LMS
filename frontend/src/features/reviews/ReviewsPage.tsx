import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { Star } from 'lucide-react'
import { reviewsApi } from '@/api/content'
import { Badge } from '@/components/ui/Badge'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorState } from '@/components/ui/ErrorState'
import { PageHeader } from '@/components/ui/PageHeader'
import { Pagination } from '@/components/ui/Pagination'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { SearchInput } from '@/components/ui/SearchInput'
import { Section } from '@/components/ui/Section'
import { ListSkeleton } from '@/components/ui/Skeleton'
import { StarDisplay } from '@/components/ui/StarRating'
import { Toolbar } from '@/components/ui/Toolbar'
import { useTableState } from '@/hooks/useTableState'
import { formatDate } from '@/lib/dates'
import type { TeacherReview } from '@/types/models'
import { t } from '@/i18n'

export default function ReviewsPage() {
  const table = useTableState({ sort: { key: 'CreatedAt', desc: true } })
  const ratings = useQuery({ queryKey: ['reviews', 'ratings'], queryFn: reviewsApi.ratings })
  const reviews = useQuery({
    queryKey: ['reviews', 'list', table.params, table.debouncedSearch],
    queryFn: () => reviewsApi.list({ ...table.params, filterBy: 'TeacherName', filterValue: table.debouncedSearch }),
    placeholderData: keepPreviousData,
  })

  const columns: Column<TeacherReview>[] = [
    { key: 'teacher', header: t('Teacher'), sortKey: 'TeacherName', cell: (review) => <span className="font-medium text-ink">{review.teacherName}</span> },
    { key: 'stars', header: t('Rating'), sortKey: 'Stars', cell: (review) => <StarDisplay value={review.stars} /> },
    { key: 'comment', header: t('Comment'), cell: (review) => review.comment ?? <span className="text-ink-4">{t('No comment')}</span>, className: 'max-w-md' },
    { key: 'date', header: t('Date'), sortKey: 'CreatedAt', cell: (review) => formatDate(review.createdAt) },
  ]

  return (
    <>
      <PageHeader title={t('Teacher reviews')} description={t('Ratings students give after lessons.')} />
      <div className="space-y-6">
        <Section title={t('Average rating')} flush>
          <QueryBoundary
            query={ratings}
            loading={<div className="p-5"><ListSkeleton rows={3} /></div>}
            isEmpty={(items) => items.length === 0}
            empty={<EmptyState icon={Star} title={t('No ratings yet')} description={t('Ratings appear after students review their lessons.')} />}
          >
            {(items) => (
              <ol className="divide-y divide-line">
                {[...items]
                  .sort((a, b) => b.averageStars - a.averageStars)
                  .map((rating, index) => (
                    <li key={rating.teacherId} className="flex items-center gap-4 px-4 py-3 sm:px-5">
                      <span className="w-6 text-sm font-semibold text-ink-3 tabular-nums">{index + 1}</span>
                      <span className="min-w-0 flex-1 truncate text-sm font-medium text-ink">{rating.teacherName}</span>
                      <StarDisplay value={rating.averageStars} className="max-sm:hidden" />
                      <Badge tone={rating.averageStars >= 4 ? 'success' : rating.averageStars >= 3 ? 'warning' : 'danger'}>{rating.averageStars.toFixed(1)}</Badge>
                      <span className="w-20 text-right text-xs text-ink-3">{t('{{count}} review', { count: rating.reviewCount })}</span>
                    </li>
                  ))}
              </ol>
            )}
          </QueryBoundary>
        </Section>

        <Section title={t('All reviews')} flush>
          <Toolbar>
            <SearchInput className="sm:w-72" value={table.search} onChange={table.setSearch} label={t('Search reviews by teacher')} placeholder={t('Search by teacher')} />
          </Toolbar>
          {reviews.isError ? (
            <ErrorState error={reviews.error} onRetry={() => void reviews.refetch()} />
          ) : (
            <>
              <DataTable
                caption={t('Teacher reviews')}
                columns={columns}
                rows={reviews.data ? [...reviews.data.items] : []}
                getKey={(review) => review.id}
                loading={reviews.isPending}
                sort={table.sort}
                onSortChange={table.setSort}
                empty={<EmptyState icon={Star} title={table.debouncedSearch ? t('No reviews match your search') : t('No reviews yet')} />}
              />
              <Pagination page={table.page} pageSize={table.pageSize} total={reviews.data?.count ?? 0} onPageChange={table.setPage} onPageSizeChange={table.setPageSize} />
            </>
          )}
        </Section>
      </div>
    </>
  )
}
