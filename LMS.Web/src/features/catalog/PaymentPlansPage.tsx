import { useEffect, useState } from 'react'
import { useForm } from 'react-hook-form'
import { useQuery } from '@tanstack/react-query'
import { Plus, Wallet } from 'lucide-react'
import { planTypesApi } from '@/api/payments'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { useConfirm } from '@/components/ui/ConfirmProvider'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { Dialog, DialogBody, DialogFooter, DialogForm } from '@/components/ui/Dialog'
import { EmptyState } from '@/components/ui/EmptyState'
import { Field } from '@/components/ui/Field'
import { Checkbox, Input, Textarea } from '@/components/ui/controls'
import { PageHeader } from '@/components/ui/PageHeader'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { RowActions } from '@/components/ui/RowActions'
import { Section } from '@/components/ui/Section'
import { TableSkeleton } from '@/components/ui/Skeleton'
import { useAppMutation } from '@/hooks/useAppMutation'
import { formatDate } from '@/lib/dates'
import type { PaymentPlanType } from '@/types/models'
import { t } from '@/i18n'
import { NumberInput } from '@/components/ui/NumberInput'
import { MAX_LENGTH, numberRule, parseNumber, requiredText } from '@/lib/validation'

const installments = (interval: number, total: number) => Math.ceil(total / Math.max(interval, 1))

const cadence = (count: number, interval: number) =>
  interval === 1
    ? t('{{count}} installments, every month', { count })
    : t('{{count}} installments, every {{interval}} months', { count, interval })

export default function PaymentPlansPage() {
  const confirm = useConfirm()
  const [editing, setEditing] = useState<PaymentPlanType | 'new' | null>(null)
  const query = useQuery({ queryKey: ['payment-plans'], queryFn: planTypesApi.list })

  const remove = useAppMutation((plan: PaymentPlanType) => planTypesApi.remove(plan.id), {
    success: t('Payment plan deleted.'),
    invalidate: [['payment-plans']],
  })

  const columns: Column<PaymentPlanType>[] = [
    {
      key: 'name',
      header: t('Plan'),
      cell: (plan) => (
        <span>
          <span className="font-medium text-ink">{plan.name}</span>
          {plan.description && <span className="block max-w-xs truncate text-xs text-ink-3">{plan.description}</span>}
        </span>
      ),
    },
    {
      key: 'cadence',
      header: t('Cadence'),
      cell: (plan) => cadence(installments(plan.intervalMonths, plan.totalDurationMonths), plan.intervalMonths),
    },
    { key: 'duration', header: t('Duration'), hideBelow: 'md', cell: (plan) => t('{{count}} months', { count: plan.totalDurationMonths }) },
    { key: 'discount', header: t('Discount'), cell: (plan) => (plan.discountPercentage > 0 ? `${plan.discountPercentage}%` : <span className="text-ink-4">{t('None')}</span>) },
    { key: 'status', header: t('Status'), cell: (plan) => (plan.isActive ? <Badge tone="success" dot>{t('Active')}</Badge> : <Badge dot>{t('Inactive')}</Badge>) },
    { key: 'created', header: t('Created'), hideBelow: 'xl', cell: (plan) => formatDate(plan.createdAt) },
    {
      key: 'actions',
      header: t('Actions'),
      srOnlyHeader: true,
      align: 'right',
      mobile: 'footer',
      cell: (plan) => (
        <RowActions
          subject={plan.name}
          onEdit={() => setEditing(plan)}
          deleting={remove.isPending && remove.variables?.id === plan.id}
          onDelete={async () => {
            const ok = await confirm({
              title: t('Delete payment plan?'),
              message: (
                <>
                  <strong>{plan.name}</strong> {t('will be removed. This cannot be undone.')}
                </>
              ),
              confirmLabel: t('Delete plan'),
              tone: 'danger',
            })
            if (ok) remove.mutate(plan)
          }}
        />
      ),
    },
  ]

  return (
    <>
      <PageHeader
        title={t('Payment plans')}
        description={t('Templates for splitting a course price into installments. Students are assigned a plan when they enroll.')}
        actions={
          <Button variant="primary" icon={<Plus className="size-4" />} onClick={() => setEditing('new')}>
            {t('New plan')}
          </Button>
        }
      />
      <Section flush>
        <QueryBoundary query={query} loading={<TableSkeleton rows={4} columns={5} />}>
          {(plans) => (
            <DataTable
              caption={t('Payment plans')}
              columns={columns}
              rows={[...plans]}
              getKey={(plan) => plan.id}
              empty={<EmptyState icon={Wallet} title={t('No payment plans yet')} description={t('Create a plan before enrolling students, since every student needs one.')} action={<Button variant="primary" icon={<Plus className="size-4" />} onClick={() => setEditing('new')}>{t('New plan')}</Button>} />}
            />
          )}
        </QueryBoundary>
      </Section>
      <PlanDialog target={editing} onClose={() => setEditing(null)} />
    </>
  )
}

interface PlanValues {
  name: string
  intervalMonths: string
  totalDurationMonths: string
  discountPercentage: string
  description: string
  isActive: boolean
}

function PlanDialog({ target, onClose }: { target: PaymentPlanType | 'new' | null; onClose: () => void }) {
  const plan = target !== null && target !== 'new' ? target : null
  const { register, handleSubmit, reset, watch, formState } = useForm<PlanValues>({
    defaultValues: { name: '', intervalMonths: '1', totalDurationMonths: '12', discountPercentage: '0', description: '', isActive: true },
  })
  const { errors } = formState
  const [interval, total] = [parseNumber(watch('intervalMonths')) ?? Number.NaN, parseNumber(watch('totalDurationMonths')) ?? Number.NaN]

  useEffect(() => {
    if (target !== null) {
      reset({
        name: plan?.name ?? '',
        intervalMonths: String(plan?.intervalMonths ?? 1),
        totalDurationMonths: String(plan?.totalDurationMonths ?? 12),
        discountPercentage: String(plan?.discountPercentage ?? 0),
        description: plan?.description ?? '',
        isActive: plan?.isActive ?? true,
      })
    }
  }, [target, plan, reset])

  const save = useAppMutation(
    (values: PlanValues) => {
      const body = {
        name: values.name.trim(),
        intervalMonths: parseNumber(values.intervalMonths) as number,
        totalDurationMonths: parseNumber(values.totalDurationMonths) as number,
        discountPercentage: parseNumber(values.discountPercentage, 2) ?? 0,
        description: values.description.trim() || null,
        isActive: values.isActive,
      }
      return plan ? planTypesApi.update(plan.id, body) : planTypesApi.create(body)
    },
    { success: plan ? t('Payment plan updated.') : t('Payment plan created.'), invalidate: [['payment-plans']], onSuccess: onClose },
  )

  const preview = interval > 0 && total >= interval ? cadence(installments(interval, total), interval) : null

  return (
    <Dialog open={target !== null} onClose={onClose} dismissible={!save.isPending} title={plan ? t('Edit payment plan') : t('New payment plan')} size="md">
      <DialogForm onSubmit={handleSubmit((values) => save.mutate(values))}>
        <DialogBody className="space-y-4">
          <Field label={t('Name')} required error={errors.name?.message}>
            <Input autoFocus autoComplete="off" placeholder={t('e.g. Monthly payment')} maxLength={MAX_LENGTH.catalogName} {...register('name', { validate: requiredText(t('Enter a plan name.')) })} />
          </Field>
          <div className="grid gap-4 sm:grid-cols-2">
            <Field label={t('Interval (months)')} required error={errors.intervalMonths?.message}>
              <NumberInput {...register('intervalMonths', { validate: numberRule({ required: true, min: 1, max: 12, requiredMessage: t('Required.'), rangeMessage: t('Use 1 to 12 months.') }) })} />
            </Field>
            <Field label={t('Total duration (months)')} required error={errors.totalDurationMonths?.message}>
              <NumberInput
                {...register('totalDurationMonths', {
                  validate: {
                    range: numberRule({ required: true, min: 1, max: 120, requiredMessage: t('Required.'), rangeMessage: t('Use 1 to 120 months.') }),
                    interval: (value) => Number.isNaN(interval) || (parseNumber(value) ?? 0) >= interval || t('The duration can’t be shorter than the interval.'),
                  },
                })}
              />
            </Field>
          </div>
          {preview && <p className="rounded-md bg-brand-50 px-3 py-2 text-[13px] text-brand-800">{preview}</p>}
          <Field label={t('Discount (%)')} error={errors.discountPercentage?.message}>
            <NumberInput decimals={2} {...register('discountPercentage', { validate: numberRule({ decimals: 2, min: 0, max: 100, rangeMessage: t('Use 0–100.') }) })} />
          </Field>
          <Field label={t('Description')}>
            <Textarea rows={2} maxLength={MAX_LENGTH.shortText} {...register('description')} />
          </Field>
          <Checkbox label={t('Active')} description={t('Only active plans can be chosen for students.')} {...register('isActive')} />
        </DialogBody>
        <DialogFooter>
          <Button onClick={onClose} disabled={save.isPending}>{t('Cancel')}</Button>
          <Button type="submit" variant="primary" loading={save.isPending}>{plan ? t('Save changes') : t('Create plan')}</Button>
        </DialogFooter>
      </DialogForm>
    </Dialog>
  )
}
