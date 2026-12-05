import { useState } from 'react'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { Newspaper, Plus } from 'lucide-react'
import { newsApi } from '@/api/content'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorState } from '@/components/ui/ErrorState'
import { PageHeader } from '@/components/ui/PageHeader'
import { Pagination } from '@/components/ui/Pagination'
import { SearchInput } from '@/components/ui/SearchInput'
import { Section } from '@/components/ui/Section'
import { Select } from '@/components/ui/controls'
import { Toolbar } from '@/components/ui/Toolbar'
import { useTableState } from '@/hooks/useTableState'
import { formatDate } from '@/lib/dates'
import { NewsType } from '@/types/enums'
import type { News } from '@/types/models'
import { NewsDialog } from './NewsDialog'
import { t } from '@/i18n'

export function AudienceBadge({ type }: { type: NewsType }) {
  return type === NewsType.Teacher ? <Badge tone="info">{t('Teachers')}</Badge> : <Badge>{t('Public')}</Badge>
}

export function NewsManagePage() {
  const table = useTableState({ sort: { key: 'Created', desc: true } })
  const [type, setType] = useState('')
  const [creating, setCreating] = useState(false)

  const query = useQuery({
    queryKey: ['news', 'list', table.params, table.debouncedSearch, type],
    queryFn: () =>
      newsApi.list({
        ...table.params,
        filterBy: 'Title',
        filterValue: table.debouncedSearch,
        type: type === '' ? undefined : (Number(type) as NewsType),
      }),
    placeholderData: keepPreviousData,
  })

  const columns: Column<News>[] = [
    { key: 'title', header: t('Title'), sortKey: 'Title', cell: (item) => item.title },
    { key: 'type', header: t('Audience'), cell: (item) => <AudienceBadge type={item.newsType} /> },
    { key: 'created', header: t('Published'), sortKey: 'Created', cell: (item) => formatDate(item.created) },
  ]
  const filtered = Boolean(table.debouncedSearch || type)

  return (
    <>
      <PageHeader
        title={t('News')}
        description={t('Announcements for students and teachers.')}
        actions={
          <Button variant="primary" icon={<Plus className="size-4" />} onClick={() => setCreating(true)}>
            {t('New news item')}
          </Button>
        }
      />
      <Section flush>
        <Toolbar>
          <SearchInput className="sm:w-72" value={table.search} onChange={table.setSearch} label={t('Search news by title')} placeholder={t('Search by title')} />
          <div className="sm:w-44">
            <Select
              aria-label={t('Audience')}
              value={type}
              onChange={(event) => {
                setType(event.target.value)
                table.resetPage()
              }}
            >
              <option value="">{t('All audiences')}</option>
              <option value={NewsType.Public}>{t('Public')}</option>
              <option value={NewsType.Teacher}>{t('Teachers only')}</option>
            </Select>
          </div>
        </Toolbar>
        {query.isError ? (
          <ErrorState error={query.error} onRetry={() => void query.refetch()} />
        ) : (
          <>
            <DataTable
              caption={t('News')}
              columns={columns}
              rows={query.data ? [...query.data.items] : []}
              getKey={(item) => item.id}
              loading={query.isPending}
              rowHref={(item) => `/news/${item.id}`}
              sort={table.sort}
              onSortChange={table.setSort}
              empty={
                <EmptyState
                  icon={Newspaper}
                  title={filtered ? t('No news matches your filters') : t('Nothing published yet')}
                  description={filtered ? t('Try a different search or audience.') : t('Post the first announcement.')}
                  action={!filtered && <Button variant="primary" icon={<Plus className="size-4" />} onClick={() => setCreating(true)}>{t('New news item')}</Button>}
                />
              }
            />
            <Pagination page={table.page} pageSize={table.pageSize} total={query.data?.count ?? 0} onPageChange={table.setPage} onPageSizeChange={table.setPageSize} />
          </>
        )}
      </Section>
      <NewsDialog target={creating ? 'new' : null} onClose={() => setCreating(false)} />
    </>
  )
}
