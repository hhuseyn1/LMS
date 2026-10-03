import { ShieldAlert } from 'lucide-react'
import { ButtonLink } from '@/components/ui/Button'
import { EmptyState } from '@/components/ui/EmptyState'
import { t } from '@/i18n'

export function ForbiddenPage() {
  return (
    <EmptyState
      icon={ShieldAlert}
      title={t('You don\'t have access to this page')}
      description={t('Your role doesn\'t include this section. If you think this is a mistake, contact an administrator.')}
      action={<ButtonLink to="/dashboard" variant="primary">{t('Go to dashboard')}</ButtonLink>}
      className="py-24"
    />
  )
}
