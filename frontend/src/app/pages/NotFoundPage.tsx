import { SearchX } from 'lucide-react'
import { ButtonLink } from '@/components/ui/Button'
import { EmptyState } from '@/components/ui/EmptyState'
import { t } from '@/i18n'

export default function NotFoundPage() {
  return (
    <EmptyState
      icon={SearchX}
      title={t('Page not found')}
      description={t('The page you are looking for doesn\'t exist or has moved.')}
      action={<ButtonLink to="/dashboard" variant="primary">{t('Go to dashboard')}</ButtonLink>}
      className="py-24"
    />
  )
}
