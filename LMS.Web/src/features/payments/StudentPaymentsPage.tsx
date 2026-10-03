import { useEffect, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { CreditCard, Wallet } from 'lucide-react'
import { authApi } from '@/api/auth'
import { paymentsApi } from '@/api/payments'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { EmptyState } from '@/components/ui/EmptyState'
import { PageHeader } from '@/components/ui/PageHeader'
import { ProgressBar } from '@/components/ui/ProgressBar'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { Section } from '@/components/ui/Section'
import { ListSkeleton } from '@/components/ui/Skeleton'
import { useCurrentUser } from '@/features/auth/AuthProvider'
import { useAppMutation } from '@/hooks/useAppMutation'
import { cn } from '@/lib/cn'
import { formatDate } from '@/lib/dates'
import { formatMoney } from '@/lib/format'
import type { PaymentSchedule } from '@/types/models'
import { InstallmentBadge, orderedInstallments, summarize } from './shared'
import { t } from '@/i18n'

export default function StudentPaymentsPage() {
  const user = useCurrentUser()
  const queryClient = useQueryClient()
  const [searchParams, setSearchParams] = useSearchParams()
  const returningFromCheckout = searchParams.has('session_id') || searchParams.has('paid')

  const schedules = useQuery({ queryKey: ['payments', 'mine', user.id], queryFn: () => paymentsApi.schedules(user.id) })
  const me = useQuery({ queryKey: ['payments', 'me-status'], queryFn: authApi.self })

  // After returning from checkout the payment is confirmed asynchronously, so refresh once shortly after.
  useEffect(() => {
    if (!returningFromCheckout) return
    const timer = window.setTimeout(() => {
      void queryClient.invalidateQueries({ queryKey: ['payments'] })
      setSearchParams({}, { replace: true })
    }, 4000)
    return () => window.clearTimeout(timer)
  }, [returningFromCheckout, queryClient, setSearchParams])

  return (
    <>
      <PageHeader title={t('Payments')} description={t('Your payment schedule and what is due.')} />

      <div className="space-y-4">
        {returningFromCheckout && <Alert tone="info" title={t('Processing your payment')}>{t('This page will refresh in a moment. If the payment doesn’t show up, contact the office.')}</Alert>}
        {me.data?.isFrozen && (
          <Alert tone="danger" title={t('Your account is frozen')}>{t('An installment is overdue. Pay what is due below, or contact the office, to restore access.')}</Alert>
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
  const unpaid = installments.filter((item) => !item.isPaid)
  const [count, setCount] = useState(1)
  const selected = unpaid.slice(0, count)
  const total = selected.reduce((sum, item) => sum + item.amount, 0)

  const pay = useAppMutation((ids: string[]) => paymentsApi.checkout(ids), {
    onSuccess: (url) => {
      // Hand off to the hosted checkout page.
      window.location.assign(String(url).replace(/^"|"$/g, ''))
    },
  })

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
        {installments.map((installment) => {
          const position = unpaid.findIndex((item) => item.id === installment.id)
          const isSelected = position >= 0 && position < count
          return (
            <li key={installment.id} className={cn('flex flex-wrap items-center gap-x-4 gap-y-1 px-4 py-3 sm:px-5', isSelected && 'bg-brand-50/60')}>
              <span className="w-24 text-[13px] text-ink-2">{formatDate(installment.dueDate)}</span>
              <span className="min-w-0 flex-1 truncate text-[13px] text-ink">{installment.label ?? t('Installment')}</span>
              <span className="w-28 text-right text-[13px] font-medium text-ink tabular-nums">{formatMoney(installment.amount)}</span>
              <span className="w-36 sm:text-right">
                <InstallmentBadge installment={installment} />
              </span>
            </li>
          )
        })}
      </ul>

      {unpaid.length > 0 && (
        <div className="border-t border-line bg-canvas/60 px-4 py-4 sm:px-5">
          <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
            <div>
              <p className="text-sm font-medium text-ink">
                {count === 1 ? t('Pay {{value}}', { value: unpaid[0].label ?? formatDate(unpaid[0].dueDate) }) : t('Pay the next {{count}} installments', { count })}
              </p>
              {unpaid.length > 1 && (
                <label className="mt-1.5 flex items-center gap-2 text-[13px] text-ink-3">
                  {t('Pay ahead')}
                  <select
                    value={count}
                    onChange={(event) => setCount(Number(event.target.value))}
                    className="h-8 rounded-md border border-line-strong bg-surface px-2 text-[13px] text-ink"
                  >
                    {unpaid.map((_, index) => (
                      <option key={index} value={index + 1}>
                        {t('{{count}} installment', { count: index + 1 })}
                      </option>
                    ))}
                  </select>
                </label>
              )}
            </div>
            <Button variant="primary" icon={<CreditCard className="size-4" />} loading={pay.isPending} onClick={() => pay.mutate(selected.map((item) => item.id))}>
              {t('Pay {{amount}}', { amount: formatMoney(total) })}
            </Button>
          </div>
        </div>
      )}
    </Section>
  )
}
