import { useQuery } from '@tanstack/react-query'
import { Info, Wallet } from 'lucide-react'
import { authApi } from '@/api/auth'
import { paymentsApi } from '@/api/payments'
import { Alert } from '@/components/ui/Alert'
import { EmptyState } from '@/components/ui/EmptyState'
import { PageHeader } from '@/components/ui/PageHeader'
import { ProgressBar } from '@/components/ui/ProgressBar'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { Section } from '@/components/ui/Section'
import { ListSkeleton } from '@/components/ui/Skeleton'
import { useCurrentUser } from '@/features/auth/AuthProvider'
import { formatDate } from '@/lib/dates'
import { formatMoney } from '@/lib/format'
import type { PaymentSchedule } from '@/types/models'
import { InstallmentBadge, orderedInstallments, summarize } from './shared'
import { t } from '@/i18n'

export default function StudentPaymentsPage() {
  const user = useCurrentUser()
  const schedules = useQuery({ queryKey: ['payments', 'mine', user.id], queryFn: () => paymentsApi.schedules(user.id) })
  const me = useQuery({ queryKey: ['payments', 'me-status'], queryFn: authApi.self })

  return (
    <>
      <PageHeader title={t('Payments')} description={t('Your payment schedule and what is due.')} />

      <div className="space-y-4">
        {me.data?.isFrozen && (
          <Alert tone="danger" title={t('Your account is frozen')}>{t('An installment is overdue. Settle what is due with the office to restore access.')}</Alert>
        )}
        {me.data?.isOnAcademicLeave && <Alert tone="warning" title={t('You are on academic leave')}>{t('Payments are paused while you are on leave. Contact the office with any questions.')}</Alert>}

        <QueryBoundary
          query={schedules}
          loading={<ListSkeleton rows={4} />}
          isEmpty={(items) => items.length === 0}
          empty={
            <Section>
              <EmptyState icon={Wallet} title={t('No payment schedule yet')} description={t('The office creates your schedule when you enroll. Contact them if you expected one.')} />
            </Section>
          }
        >
          {(items) => (
            <div className="space-y-6">
              {items.map((schedule) => (
                <ScheduleCard key={schedule.id} schedule={schedule} />
              ))}
            </div>
          )}
        </QueryBoundary>
      </div>
    </>
  )
}

function ScheduleCard({ schedule }: { schedule: PaymentSchedule }) {
  const summary = summarize(schedule)
  const installments = orderedInstallments(schedule)

  return (
    <Section
      flush
      title={schedule.description || t('Schedule from {{value}}', { value: formatDate(schedule.createdAt) })}
      description={t('{{paidCount}} of {{count}} installments paid · {{value}} of {{value2}}', { paidCount: summary.paidCount, count: summary.count, value: formatMoney(summary.paidAmount), value2: formatMoney(summary.total) })}
    >
      <div className="px-4 pt-4 sm:px-5">
        <ProgressBar value={summary.paidAmount} max={summary.total} tone={summary.overdue ? 'warning' : 'success'} label={t('Amount paid')} />
      </div>

      <ul className="mt-2 divide-y divide-line">
        {installments.map((installment) => (
          <li key={installment.id} className="flex flex-wrap items-center gap-x-4 gap-y-1 px-4 py-3 sm:px-5">
            <span className="w-24 text-[13px] text-ink-2">{formatDate(installment.dueDate)}</span>
            <span className="min-w-0 flex-1 truncate text-[13px] text-ink">{installment.label ?? t('Installment')}</span>
            <span className="w-28 text-right text-[13px] font-medium text-ink tabular-nums">{formatMoney(installment.amount)}</span>
            <span className="w-36 sm:text-right">
              <InstallmentBadge installment={installment} />
            </span>
          </li>
        ))}
      </ul>

      {summary.hasUnpaid && (
        <p className="flex items-start gap-2 border-t border-line bg-canvas/60 px-4 py-3 text-[13px] text-ink-3 sm:px-5">
          <Info className="mt-0.5 size-4 shrink-0" />
          {t('Payments are made at the office. Your schedule is updated as soon as the office records the payment.')}
        </p>
      )}
    </Section>
  )
}
