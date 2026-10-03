import { useQuery } from '@tanstack/react-query'
import { BarChart3 } from 'lucide-react'
import { supportApi } from '@/api/content'
import { EmptyState } from '@/components/ui/EmptyState'
import { PageHeader } from '@/components/ui/PageHeader'
import { ProgressBar } from '@/components/ui/ProgressBar'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { Section } from '@/components/ui/Section'
import { SupportTicketStatus } from '@/types/enums'
import { STATUS_LABEL, STATUS_ORDER, STATUS_TONE } from './labels'
import { t } from '@/i18n'

export default function SupportAnalyticsPage() {
  const query = useQuery({ queryKey: ['support', 'analytics'], queryFn: supportApi.analytics })

  return (
    <>
      <PageHeader breadcrumbs={[{ label: t('Support'), to: '/support' }, { label: t('Analytics') }]} title={t('Support analytics')} description={t('How many requests came in, what they are about and where they stand.')} />
      <QueryBoundary
        query={query}
        isEmpty={(data) => data.totalTickets === 0}
        empty={<EmptyState icon={BarChart3} title={t('No tickets yet')} description={t('Analytics appear once students or teachers send requests.')} className="py-20" />}
      >
        {(data) => {
          const count = (status: SupportTicketStatus) => data.statusBreakdown.find((item) => item.status === status)?.count ?? 0
          const categories = [...data.categoryBreakdown].sort((a, b) => b.count - a.count)
          const top = Math.max(1, ...categories.map((item) => item.count))
          return (
            <div className="space-y-6">
              <Section title={t('Status')} description={t('{{totalTickets}} tickets in total', { totalTickets: data.totalTickets })}>
                <dl className="grid grid-cols-2 gap-x-6 gap-y-5 sm:grid-cols-4">
                  {STATUS_ORDER.map((status) => (
                    <div key={status}>
                      <dt className="text-xs font-medium text-ink-3">{STATUS_LABEL[status]}</dt>
                      <dd className="mt-1 text-2xl font-semibold tracking-tight text-ink tabular-nums">{count(status)}</dd>
                      <ProgressBar className="mt-2" value={count(status)} max={data.totalTickets} tone={STATUS_TONE[status]} label={t('{{value}} share', { value: STATUS_LABEL[status] })} />
                    </div>
                  ))}
                </dl>
              </Section>

              <Section title={t('By category')}>
                <ul className="space-y-4">
                  {categories.map((item) => (
                    <li key={item.category}>
                      <div className="mb-1.5 flex items-baseline justify-between gap-4 text-[13px]">
                        <span className="text-ink">{item.label}</span>
                        <span className="text-ink-3 tabular-nums">
                          <span className="font-medium text-ink">{item.count}</span> · {item.percentage.toFixed(0)}%
                        </span>
                      </div>
                      <ProgressBar value={item.count} max={top} label={t('{{label}}: {{count}} tickets', { label: item.label, count: item.count })} />
                    </li>
                  ))}
                </ul>
              </Section>
            </div>
          )
        }}
      </QueryBoundary>
    </>
  )
}
