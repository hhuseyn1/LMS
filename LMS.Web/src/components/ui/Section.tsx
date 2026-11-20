import type { ReactNode } from 'react'
import { cn } from '@/lib/cn'

interface SectionProps {
  title?: string
  description?: string
  actions?: ReactNode
  /** Remove body padding so tables and lists can run edge to edge. */
  flush?: boolean
  className?: string
  children: ReactNode
}

/** A bordered surface with an optional header. Used for the main blocks of a page. */
export function Section({ title, description, actions, flush, className, children }: SectionProps) {
  return (
    <section className={cn('rounded-lg border border-line bg-surface', className)}>
      {(title || actions) && (
        <div className="flex flex-wrap items-center justify-between gap-3 border-b border-sunken px-4 py-4 sm:px-5">
          <div className="min-w-0">
            {title && <h2 className="text-[17px] font-semibold text-ink">{title}</h2>}
            {description && <p className="mt-0.5 text-[13px] text-ink-3">{description}</p>}
          </div>
          {actions && <div className="flex flex-wrap items-center gap-2">{actions}</div>}
        </div>
      )}
      <div className={cn(!flush && 'p-4 sm:p-5')}>{children}</div>
    </section>
  )
}
