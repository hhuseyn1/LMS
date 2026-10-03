import type { ReactNode } from 'react'
import { cn } from '@/lib/cn'

/** Row of filters above a list. Children size themselves; the row wraps on narrow screens. */
export function Toolbar({ children, className }: { children: ReactNode; className?: string }) {
  return (
    <div role="search" className={cn('flex flex-col gap-2 border-b border-line px-4 py-3 sm:flex-row sm:flex-wrap sm:items-center', className)}>
      {children}
    </div>
  )
}
