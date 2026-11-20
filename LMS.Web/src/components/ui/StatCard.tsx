import type { ReactNode } from 'react'
import { cn } from '@/lib/cn'

export type StatNoteTone = 'neutral' | 'success' | 'warning' | 'danger'

const noteTones: Record<StatNoteTone, string> = {
  neutral: 'text-ink-3',
  success: 'text-success',
  warning: 'text-warning',
  danger: 'text-danger',
}

interface StatCardProps {
  label: string
  value: ReactNode
  note?: ReactNode
  noteTone?: StatNoteTone
  className?: string
}

/** One headline number in a summary row. */
export function StatCard({ label, value, note, noteTone = 'neutral', className }: StatCardProps) {
  return (
    <div className={cn('flex flex-col gap-1.5 rounded-lg border border-line bg-surface p-5', className)}>
      <dt className="text-[13px] font-medium text-ink-3">{label}</dt>
      <dd className="font-display text-[30px] leading-tight font-bold tracking-[-0.02em] text-ink tabular-nums">{value}</dd>
      {note && <dd className={cn('text-[13px] font-medium', noteTones[noteTone])}>{note}</dd>}
    </div>
  )
}

/** Responsive row of StatCards. */
export function StatGrid({ children, className, label }: { children: ReactNode; className?: string; label: string }) {
  return (
    <dl aria-label={label} className={cn('grid grid-cols-2 gap-3 sm:gap-4 lg:grid-cols-4', className)}>
      {children}
    </dl>
  )
}
