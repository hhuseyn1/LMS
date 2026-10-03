import { useState } from 'react'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { CircleDollarSign } from 'lucide-react'
import { paymentsApi } from '@/api/payments'
import { Badge } from '@/components/ui/Badge'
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
import { LIMITS } from '@/lib/config'
import { formatMoney } from '@/lib/format'
import type { OverdueStudent } from '@/types/models'
import { t } from '@/i18n'

export default function OverduePaymentsPage() {
  const table = useTableState({ sort: { key: 'DaysOverdue', desc: true } })
  const [field, setField] = useState('FullName')

  const query = useQuery({
    queryKey: ['payments', 'overdue', table.params, field, table.debouncedSearch],
    queryFn: () => paymentsApi.overdue({ ...table.params, filterBy: field, filterValue: table.debouncedSearch }),
    placeholderData: keepPreviousData,
  })

  const columns: Column<OverdueStudent>[] = [
    {
      key: 'student',
      header: t('Student'),
      sortKey: 'FullName',
      cell: (student) => (
        <span>
          {student.fullName}
          <span className="block text-xs font-normal text-ink-3">{student.email}</span>
        </span>
      ),
    },
    { key: 'group', header: t('Group'), sortKey: 'GroupName', cell: (student) => student.groupName ?? <span className="text-ink-4">—</span> },
    {
      key: 'days',
      header: t('Days overdue'),
      sortKey: 'DaysOverdue',
      cell: (student) => <Badge tone={student.daysOverdue >= LIMITS.freezeOverdueDays ? 'danger' : 'warning'}>{t('{{days}} d', { days: student.daysOverdue })}</Badge>,
    },
    { key: 'installments', header: t('Installments'), hideBelow: 'md', cell: (student) => student.overdueInstallments },
    { key: 'amount', header: t('Amount due'), align: 'right', cell: (student) => <span className="font-medium text-ink tabular-nums">{formatMoney(student.overdueAmount)}</span> },
    { key: 'status', header: t('Account'), cell: (student) => (student.isFrozen ? <Badge tone="danger" dot>{t('Frozen')}</Badge> : <Badge tone="success" dot>{t('Active')}</Badge>) },
  ]

  return (
    <>
      <PageHeader
        title={t('Overdue payments')}
        description={t('Students with unpaid installments past their due date. An account can be frozen once an installment is {{freezeOverdueDays}} or more days late.', { freezeOverdueDays: LIMITS.freezeOverdueDays })}
      />
      <Section flush>
        <Toolbar>
          <SearchInput className="sm:w-72" value={table.search} onChange={table.setSearch} label={t('Search overdue students')} placeholder={t('Search')} />
          <div className="sm:w-40">
            <Select aria-label={t('Search in')} value={field} onChange={(event) => setField(event.target.value)}>
              <option value="FullName">{t('Student')}</option>
              <option value="GroupName">{t('Group')}</option>
            </Select>
          </div>
        </Toolbar>
        {query.isError ? (
          <ErrorState error={query.error} onRetry={() => void query.refetch()} />
        ) : (
          <>
            <DataTable
              caption={t('Students with overdue payments')}
              columns={columns}
              rows={query.data ? [...query.data.items] : []}
              getKey={(student) => student.studentId}
              loading={query.isPending}
              rowHref={(student) => `/students/${student.studentId}?tab=payments`}
              sort={table.sort}
              onSortChange={table.setSort}
              empty={<EmptyState icon={CircleDollarSign} title={table.debouncedSearch ? t('No students match your search') : t('No overdue payments')} description={table.debouncedSearch ? undefined : t('Everyone is up to date.')} />}
            />
            <Pagination page={table.page} pageSize={table.pageSize} total={query.data?.count ?? 0} onPageChange={table.setPage} onPageSizeChange={table.setPageSize} />
          </>
        )}
      </Section>
    </>
  )
}
