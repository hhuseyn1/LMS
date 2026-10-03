import { useEffect } from 'react'
import { useForm } from 'react-hook-form'
import { authApi } from '@/api/auth'
import { Button } from '@/components/ui/Button'
import { Dialog, DialogBody, DialogFooter, DialogForm } from '@/components/ui/Dialog'
import { Field } from '@/components/ui/Field'
import { PasswordInput } from '@/components/ui/PasswordInput'
import { useAppMutation } from '@/hooks/useAppMutation'
import { LIMITS } from '@/lib/config'
import { t } from '@/i18n'

interface ResetPasswordDialogProps {
  open: boolean
  onClose: () => void
  userId: string
  userName: string
}

export function ResetPasswordDialog({ open, onClose, userId, userName }: ResetPasswordDialogProps) {
  const {
    register,
    handleSubmit,
    setValue,
    reset,
    formState: { errors },
  } = useForm<{ password: string }>({ defaultValues: { password: '' } })

  useEffect(() => {
    if (open) reset({ password: '' })
  }, [open, reset])

  const mutation = useAppMutation((password: string) => authApi.resetPassword(userId, password), {
    success: t('Password reset for {{userName}}.', { userName }),
    onSuccess: onClose,
  })

  return (
    <Dialog
      open={open}
      onClose={onClose}
      dismissible={!mutation.isPending}
      title={t('Reset password')}
      description={t('Set a new password for {{userName}}. Share it with them securely.', { userName })}
      size="sm"
    >
      <DialogForm onSubmit={handleSubmit(({ password }) => mutation.mutate(password))}>
        <DialogBody>
          <Field label={t('New password')} required error={errors.password?.message} hint={t('At least {{minPasswordLength}} characters.', { minPasswordLength: LIMITS.minPasswordLength })}>
            <PasswordInput
              autoFocus
              onGenerate={(value) => setValue('password', value, { shouldValidate: true })}
              {...register('password', {
                required: t('Enter a new password.'),
                minLength: { value: LIMITS.minPasswordLength, message: t('Use at least {{minPasswordLength}} characters.', { minPasswordLength: LIMITS.minPasswordLength }) },
              })}
            />
          </Field>
        </DialogBody>
        <DialogFooter>
          <Button onClick={onClose} disabled={mutation.isPending}>
            {t('Cancel')}
          </Button>
          <Button type="submit" variant="primary" loading={mutation.isPending}>
            {t('Reset password')}
          </Button>
        </DialogFooter>
      </DialogForm>
    </Dialog>
  )
}
