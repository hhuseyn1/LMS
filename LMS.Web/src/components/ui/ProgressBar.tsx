import { cn } from '@/lib/cn'
import type { Tone } from './Badge'

const fills: Record<Tone, string> = {
  neutral: 'bg-ink-3',
  brand: 'bg-brand-500',
  success: 'bg-success',
  warning: 'bg-warning',
  danger: 'bg-danger',
  info: 'bg-info',
}

interface ProgressBarProps {
  value: number
  max?: number
  tone?: Tone
  label: string
  className?: string
}

export function ProgressBar({ value, max = 100, tone = 'brand', label, className }: ProgressBarProps) {
  const ratio = max > 0 ? Math.min(1, Math.max(0, value / max)) : 0
  return (
    <div
      role="progressbar"
      aria-label={label}
      aria-valuemin={0}
      aria-valuemax={max}
      aria-valuenow={value}
      className={cn('h-1.5 w-full overflow-hidden rounded-full bg-line', className)}
    >
      <div className={cn('h-full rounded-full transition-[width] duration-500', fills[tone])} style={{ width: `${ratio * 100}%` }} />
    </div>
  )
}
