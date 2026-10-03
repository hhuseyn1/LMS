import { AlertCircle, AlertTriangle, CheckCircle2, Info } from 'lucide-react'
import type { ReactNode } from 'react'
import { cn } from '@/lib/cn'

type AlertTone = 'info' | 'success' | 'warning' | 'danger'

const styles: Record<AlertTone, { box: string; icon: ReactNode }> = {
  info: { box: 'border-info/25 bg-info-soft text-info', icon: <Info className="size-4" /> },
  success: { box: 'border-success/25 bg-success-soft text-success', icon: <CheckCircle2 className="size-4" /> },
  warning: { box: 'border-warning/30 bg-warning-soft text-warning', icon: <AlertTriangle className="size-4" /> },
  danger: { box: 'border-danger/25 bg-danger-soft text-danger', icon: <AlertCircle className="size-4" /> },
}

interface AlertProps {
  tone?: AlertTone
  title?: string
  children?: ReactNode
  action?: ReactNode
  className?: string
}

export function Alert({ tone = 'info', title, children, action, className }: AlertProps) {
  const style = styles[tone]
  return (
    <div role={tone === 'danger' ? 'alert' : 'status'} className={cn('flex gap-3 rounded-lg border px-4 py-3', style.box, className)}>
      <span className="mt-0.5 shrink-0" aria-hidden="true">
        {style.icon}
      </span>
      <div className="min-w-0 flex-1 text-[13px] leading-relaxed">
        {title && <p className="font-semibold">{title}</p>}
        {children && <div className={cn(title && 'mt-0.5', 'text-ink-2')}>{children}</div>}
      </div>
      {action && <div className="shrink-0 self-center">{action}</div>}
    </div>
  )
}
