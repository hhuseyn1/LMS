import { AlertTriangle, RotateCw } from 'lucide-react'
import { cn } from '@/lib/cn'
import { errorMessage } from '@/lib/http'
import { Button } from './Button'
import { t } from '@/i18n'

interface ErrorStateProps {
  error?: unknown
  title?: string
  onRetry?: () => void
  className?: string
}

export function ErrorState({ error, title = t('Could not load this'), onRetry, className }: ErrorStateProps) {
  return (
    <div role="alert" className={cn('flex flex-col items-center px-6 py-12 text-center', className)}>
      <span className="mb-3 inline-flex size-10 items-center justify-center rounded-md bg-danger-soft text-danger">
        <AlertTriangle className="size-5" aria-hidden="true" />
      </span>
      <h3 className="text-sm font-semibold text-ink">{title}</h3>
      <p className="mt-1 max-w-md text-[13px] text-ink-3">{errorMessage(error)}</p>
      {onRetry && (
        <Button className="mt-4" size="sm" icon={<RotateCw className="size-3.5" />} onClick={onRetry}>
          {t('Try again')}
        </Button>
      )}
    </div>
  )
}
