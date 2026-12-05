import { useEffect } from 'react'
import { FormProvider, useForm } from 'react-hook-form'
import { Button } from '@/components/ui/Button'
import { Dialog, DialogBody, DialogFooter, DialogForm } from '@/components/ui/Dialog'
import { useAppMutation } from '@/hooks/useAppMutation'
import { CredentialFields, PersonFields, emptyPerson, toPersonBody, type AccountValues } from './personForms'
import type { NewAccount } from '@/api/people'
import { t } from '@/i18n'
import { accountLabels, type AccountKind } from './labels'

interface CreateAccountDialogProps {
  open: boolean
  onClose: () => void
  /** "teacher", "manager" … used in titles and toasts. */
  noun: AccountKind
  create: (body: NewAccount) => Promise<unknown>
  invalidate: string[][]
}

const defaults: AccountValues = { ...emptyPerson, email: '', password: '' }

export function CreateAccountDialog({ open, onClose, noun, create, invalidate }: CreateAccountDialogProps) {
  const form = useForm<AccountValues>({ defaultValues: defaults })

  useEffect(() => {
    if (open) form.reset(defaults)
  }, [open, form])

  const labels = accountLabels(noun)
  const mutation = useAppMutation(
    (values: AccountValues) => create({ ...toPersonBody(values), email: values.email.trim(), password: values.password }),
    {
      success: (_, values) => labels.created(`${values.name} ${values.surname}`),
      invalidate,
      onSuccess: onClose,
    },
  )

  return (
    <Dialog
      open={open}
      onClose={onClose}
      dismissible={!mutation.isPending}
      title={labels.newAction}
      description={t('Create the account. They can sign in with the email and password below.')}
      size="lg"
    >
      <FormProvider {...form}>
        <DialogForm onSubmit={form.handleSubmit((values) => mutation.mutate(values))}>
          <DialogBody className="space-y-6">
            <fieldset className="space-y-3">
              <legend className="text-sm font-semibold text-ink">{t('Personal details')}</legend>
              <PersonFields />
            </fieldset>
            <fieldset className="space-y-3">
              <legend className="text-sm font-semibold text-ink">{t('Account')}</legend>
              <CredentialFields />
            </fieldset>
          </DialogBody>
          <DialogFooter>
            <Button onClick={onClose} disabled={mutation.isPending}>
              {t('Cancel')}
            </Button>
            <Button type="submit" variant="primary" loading={mutation.isPending}>
              {labels.createAction}
            </Button>
          </DialogFooter>
        </DialogForm>
      </FormProvider>
    </Dialog>
  )
}
