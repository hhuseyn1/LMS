import { useEffect } from 'react'
import { Controller, FormProvider, useForm } from 'react-hook-form'
import { useQuery } from '@tanstack/react-query'
import { groupsApi } from '@/api/groups'
import { planTypesApi } from '@/api/payments'
import { facultiesApi } from '@/api/content'
import { studentsApi } from '@/api/people'
import { Button } from '@/components/ui/Button'
import { useConfirm } from '@/components/ui/ConfirmProvider'
import { Dialog, DialogBody, DialogFooter, DialogForm } from '@/components/ui/Dialog'
import { Field } from '@/components/ui/Field'
import { Select } from '@/components/ui/controls'
import { SearchSelect } from '@/components/ui/SearchSelect'
import { useToast } from '@/components/ui/Toast'
import { ApiError } from '@/lib/http'
import { useAppMutation } from '@/hooks/useAppMutation'
import { formatMoney } from '@/lib/format'
import { CredentialFields, PersonFields, emptyPerson, toPersonBody, type AccountValues } from '../people/personForms'
import { t } from '@/i18n'

interface Values extends AccountValues {
  facultyId: string
  groupId: string
  planId: string
}

const defaults: Values = { ...emptyPerson, email: '', password: '', facultyId: '', groupId: '', planId: '' }

export function CreateStudentDialog({ open, onClose }: { open: boolean; onClose: () => void }) {
  const confirm = useConfirm()
  const toast = useToast()
  const form = useForm<Values>({ defaultValues: defaults })
  const { handleSubmit, reset, control, watch, setValue, formState } = form
  const { errors } = formState
  const facultyId = watch('facultyId')

  useEffect(() => {
    if (open) reset(defaults)
  }, [open, reset])

  const faculties = useQuery({ queryKey: ['faculties', 'all'], queryFn: facultiesApi.all, enabled: open })
  const plans = useQuery({ queryKey: ['payment-plans'], queryFn: planTypesApi.list, enabled: open })
  const activePlans = (plans.data ?? []).filter((plan) => plan.isActive)

  const create = useAppMutation(
    (values: Values) =>
      studentsApi.create({
        ...toPersonBody(values),
        email: values.email.trim(),
        password: values.password,
        groupId: values.groupId,
        paymentPlanTypeId: values.planId,
      }),
    {
      success: (_, values) => t('Student created: {{name}} {{surname}}.', { name: values.name, surname: values.surname }),
      invalidate: [['students'], ['groups']],
      onSuccess: onClose,
      silentError: true,
      onError: async (error, values) => {
        // 410: a deleted student already owns this email. Offer to bring them back.
        if (error instanceof ApiError && error.status === 410) {
          const ok = await confirm({
            title: t('Reactivate existing student?'),
            message: t('A deleted student already uses {{email}}. Reactivate that student instead of creating a new one? They will sign in with the password entered here.', { email: values.email }),
            confirmLabel: t('Reactivate'),
          })
          if (ok) reactivate.mutate({ email: values.email.trim(), password: values.password })
        } else {
          toast.error(error)
        }
      },
    },
  )

  const reactivate = useAppMutation(({ email, password }: { email: string; password: string }) => studentsApi.reactivate(email, password), {
    success: t('Student reactivated.'),
    invalidate: [['students']],
    onSuccess: onClose,
  })

  const busy = create.isPending || reactivate.isPending

  return (
    <Dialog open={open} onClose={onClose} dismissible={!busy} title={t('New student')} description={t('Create the account and enroll the student in a group.')} size="lg">
      <FormProvider {...form}>
        <DialogForm onSubmit={handleSubmit((values) => create.mutate(values))}>
          <DialogBody className="space-y-6">
            <fieldset className="space-y-3">
              <legend className="text-sm font-semibold text-ink">{t('Personal details')}</legend>
              <PersonFields />
            </fieldset>

            <fieldset className="space-y-3">
              <legend className="text-sm font-semibold text-ink">{t('Account')}</legend>
              <CredentialFields />
            </fieldset>

            <fieldset className="space-y-3">
              <legend className="text-sm font-semibold text-ink">{t('Enrollment')}</legend>
              <div className="grid gap-4 sm:grid-cols-2">
                <Field label={t('Faculty')} required error={errors.facultyId?.message}>
                  <Select
                    {...form.register('facultyId', {
                      required: t('Choose a faculty.'),
                      onChange: () => setValue('groupId', ''),
                    })}
                  >
                    <option value="">{t('Select a faculty')}</option>
                    {faculties.data?.map((faculty) => (
                      <option key={faculty.id} value={faculty.id}>
                        {faculty.name}
                        {faculty.basePrice ? ` · ${formatMoney(faculty.basePrice)}` : t('· no base price')}
                      </option>
                    ))}
                  </Select>
                </Field>

                <Field label={t('Payment plan')} required error={errors.planId?.message}>
                  <Select {...form.register('planId', { required: t('Choose a payment plan.') })}>
                    <option value="">{t('Select a plan')}</option>
                    {activePlans.map((plan) => (
                      <option key={plan.id} value={plan.id}>
                        {plan.discountPercentage > 0
                          ? t('{{name}} · {{months}} mo, every {{interval}} mo, {{discount}}% off', { name: plan.name, months: plan.totalDurationMonths, interval: plan.intervalMonths, discount: plan.discountPercentage })
                          : t('{{name}} · {{months}} mo, every {{interval}} mo', { name: plan.name, months: plan.totalDurationMonths, interval: plan.intervalMonths })}
                      </option>
                    ))}
                  </Select>
                </Field>

                <Field label={t('Group')} required error={errors.groupId?.message} className="sm:col-span-2" hint={facultyId ? undefined : t('Choose a faculty first.')}>
                  <Controller
                    control={control}
                    name="groupId"
                    rules={{ required: t('Choose a group.') }}
                    render={({ field }) => (
                      <SearchSelect
                        key={facultyId}
                        value={field.value}
                        onChange={field.onChange}
                        disabled={!facultyId}
                        queryKey={`groups:${facultyId}`}
                        searchLabel={t('Groups')}
                        placeholder={t('Select a group')}
                        search={(term) =>
                          groupsApi
                            .list({ take: 30, facultyId, filterBy: 'Name', filterValue: term })
                            .then((page) => page.items)
                        }
                        getId={(group) => group.id}
                        getLabel={(group) => `${group.name} (${group.students.length}/${group.maxStudent})`}
                        isOptionDisabled={(group) => group.students.length >= group.maxStudent}
                      />
                    )}
                  />
                </Field>
              </div>
            </fieldset>
          </DialogBody>
          <DialogFooter>
            <Button onClick={onClose} disabled={busy}>
              {t('Cancel')}
            </Button>
            <Button type="submit" variant="primary" loading={busy}>
              {t('Create student')}
            </Button>
          </DialogFooter>
        </DialogForm>
      </FormProvider>
    </Dialog>
  )
}
