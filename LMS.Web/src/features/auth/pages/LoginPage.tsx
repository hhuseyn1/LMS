import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { PreferenceControls } from '@/components/layout/PreferenceControls'
import { BrandMark } from '@/components/layout/Brand'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { Field } from '@/components/ui/Field'
import { Input } from '@/components/ui/controls'
import { PasswordInput } from '@/components/ui/PasswordInput'
import { errorMessage } from '@/lib/http'
import { ApiError } from '@/lib/http'
import { useAuth } from '../AuthProvider'
import { t } from '@/i18n'

interface LoginValues {
  email: string
  password: string
}

export default function LoginPage() {
  const { status, login } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const [formError, setFormError] = useState<string | null>(null)
  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<LoginValues>({ defaultValues: { email: '', password: '' } })

  const from = (location.state as { from?: string } | null)?.from ?? '/dashboard'

  if (status === 'authenticated') return <Navigate to={from} replace />

  async function onSubmit(values: LoginValues) {
    setFormError(null)
    try {
      await login(values.email.trim(), values.password)
      navigate(from, { replace: true })
    } catch (error) {
      if (error instanceof ApiError && (error.status === 400 || error.status === 401)) {
        setFormError(t('Invalid email or password.'))
      } else {
        setFormError(errorMessage(error))
      }
    }
  }

  return (
    <div className="grid min-h-dvh lg:grid-cols-[minmax(0,1fr)_32rem]">
      <div className="hidden bg-brand-panel p-10 text-white lg:flex lg:flex-col lg:justify-between">
        <div className="flex items-center gap-2.5">
          <BrandMark />
          <span className="text-[15px] font-semibold tracking-tight">LMS</span>
        </div>
        <div className="max-w-md">
          <p className="text-2xl leading-snug font-semibold tracking-tight text-white">
            {t('Lessons, attendance, homework, exams and payments in one place.')}
          </p>
          <p className="mt-3 text-sm text-white/70">{t('Sign in with the account your academy created for you.')}</p>
        </div>
      </div>

      <main className="relative flex items-center justify-center px-5 py-10">
        <PreferenceControls className="absolute top-4 right-4 left-4 justify-end gap-3" />
        <div className="w-full max-w-sm">
          <div className="mb-8 flex items-center gap-2.5 lg:hidden">
            <BrandMark />
            <span className="text-[15px] font-semibold tracking-tight">LMS</span>
          </div>

          <h1 className="text-2xl font-semibold tracking-tight text-ink">{t('Sign in')}</h1>
          <p className="mt-1 text-sm text-ink-3">{t('Enter your email and password to continue.')}</p>

          <form noValidate onSubmit={handleSubmit(onSubmit)} className="mt-7 space-y-4">
            {formError && <Alert tone="danger">{formError}</Alert>}

            <Field label={t('Email')} error={errors.email?.message}>
              <Input
                type="email"
                autoComplete="username"
                autoFocus
                inputMode="email"
                {...register('email', {
                  required: t('Enter your email.'),
                  pattern: { value: /^\S+@\S+\.\S+$/, message: t('Enter a valid email address.') },
                })}
              />
            </Field>

            <Field label={t('Password')} error={errors.password?.message}>
              <PasswordInput autoComplete="current-password" {...register('password', { required: t('Enter your password.') })} />
            </Field>

            <Button type="submit" variant="primary" loading={isSubmitting} className="w-full">
              {isSubmitting ? t('Signing in…') : t('Sign in')}
            </Button>
          </form>
        </div>
      </main>
    </div>
  )
}
