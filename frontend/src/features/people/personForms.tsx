import { Controller, useFormContext } from 'react-hook-form'
import { Field } from '@/components/ui/Field'
import { Input } from '@/components/ui/controls'
import { PasswordInput } from '@/components/ui/PasswordInput'
import { PhoneInput } from '@/components/ui/PhoneInput'
import { LIMITS } from '@/lib/config'
import { suggestEmail } from '@/lib/format'
import { t } from '@/i18n'
import { MAX_LENGTH, requiredText } from '@/lib/validation'

export interface PersonValues {
  name: string
  surname: string
  patronymic: string
  phoneNumber: string | null
}

export interface AccountValues extends PersonValues {
  email: string
  password: string
}

const PHONE_PATTERN = /^\+994(10|50|55|60|70|77|99)\d{3}-\d{2}-\d{2}$/

export const emptyPerson: PersonValues = { name: '', surname: '', patronymic: '', phoneNumber: null }

/** Name, surname, patronymic and phone: shared by every person form. */
export function PersonFields({ nameRequired = true, lockNames = false }: { nameRequired?: boolean; lockNames?: boolean }) {
  const {
    register,
    control,
    formState: { errors },
  } = useFormContext<PersonValues>()

  return (
    <div className="grid gap-4 sm:grid-cols-2">
      <Field label={t('First name')} required={nameRequired} error={errors.name?.message}>
        <Input autoComplete="off" readOnly={lockNames} maxLength={MAX_LENGTH.personName} {...register('name', nameRequired ? { validate: requiredText(t('Enter a first name.')) } : {})} />
      </Field>
      <Field label={t('Last name')} required={nameRequired} error={errors.surname?.message}>
        <Input autoComplete="off" readOnly={lockNames} maxLength={MAX_LENGTH.personName} {...register('surname', nameRequired ? { validate: requiredText(t('Enter a last name.')) } : {})} />
      </Field>
      <Field label={t('Patronymic')} error={errors.patronymic?.message}>
        <Input autoComplete="off" maxLength={MAX_LENGTH.personName} {...register('patronymic')} />
      </Field>
      <Field label={t('Phone')} hint={t('Azerbaijani mobile number.')} error={errors.phoneNumber?.message}>
        <Controller
          control={control}
          name="phoneNumber"
          rules={{ validate: (value) => !value || PHONE_PATTERN.test(value) || t('Enter the full 7-digit number.') }}
          render={({ field }) => <PhoneInput value={field.value} onChange={field.onChange} />}
        />
      </Field>
    </div>
  )
}

/** Login email and initial password for newly created accounts. */
export function CredentialFields() {
  const {
    register,
    setValue,
    getValues,
    formState: { errors },
  } = useFormContext<AccountValues>()

  function suggest() {
    // Only fill in the email if the user hasn't typed one themselves.
    if (getValues('email')) return
    const [name, surname, patronymic] = [getValues('name'), getValues('surname'), getValues('patronymic')]
    const email = suggestEmail(name, surname, patronymic)
    if (email) setValue('email', email, { shouldValidate: false })
  }

  return (
    <div className="grid gap-4 sm:grid-cols-2">
      <Field label={t('Email')} required error={errors.email?.message} hint={t('Used to sign in.')}>
        <Input
          type="email"
          autoComplete="off"
          maxLength={MAX_LENGTH.email}
          onFocus={suggest}
          {...register('email', {
            required: t('Enter an email address.'),
            pattern: { value: /^\S+@\S+\.\S+$/, message: t('Enter a valid email address.') },
          })}
        />
      </Field>
      <Field label={t('Password')} required error={errors.password?.message} hint={t('At least {{minPasswordLength}} characters.', { minPasswordLength: LIMITS.minPasswordLength })}>
        <PasswordInput
          onGenerate={(password) => setValue('password', password, { shouldValidate: true })}
          {...register('password', {
            required: t('Enter a password.'),
            minLength: { value: LIMITS.minPasswordLength, message: t('Use at least {{minPasswordLength}} characters.', { minPasswordLength: LIMITS.minPasswordLength }) },
          })}
        />
      </Field>
    </div>
  )
}

/** Request body from form values: empty optionals become null. */
export function toPersonBody(values: PersonValues) {
  return {
    name: values.name.trim(),
    surname: values.surname.trim(),
    patronymic: values.patronymic.trim() || null,
    phoneNumber: values.phoneNumber || null,
  }
}
