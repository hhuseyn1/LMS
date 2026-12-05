import { useEffect, useMemo, useState } from 'react'
import { useFieldArray, useForm } from 'react-hook-form'
import { useQuery } from '@tanstack/react-query'
import { ArrowLeftRight, CalendarPlus, CircleCheck, ListPlus, Plus, Trash2, Undo2, Wallet } from 'lucide-react'
import { paymentsApi, planTypesApi } from '@/api/payments'
import type { PaymentInstallment, PaymentPlanType, PaymentSchedule, Student } from '@/types/models'
import { Alert } from '@/components/ui/Alert'
import { Button, IconButton } from '@/components/ui/Button'
import { useConfirm } from '@/components/ui/ConfirmProvider'
import { Dialog, DialogBody, DialogFooter, DialogForm } from '@/components/ui/Dialog'
import { EmptyState } from '@/components/ui/EmptyState'
import { Field } from '@/components/ui/Field'
import { Input, Select, Textarea } from '@/components/ui/controls'
import { ProgressBar } from '@/components/ui/ProgressBar'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { Section } from '@/components/ui/Section'
import { ListSkeleton } from '@/components/ui/Skeleton'
import { useAppMutation } from '@/hooks/useAppMutation'
import { addDays, formatDate, today } from '@/lib/dates'
import { formatMoney } from '@/lib/format'
import { InstallmentBadge, orderedInstallments, summarize } from '../../payments/shared'
import { t } from '@/i18n'
import { NumberInput } from '@/components/ui/NumberInput'
import { MAX_LENGTH, MAX_MONEY, numberRule, parseNumber, requiredText } from '@/lib/validation'

export function PaymentsTab({ student, isAdmin }: { student: Student; isAdmin: boolean }) {
  const [planOpen, setPlanOpen] = useState(false)
  const [manualOpen, setManualOpen] = useState(false)
  const [switching, setSwitching] = useState<PaymentSchedule | null>(null)
  const [paying, setPaying] = useState<PaymentInstallment | null>(null)
  const confirm = useConfirm()

  const schedules = useQuery({ queryKey: ['students', 'schedules', student.id], queryFn: () => paymentsApi.schedules(student.id) })
  const plans = useQuery({ queryKey: ['payment-plans'], queryFn: planTypesApi.list })
  const activePlans = useMemo(() => (plans.data ?? []).filter((plan) => plan.isActive), [plans.data])

  const remove = useAppMutation((id: string) => paymentsApi.removeSchedule(id), {
    success: t('Payment schedule deleted.'),
    invalidate: [['students']],
  })

  const undoPayment = useAppMutation((id: string) => paymentsApi.markUnpaid(id), {
    success: t('Payment removed.'),
    invalidate: [['students'], ['payments']],
  })

  const blocked = schedules.data?.some((schedule) => summarize(schedule).hasUnpaid) ?? false

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h2 className="text-sm font-semibold text-ink">{t('Payment schedules')}</h2>
          <p className="text-[13px] text-ink-3">{t('Installments the student owes, and what has been paid.')}</p>
        </div>
        <div className="flex flex-wrap gap-2">
          <Button icon={<CalendarPlus className="size-4" />} onClick={() => setPlanOpen(true)}>
            {t('From a plan')}
          </Button>
          <Button icon={<ListPlus className="size-4" />} onClick={() => setManualOpen(true)}>
            {t('Custom schedule')}
          </Button>
        </div>
      </div>

      {blocked && (
        <Alert tone="info">{t('This student still has unpaid installments. The server will reject a new schedule until they are settled.')}</Alert>
      )}

      <QueryBoundary
        query={schedules}
        loading={<ListSkeleton rows={3} />}
        isEmpty={(items) => items.length === 0}
        empty={
          <Section>
            <EmptyState
              icon={Wallet}
              title={t('No payment schedule yet')}
              description={t('Create a schedule from one of the payment plans, or enter installments by hand.')}
            />
          </Section>
        }
      >
        {(items) => (
          <div className="space-y-5">
            {items.map((schedule) => {
              const summary = summarize(schedule)
              return (
                <Section
                  key={schedule.id}
                  flush
                  title={schedule.description || t('Schedule from {{value}}', { value: formatDate(schedule.createdAt) })}
                  description={t('{{paidCount}} of {{count}} installments paid · {{value}} of {{value2}}', { paidCount: summary.paidCount, count: summary.count, value: formatMoney(summary.paidAmount), value2: formatMoney(summary.total) })}
                  actions={
                    <>
                      {isAdmin && summary.hasUnpaid && (
                        <Button size="sm" icon={<ArrowLeftRight className="size-3.5" />} onClick={() => setSwitching(schedule)}>
                          {t('Switch plan')}
                        </Button>
                      )}
                      <Button
                        size="sm"
                        variant="danger-outline"
                        icon={<Trash2 className="size-3.5" />}
                        loading={remove.isPending && remove.variables === schedule.id}
                        onClick={async () => {
                          const ok = await confirm({
                            title: t('Delete this schedule?'),
                            message: t('All of its installments are removed. This cannot be undone.'),
                            confirmLabel: t('Delete schedule'),
                            tone: 'danger',
                          })
                          if (ok) remove.mutate(schedule.id)
                        }}
                      >
                        {t('Delete')}
                      </Button>
                    </>
                  }
                >
                  <div className="px-4 pt-4 sm:px-5">
                    <ProgressBar value={summary.paidAmount} max={summary.total} tone={summary.overdue ? 'warning' : 'success'} label={t('Amount paid')} />
                  </div>
                  <ul className="mt-2 divide-y divide-line">
                    {orderedInstallments(schedule).map((installment) => (
                      <li key={installment.id} className="flex flex-wrap items-center gap-x-4 gap-y-1 px-4 py-3 sm:px-5">
                        <span className="w-24 text-[13px] text-ink-2">{formatDate(installment.dueDate)}</span>
                        <span className="min-w-0 flex-1 text-[13px] text-ink">
                          <span className="block truncate">{installment.label ?? t('Installment')}</span>
                          {installment.paymentNote && <span className="block truncate text-[12px] text-ink-3">{installment.paymentNote}</span>}
                        </span>
                        <span className="w-28 text-right text-[13px] font-medium text-ink tabular-nums">{formatMoney(installment.amount)}</span>
                        <span className="w-36 sm:text-right">
                          <InstallmentBadge installment={installment} />
                        </span>
                        <span className="flex w-32 justify-end">
                          {!installment.isPaid && (
                            <Button size="sm" icon={<CircleCheck className="size-3.5" />} onClick={() => setPaying(installment)}>
                              {t('Mark paid')}
                            </Button>
                          )}
                          {installment.isPaid && isAdmin && (
                            <IconButton
                              label={t('Undo payment')}
                              size="sm"
                              disabled={undoPayment.isPending}
                              onClick={async () => {
                                const ok = await confirm({
                                  title: t('Undo this payment?'),
                                  message: t('The installment goes back to unpaid. Use this only to correct a mistake.'),
                                  confirmLabel: t('Undo payment'),
                                  tone: 'danger',
                                })
                                if (ok) undoPayment.mutate(installment.id)
                              }}
                            >
                              <Undo2 className="size-4" />
                            </IconButton>
                          )}
                        </span>
                      </li>
                    ))}
                  </ul>
                </Section>
              )
            })}
          </div>
        )}
      </QueryBoundary>

      <PlanScheduleDialog open={planOpen} onClose={() => setPlanOpen(false)} student={student} plans={activePlans} />
      <ManualScheduleDialog open={manualOpen} onClose={() => setManualOpen(false)} studentId={student.id} />
      <SwitchPlanDialog schedule={switching} onClose={() => setSwitching(null)} studentId={student.id} plans={activePlans} />
      <MarkPaidDialog installment={paying} onClose={() => setPaying(null)} />
    </div>
  )
}

/* ---------------------------------------------------------------- from a plan */

interface PlanValues {
  planId: string
  basePrice: string
  startDate: string
  duration: string
  discount: string
  description: string
}

const planDefaults = (): PlanValues => ({ planId: '', basePrice: '', startDate: today(), duration: '', discount: '', description: '' })

function addMonthsKeepingDay(date: string, months: number): string {
  const [y, m, d] = date.split('-').map(Number)
  const target = new Date(Date.UTC(y, m - 1 + months, 1))
  const lastDay = new Date(Date.UTC(target.getUTCFullYear(), target.getUTCMonth() + 1, 0)).getUTCDate()
  target.setUTCDate(Math.min(d, lastDay))
  return target.toISOString().slice(0, 10)
}

function installmentLabel(index: number, total: number, interval: number): string {
  if (total === 1) return t('Full payment')
  const unit = interval === 1 ? 'Month' : interval === 3 ? 'Quarter' : interval === 6 ? t('Half year') : interval === 12 ? 'Year' : `${interval}-month period`
  return `${unit} ${index}/${total}`
}

/** The number typed into a field, or null while it's empty or not a valid number yet. */
function numberOrNull(raw: string, decimals = 0): number | null {
  const value = parseNumber(raw, decimals)
  return value === null || Number.isNaN(value) ? null : value
}

/** Mirrors the server's schedule maths so the preview matches what will be created. */
export function previewSchedule(plan: PaymentPlanType | undefined, basePrice: number | null, startDate: string, durationOverride: number | null, extraDiscount: number | null) {
  if (!plan || !basePrice || basePrice <= 0) return null
  const duration = durationOverride ?? plan.totalDurationMonths
  if (duration <= 0 || plan.intervalMonths <= 0) return null
  const total = basePrice * (1 - plan.discountPercentage / 100) * (1 - (extraDiscount ?? 0) / 100)
  const count = Math.ceil(duration / plan.intervalMonths)
  const amount = Math.round((total / count) * 100) / 100
  return {
    saved: basePrice - total,
    total: amount * count,
    rows: Array.from({ length: count }, (_, index) => ({
      date: addMonthsKeepingDay(startDate, index * plan.intervalMonths),
      amount,
      label: installmentLabel(index + 1, count, plan.intervalMonths),
    })),
  }
}

function PlanScheduleDialog({ open, onClose, student, plans }: { open: boolean; onClose: () => void; student: Student; plans: PaymentPlanType[] }) {
  const { register, handleSubmit, reset, watch, formState } = useForm<PlanValues>({ defaultValues: planDefaults() })
  const { errors } = formState

  useEffect(() => {
    if (open) reset({ ...planDefaults(), basePrice: student.facultyBasePrice ? String(student.facultyBasePrice) : '' })
  }, [open, reset, student.facultyBasePrice])

  const values = watch()
  const plan = plans.find((candidate) => candidate.id === values.planId)
  const preview = previewSchedule(
    plan,
    numberOrNull(values.basePrice, 2),
    values.startDate || today(),
    numberOrNull(values.duration),
    numberOrNull(values.discount, 2),
  )

  const create = useAppMutation(
    (v: PlanValues) =>
      paymentsApi.createFromPlan(student.id, {
        paymentPlanTypeId: v.planId,
        baseCoursePrice: parseNumber(v.basePrice, 2),
        startDate: v.startDate,
        overrideDurationMonths: parseNumber(v.duration),
        discountPercentage: parseNumber(v.discount, 2),
        description: v.description.trim() || null,
      }),
    { success: t('Payment schedule created.'), invalidate: [['students']], onSuccess: onClose },
  )

  return (
    <Dialog open={open} onClose={onClose} dismissible={!create.isPending} title={t('Schedule from a payment plan')} description={t('Installments are calculated from the plan, the course price and any extra discount.')} size="lg">
      <DialogForm onSubmit={handleSubmit((v) => create.mutate(v))}>
        <DialogBody className="space-y-5">
          <div className="grid gap-4 sm:grid-cols-2">
            <Field label={t('Payment plan')} required error={errors.planId?.message} className="sm:col-span-2">
              <Select {...register('planId', { required: t('Choose a payment plan.') })}>
                <option value="">{t('Select a plan')}</option>
                {plans.map((candidate) => (
                  <option key={candidate.id} value={candidate.id}>
                    {candidate.name} ({candidate.discountPercentage}{t('% discount)')}
                  </option>
                ))}
              </Select>
            </Field>
            <Field
              label={t('Course price (AZN)')}
              required
              hint={student.facultyBasePrice ? t('Defaults to the faculty price.') : t('The faculty has no base price, so enter one.')}
              error={errors.basePrice?.message}
            >
              <NumberInput decimals={2} {...register('basePrice', { validate: numberRule({ required: true, decimals: 2, min: 0.01, max: MAX_MONEY, requiredMessage: t('Enter the course price.'), rangeMessage: t('Enter a price from 0.01 to {{max}}.', { max: MAX_MONEY }) }) })} />
            </Field>
            <Field label={t('Start date')} required error={errors.startDate?.message}>
              <Input type="date" {...register('startDate', { required: t('Choose a start date.') })} />
            </Field>
            <Field label={t('Override duration (months)')} hint={plan ? t('The plan runs {{totalDurationMonths}} months.', { totalDurationMonths: plan.totalDurationMonths }) : undefined} error={errors.duration?.message}>
              <NumberInput {...register('duration', { validate: numberRule({ min: 1, max: 120 }) })} />
            </Field>
            <Field label={t('Extra discount (%)')} error={errors.discount?.message}>
              <NumberInput decimals={2} {...register('discount', { validate: numberRule({ decimals: 2, min: 0, max: 100, rangeMessage: t('Use 0–100.') }) })} />
            </Field>
            <Field label={t('Description')} className="sm:col-span-2">
              <Input placeholder={t('e.g. Development course 2026')} maxLength={MAX_LENGTH.shortText} {...register('description')} />
            </Field>
          </div>

          {preview && (
            <div className="rounded-md border border-line">
              <div className="flex flex-wrap items-center justify-between gap-2 border-b border-line bg-canvas/70 px-3.5 py-2.5">
                <p className="text-[13px] font-semibold text-ink">{t('Preview · {{count}} installments', { count: preview.rows.length })}</p>
                <p className="text-xs text-ink-3">
                  {t('Total')} <span className="font-medium text-ink">{formatMoney(preview.total)}</span> {t('· saves')} {formatMoney(preview.saved)}
                </p>
              </div>
              <ul className="max-h-48 divide-y divide-line overflow-y-auto">
                {preview.rows.map((row) => (
                  <li key={row.date} className="flex items-center gap-3 px-3.5 py-2 text-[13px]">
                    <span className="w-24 text-ink-2">{formatDate(row.date)}</span>
                    <span className="flex-1 text-ink-3">{row.label}</span>
                    <span className="font-medium text-ink tabular-nums">{formatMoney(row.amount)}</span>
                  </li>
                ))}
              </ul>
            </div>
          )}
        </DialogBody>
        <DialogFooter>
          <Button onClick={onClose} disabled={create.isPending}>{t('Cancel')}</Button>
          <Button type="submit" variant="primary" loading={create.isPending}>{t('Create schedule')}</Button>
        </DialogFooter>
      </DialogForm>
    </Dialog>
  )
}

/* ---------------------------------------------------------------- manual schedule */

interface ManualValues {
  description: string
  installments: { dueDate: string; amount: string; label: string }[]
}

function ManualScheduleDialog({ open, onClose, studentId }: { open: boolean; onClose: () => void; studentId: string }) {
  const { register, control, handleSubmit, reset, formState } = useForm<ManualValues>({
    defaultValues: { description: '', installments: [{ dueDate: today(), amount: '', label: '' }] },
  })
  const { fields, append, remove } = useFieldArray({ control, name: 'installments' })
  const { errors } = formState

  useEffect(() => {
    if (open) reset({ description: '', installments: [{ dueDate: today(), amount: '', label: '' }] })
  }, [open, reset])

  const create = useAppMutation(
    (v: ManualValues) =>
      paymentsApi.createManual(studentId, {
        description: v.description.trim() || null,
        installments: v.installments.map((row) => ({ dueDate: row.dueDate, amount: parseNumber(row.amount, 2) as number, label: row.label.trim() || null })),
      }),
    { success: t('Payment schedule created.'), invalidate: [['students']], onSuccess: onClose },
  )

  return (
    <Dialog open={open} onClose={onClose} dismissible={!create.isPending} title={t('Custom payment schedule')} description={t('Enter each installment by hand.')} size="lg">
      <DialogForm onSubmit={handleSubmit((v) => create.mutate(v))}>
        <DialogBody className="space-y-5">
          <Field label={t('Description')}>
            <Input placeholder={t('e.g. Course payment 2026')} maxLength={MAX_LENGTH.shortText} {...register('description')} />
          </Field>

          <fieldset>
            <legend className="mb-2 text-sm font-semibold text-ink">{t('Installments')}</legend>
            <ul className="space-y-3">
              {fields.map((field, index) => (
                <li key={field.id} className="grid grid-cols-[1fr_auto] items-end gap-3 sm:grid-cols-[9rem_8rem_1fr_auto]">
                  <Field label={t('Due date')} required error={errors.installments?.[index]?.dueDate?.message} className="col-span-2 sm:col-span-1">
                    <Input type="date" {...register(`installments.${index}.dueDate`, { required: t('Required.') })} />
                  </Field>
                  <Field label={t('Amount (AZN)')} required error={errors.installments?.[index]?.amount?.message}>
                    <NumberInput decimals={2} {...register(`installments.${index}.amount`, { validate: numberRule({ required: true, decimals: 2, min: 0.01, max: MAX_MONEY, requiredMessage: t('Required.'), rangeMessage: t('0.01 to {{max}}.', { max: MAX_MONEY }) }) })} />
                  </Field>
                  <Field label={t('Label')}>
                    <Input placeholder={t('e.g. 1st installment')} maxLength={200} {...register(`installments.${index}.label`)} />
                  </Field>
                  <IconButton label={t('Remove installment {{value}}', { value: index + 1 })} variant="secondary" disabled={fields.length === 1} onClick={() => remove(index)}>
                    <Trash2 className="size-4" />
                  </IconButton>
                </li>
              ))}
            </ul>
            <Button size="sm" className="mt-3" icon={<Plus className="size-3.5" />} onClick={() => append({ dueDate: addDays(today(), 30), amount: '', label: '' })}>
              {t('Add installment')}
            </Button>
          </fieldset>
        </DialogBody>
        <DialogFooter>
          <Button onClick={onClose} disabled={create.isPending}>{t('Cancel')}</Button>
          <Button type="submit" variant="primary" loading={create.isPending}>{t('Create schedule')}</Button>
        </DialogFooter>
      </DialogForm>
    </Dialog>
  )
}

/* ---------------------------------------------------------------- switch plan */

interface SwitchValues {
  planId: string
  startDate: string
  discount: string
  reason: string
}

function SwitchPlanDialog({ schedule, onClose, studentId, plans }: { schedule: PaymentSchedule | null; onClose: () => void; studentId: string; plans: PaymentPlanType[] }) {
  const { register, handleSubmit, reset, formState } = useForm<SwitchValues>({ defaultValues: { planId: '', startDate: today(), discount: '', reason: '' } })
  const { errors } = formState

  useEffect(() => {
    if (schedule) reset({ planId: '', startDate: today(), discount: '', reason: '' })
  }, [schedule, reset])

  const mutation = useAppMutation(
    (v: SwitchValues) =>
      paymentsApi.switchPlan(studentId, schedule!.id, {
        newPaymentPlanTypeId: v.planId,
        newStartDate: v.startDate,
        discountPercentage: parseNumber(v.discount, 2),
        reason: v.reason.trim(),
      }),
    { success: t('Payment plan switched.'), invalidate: [['students']], onSuccess: onClose },
  )

  return (
    <Dialog open={schedule !== null} onClose={onClose} dismissible={!mutation.isPending} title={t('Switch payment plan')} size="md">
      <DialogForm onSubmit={handleSubmit((v) => mutation.mutate(v))}>
        <DialogBody className="space-y-4">
          <Alert tone="warning">
            {t('Unpaid installments of this schedule are cancelled (paid ones are kept) and a new schedule is created from the plan you choose. This can’t be undone.')}
          </Alert>
          <Field label={t('New plan')} required error={errors.planId?.message}>
            <Select {...register('planId', { required: t('Choose a plan.') })}>
              <option value="">{t('Select a plan')}</option>
              {plans.map((plan) => (
                <option key={plan.id} value={plan.id}>{plan.name} ({plan.discountPercentage}{t('% discount)')}</option>
              ))}
            </Select>
          </Field>
          <div className="grid gap-4 sm:grid-cols-2">
            <Field label={t('Start date')} required error={errors.startDate?.message}>
              <Input type="date" {...register('startDate', { required: t('Choose a start date.') })} />
            </Field>
            <Field label={t('Extra discount (%)')} error={errors.discount?.message}>
              <NumberInput decimals={2} {...register('discount', { validate: numberRule({ decimals: 2, min: 0, max: 100, rangeMessage: t('Use 0–100.') }) })} />
            </Field>
          </div>
          <Field label={t('Reason')} required error={errors.reason?.message}>
            <Textarea rows={2} maxLength={500} placeholder={t('Why is the plan being switched?')} {...register('reason', { validate: requiredText(t('A reason is required.')) })} />
          </Field>
        </DialogBody>
        <DialogFooter>
          <Button onClick={onClose} disabled={mutation.isPending}>{t('Cancel')}</Button>
          <Button type="submit" variant="primary" loading={mutation.isPending}>{t('Switch plan')}</Button>
        </DialogFooter>
      </DialogForm>
    </Dialog>
  )
}

/* ---------------------------------------------------------------- record a payment */

interface MarkPaidValues {
  paidOn: string
  note: string
}

function MarkPaidDialog({ installment, onClose }: { installment: PaymentInstallment | null; onClose: () => void }) {
  const { register, handleSubmit, reset, formState } = useForm<MarkPaidValues>({ defaultValues: { paidOn: today(), note: '' } })
  const { errors } = formState

  useEffect(() => {
    if (installment) reset({ paidOn: today(), note: '' })
  }, [installment, reset])

  const mutation = useAppMutation(
    (v: MarkPaidValues) => paymentsApi.markPaid(installment!.id, { paidOn: v.paidOn || null, note: v.note.trim() || null }),
    { success: t('Payment recorded.'), invalidate: [['students'], ['payments']], onSuccess: onClose },
  )

  return (
    <Dialog
      open={installment !== null}
      onClose={onClose}
      dismissible={!mutation.isPending}
      title={t('Record payment')}
      description={installment ? `${installment.label ?? t('Installment')} · ${formatMoney(installment.amount)}` : undefined}
      size="sm"
    >
      <DialogForm onSubmit={handleSubmit((v) => mutation.mutate(v))}>
        <DialogBody className="space-y-4">
          <Field label={t('Payment date')} required error={errors.paidOn?.message}>
            <Input
              type="date"
              max={today()}
              {...register('paidOn', {
                required: t('Choose the payment date.'),
                validate: (value) => value <= today() || t('The payment date cannot be in the future.'),
              })}
            />
          </Field>
          <Field label={t('Note')} hint={t('Receipt number, payment method or anything else worth keeping.')} error={errors.note?.message}>
            <Textarea rows={2} maxLength={500} {...register('note')} />
          </Field>
        </DialogBody>
        <DialogFooter>
          <Button onClick={onClose} disabled={mutation.isPending}>{t('Cancel')}</Button>
          <Button type="submit" variant="primary" loading={mutation.isPending}>{t('Mark paid')}</Button>
        </DialogFooter>
      </DialogForm>
    </Dialog>
  )
}
