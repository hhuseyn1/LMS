import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { dashboardApi, supportApi } from '@/api/content'
import { paymentsApi } from '@/api/payments'
import { studentsApi } from '@/api/people'
import { Badge } from '@/components/ui/Badge'
import { EmptyState } from '@/components/ui/EmptyState'
import { Field } from '@/components/ui/Field'
import { Select } from '@/components/ui/controls'
import { PageHeader } from '@/components/ui/PageHeader'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { Section } from '@/components/ui/Section'
import { ListSkeleton, Skeleton } from '@/components/ui/Skeleton'
import { useProfile } from '@/features/auth/AuthProvider'
import { formatDateTime } from '@/lib/dates'
import { formatMoney } from '@/lib/format'
import { SupportTicketStatus } from '@/types/enums'
import { riskReasons } from '../watchlist/WatchlistPage'
import { MonthlyChart } from './MonthlyChart'
import { t } from '@/i18n'

const PERIODS = [3, 6, 12]

export default function StaffDashboardPage() {
  const profile = useProfile()
  const [months, setMonths] = useState(6)
  const stats = useQuery({ queryKey: ['dashboard', 'stats', months], queryFn: () => dashboardApi.stats(months) })

  return (
    <>
      <PageHeader title={profile.data?.name ? t('Hello, {{name}}', { name: profile.data.name }) : t('Dashboard')} description={t('What needs attention, and how the academy is growing.')} />

      <div className="mb-6 grid items-start gap-6 lg:grid-cols-3">
        <OverdueList />
        <TicketsList />
        <AtRiskList />
      </div>

      <Section
        title={t('Growth')}
        description={t('New students, teachers and groups per month')}
        actions={
          <div className="w-40">
            <Field label={t('Period')} hideLabel>
              <Select value={months} onChange={(event) => setMonths(Number(event.target.value))}>
                {PERIODS.map((period) => (
                  <option key={period} value={period}>
                    {t('Last {{count}} months', { count: period })}
                  </option>
                ))}
              </Select>
            </Field>
          </div>
        }
      >
        <QueryBoundary
          query={stats}
          loading={<Skeleton className="h-64 w-full" />}
          isEmpty={(data) => data.monthly.length === 0}
          empty={<EmptyState title={t('No data for this period')} />}
        >
          {(data) => (
            <div className="space-y-6">
              <dl className="grid grid-cols-2 gap-x-6 gap-y-4 border-b border-line pb-5 sm:grid-cols-4">
                {[
                  [t('Students'), data.totalStudents, '/students'],
                  [t('Teachers'), data.totalTeachers, '/teachers'],
                  [t('Managers'), data.totalManagers, null],
                  [t('Groups'), data.totalGroups, '/groups'],
                ].map(([label, value, to]) => (
                  <div key={label as string}>
                    <dt className="text-xs font-medium text-ink-3">{label}</dt>
                    <dd className="mt-0.5 text-2xl font-semibold tracking-tight text-ink tabular-nums">
                      {to ? (
                        <Link to={to as string} className="hover:text-brand-700">
                          {value as number}
                        </Link>
                      ) : (
                        (value as number)
                      )}
                    </dd>
                  </div>
                ))}
              </dl>
              <MonthlyChart data={data.monthly} />
            </div>
          )}
        </QueryBoundary>
      </Section>
    </>
  )
}

function ListSection({ title, to, linkLabel, count, children }: { title: string; to: string; linkLabel: string; count?: number; children: React.ReactNode }) {
  return (
    <section className="rounded-lg border border-line bg-surface">
      <header className="flex flex-wrap items-center justify-between gap-x-3 gap-y-1 border-b border-sunken px-4 py-4 sm:px-5">
        <h2 className="flex items-center gap-2 text-[17px] font-semibold text-ink">
          {title}
          {count !== undefined && <span className="rounded-full bg-sunken px-2 py-0.5 text-xs font-semibold text-ink-2 tabular-nums">{count}</span>}
        </h2>
        <Link to={to} className="text-sm font-semibold whitespace-nowrap text-brand-600 hover:text-brand-700 hover:underline">
          {linkLabel}
        </Link>
      </header>
      {children}
    </section>
  )
}

function OverdueList() {
  const query = useQuery({ queryKey: ['payments', 'overdue', 'dashboard'], queryFn: () => paymentsApi.overdue({ take: 5, orderBy: 'DaysOverdue', isDescending: true }) })

  return (
    <ListSection title={t('Overdue payments')} to="/payments/overdue" linkLabel={t('View all')} count={query.data?.count}>
      <QueryBoundary query={query} loading={<div className="p-5"><ListSkeleton rows={3} /></div>} isEmpty={(page) => page.items.length === 0} empty={<p className="px-5 py-4 text-[13px] text-ink-3">{t('Everyone is up to date.')}</p>}>
        {(page) => (
          <ul className="divide-y divide-line">
            {page.items.map((student) => (
              <li key={student.studentId} className="relative flex items-center gap-3 px-4 py-2.5 hover:bg-canvas/70 sm:px-5">
                <div className="min-w-0 flex-1">
                  <Link to={`/students/${student.studentId}?tab=payments`} className="block truncate text-[13px] font-medium text-ink after:absolute after:inset-0 hover:text-brand-700">
                    {student.fullName}
                  </Link>
                  <p className="text-xs text-ink-3">{formatMoney(student.overdueAmount)}</p>
                </div>
                <Badge tone={student.daysOverdue >= 10 ? 'danger' : 'warning'}>{t('{{days}} d', { days: student.daysOverdue })}</Badge>
              </li>
            ))}
          </ul>
        )}
      </QueryBoundary>
    </ListSection>
  )
}

function TicketsList() {
  const query = useQuery({ queryKey: ['support', 'dashboard-open'], queryFn: () => supportApi.tickets({ take: 5, status: SupportTicketStatus.Open }) })

  return (
    <ListSection title={t('Open support requests')} to="/support" linkLabel={t('View all')} count={query.data?.count}>
      <QueryBoundary query={query} loading={<div className="p-5"><ListSkeleton rows={3} /></div>} isEmpty={(page) => page.items.length === 0} empty={<p className="px-5 py-4 text-[13px] text-ink-3">{t('No open requests.')}</p>}>
        {(page) => (
          <ul className="divide-y divide-line">
            {page.items.map((ticket) => (
              <li key={ticket.id} className="relative px-4 py-2.5 hover:bg-canvas/70 sm:px-5">
                <Link to={`/support/${ticket.id}`} className="block truncate text-[13px] font-medium text-ink after:absolute after:inset-0 hover:text-brand-700">
                  {ticket.title}
                </Link>
                <p className="text-xs text-ink-3">
                  {ticket.creatorName} · {formatDateTime(ticket.createdAt)}
                </p>
              </li>
            ))}
          </ul>
        )}
      </QueryBoundary>
    </ListSection>
  )
}

function AtRiskList() {
  const query = useQuery({
    queryKey: ['watchlist', 'dashboard'],
    queryFn: async () => {
      const page = await studentsApi.watchlist({ take: 500 })
      return page.items.filter((item) => riskReasons(item).length > 0).sort((a, b) => riskReasons(b).length - riskReasons(a).length)
    },
  })

  return (
    <ListSection title={t('Students at risk')} to="/watchlist" linkLabel={t('Watchlist')} count={query.data?.length}>
      <QueryBoundary query={query} loading={<div className="p-5"><ListSkeleton rows={3} /></div>} isEmpty={(items) => items.length === 0} empty={<p className="px-5 py-4 text-[13px] text-ink-3">{t('Nobody is currently flagged.')}</p>}>
        {(items) => (
          <ul className="divide-y divide-line">
            {items.slice(0, 5).map((item) => (
              <li key={item.studentId} className="relative px-4 py-2.5 hover:bg-canvas/70 sm:px-5">
                <Link to={`/students/${item.studentId}`} className="block truncate text-[13px] font-medium text-ink after:absolute after:inset-0 hover:text-brand-700">
                  {item.fullName}
                </Link>
                <p className="truncate text-xs text-ink-3">{riskReasons(item).join(' · ')}</p>
              </li>
            ))}
          </ul>
        )}
      </QueryBoundary>
    </ListSection>
  )
}
