import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { PreferenceControls } from '@/components/layout/PreferenceControls'
import { BrandMark, Wordmark } from '@/components/layout/Brand'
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
    <div className="grid min-h-dvh bg-surface lg:grid-cols-[minmax(0,1.15fr)_minmax(0,1fr)]">
      <section aria-label={t('About Logbook')} className="hidden flex-col justify-between gap-12 bg-brand-panel px-14 py-12 text-white lg:flex">
        <div className="flex items-center gap-2.5">
          <BrandMark className="size-[38px]" />
          <Wordmark className="text-[22px]" />
        </div>
        <div className="max-w-[520px] space-y-5">
          <p className="font-display text-[52px] leading-[1.05] font-bold tracking-[-0.03em]">
            {t('Every lesson, homework and payment in one place.')}
          </p>
          <p className="text-[17px] leading-relaxed text-nav-ink">{t('One home for the students, teachers, managers and admins of your academy.')}</p>
        </div>
        <ul className="grid max-w-[520px] grid-cols-3 gap-3">
          {[
            [t('Schedule'), t('Live calendar')],
            [t('Progress'), t('Track roadmap')],
            [t('Payments'), t('Installments')],
          ].map(([label, value]) => (
            <li key={label} className="flex flex-col gap-1.5 rounded-[12px] border border-nav-line p-4">
              <span className="text-[13px] text-nav-ink-muted">{label}</span>
              <span className="font-semibold">{value}</span>
            </li>
          ))}
        </ul>
      </section>

      <main className="relative flex items-center justify-center px-6 py-12">
        <PreferenceControls className="absolute top-4 right-4 left-4 justify-end gap-3" />
        <div className="w-full max-w-[400px]">
          <div className="mb-8 flex items-center gap-2.5 lg:hidden">
            <BrandMark />
            <Wordmark className="text-ink" />
          </div>

          <h1 className="text-[30px] leading-tight font-bold text-ink">{t('Sign in')}</h1>
          <p className="mt-1.5 text-[15px] text-ink-3">{t('Use the email your academy gave you.')}</p>

          <form noValidate onSubmit={handleSubmit(onSubmit)} className="mt-7 space-y-5">
            {formError && <Alert tone="danger">{formError}</Alert>}

            <Field label={t('Email')} error={errors.email?.message}>
              <Input
                type="email"
                autoComplete="username"
                autoFocus
                inputMode="email"
                placeholder="you@academy.az"
                className="sm:h-[46px]"
                {...register('email', {
                  required: t('Enter your email.'),
                  pattern: { value: /^\S+@\S+\.\S+$/, message: t('Enter a valid email address.') },
                })}
              />
            </Field>

            <Field label={t('Password')} error={errors.password?.message}>
              <PasswordInput autoComplete="current-password" className="sm:h-[46px]" {...register('password', { required: t('Enter your password.') })} />
            </Field>

            <Button type="submit" variant="primary" loading={isSubmitting} className="h-12 w-full text-base">
              {isSubmitting ? t('Signing in…') : t('Sign in')}
            </Button>
            <p className="text-center text-[13px] text-ink-3">{t('Trouble signing in? Contact your academy manager.')}</p>
          </form>
        </div>
      </main>
    </div>
  )
}
