import { Badge } from '@/components/ui/Badge'
import { formatDate } from '@/lib/dates'
import type { PaymentInstallment, PaymentSchedule } from '@/types/models'
import { t } from '@/i18n'

export function InstallmentBadge({ installment }: { installment: PaymentInstallment }) {
  if (installment.isPaid) {
    return <Badge tone="success" dot>{t('Paid')}{installment.paidAt ? ` ${formatDate(installment.paidAt)}` : ''}</Badge>
  }
  if (installment.daysOverdue > 30) return <Badge tone="danger" dot>{t('Overdue {{days}} d', { days: installment.daysOverdue })}</Badge>
  if (installment.daysOverdue > 0) return <Badge tone="warning" dot>{t('Overdue {{days}} d', { days: installment.daysOverdue })}</Badge>
  return <Badge dot>{t('Upcoming')}</Badge>
}

export function summarize(schedule: PaymentSchedule) {
  const total = schedule.installments.reduce((sum, item) => sum + item.amount, 0)
  const paid = schedule.installments.filter((item) => item.isPaid)
  const paidAmount = paid.reduce((sum, item) => sum + item.amount, 0)
  return {
    total,
    paidAmount,
    paidCount: paid.length,
    count: schedule.installments.length,
    hasUnpaid: paid.length < schedule.installments.length,
    overdue: schedule.installments.some((item) => !item.isPaid && item.daysOverdue > 0),
  }
}

export function orderedInstallments(schedule: PaymentSchedule): PaymentInstallment[] {
  return [...schedule.installments].sort((a, b) => a.dueDate.localeCompare(b.dueDate))
}
