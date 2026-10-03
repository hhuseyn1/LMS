import { useState } from 'react'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { Plus, type LucideIcon } from 'lucide-react'
import type { NewAccount } from '@/api/people'
import type { ListParams } from '@/api/lists'
import { Avatar } from '@/components/ui/Avatar'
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
import { fullName } from '@/lib/format'
import type { Page } from '@/types/models'
import { CreateAccountDialog } from './CreateAccountDialog'
import { t } from '@/i18n'
import { accountLabels, type AccountKind } from './labels'

interface Person {
  id: string
  name: string | null
  surname: string | null
  patronymic: string | null
  email: string | null
  phoneNumber: string | null
  created: string
}

interface PeopleListPageProps<T extends Person> {
  title: string
  description: string
  /** Singular, lower-case: "teacher". */
  noun: AccountKind
  icon: LucideIcon
  queryKey: string
  list: (params: ListParams) => Promise<Page<T>>
  create: (body: NewAccount) => Promise<unknown>
  basePath: string
  searchFields: { value: string; label: string }[]
}

export function PeopleListPage<T extends Person>({
  title,
  description,
  noun,
  icon,
  queryKey,
  list,
  create,
  basePath,
  searchFields,
}: PeopleListPageProps<T>) {
  const labels = accountLabels(noun)
  const table = useTableState({ sort: { key: 'Surname', desc: false } })
  const [field, setField] = useState(searchFields[0].value)
  const [creating, setCreating] = useState(false)

  const query = useQuery({
    queryKey: [queryKey, 'list', table.params, field, table.debouncedSearch],
    queryFn: () => list({ ...table.params, filterBy: field, filterValue: table.debouncedSearch }),
    placeholderData: keepPreviousData,
  })

  const columns: Column<T>[] = [
    {
      key: 'name',
      header: labels.column,
      sortKey: 'Surname',
      cell: (person) => (
        <span className="flex items-center gap-3">
          <Avatar name={fullName(person)} size="sm" />
          <span className="min-w-0">
            <span className="block truncate">{fullName(person)}</span>
            <span className="block truncate text-xs font-normal text-ink-3">{person.email}</span>
          </span>
        </span>
      ),
    },
    { key: 'phone', header: t('Phone'), cell: (person) => person.phoneNumber ?? <span className="text-ink-4">—</span> },
    { key: 'created', header: t('Added'), sortKey: 'Created', cell: (person) => formatDate(person.created) },
  ]

  const searching = Boolean(table.debouncedSearch)

  return (
    <>
      <PageHeader
        title={title}
        description={description}
        actions={
          <Button variant="primary" icon={<Plus className="size-4" />} onClick={() => setCreating(true)}>
            {labels.newAction}
          </Button>
        }
      />

      <Section flush>
        <Toolbar>
          <SearchInput
            className="sm:w-72"
            value={table.search}
            onChange={table.setSearch}
            label={t('Search {{value}}', { value: title.toLowerCase() })}
            placeholder={t('Search {{value}}', { value: title.toLowerCase() })}
          />
          {searchFields.length > 1 && (
            <div className="sm:w-40">
              <Select aria-label={t('Search in')} value={field} onChange={(event) => setField(event.target.value)}>
                {searchFields.map((option) => (
                  <option key={option.value} value={option.value}>
                    {option.label}
                  </option>
                ))}
              </Select>
            </div>
          )}
        </Toolbar>

        {query.isError ? (
          <ErrorState error={query.error} onRetry={() => void query.refetch()} />
        ) : (
          <>
            <DataTable
              caption={title}
              columns={columns}
              rows={query.data ? [...query.data.items] : []}
              getKey={(person) => person.id}
              loading={query.isPending}
              rowHref={(person) => `${basePath}/${person.id}`}
              sort={table.sort}
              onSortChange={table.setSort}
              empty={
                <EmptyState
                  icon={icon}
                  title={searching ? labels.emptySearch : labels.emptyNone}
                  description={searching ? t('Try a different search term.') : labels.emptyHint}
                  action={
                    !searching && (
                      <Button variant="primary" icon={<Plus className="size-4" />} onClick={() => setCreating(true)}>
                        {labels.newAction}
                      </Button>
                    )
                  }
                />
              }
            />
            <Pagination
              page={table.page}
              pageSize={table.pageSize}
              total={query.data?.count ?? 0}
              onPageChange={table.setPage}
              onPageSizeChange={table.setPageSize}
            />
          </>
        )}
      </Section>

      <CreateAccountDialog open={creating} onClose={() => setCreating(false)} noun={noun} create={create} invalidate={[[queryKey]]} />
    </>
  )
}

