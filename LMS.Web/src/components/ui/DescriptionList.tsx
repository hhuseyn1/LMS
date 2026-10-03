import type { ReactNode } from 'react'
import { cn } from '@/lib/cn'

interface DescriptionListProps {
  items: { label: string; value: ReactNode }[]
  columns?: 1 | 2 | 3
  className?: string
}

const grid = { 1: '', 2: 'sm:grid-cols-2', 3: 'sm:grid-cols-2 lg:grid-cols-3' } as const

export function DescriptionList({ items, columns = 2, className }: DescriptionListProps) {
  return (
    <dl className={cn('grid gap-x-8 gap-y-4', grid[columns], className)}>
      {items.map((item) => (
        <div key={item.label} className="min-w-0">
          <dt className="text-xs font-medium text-ink-3">{item.label}</dt>
          <dd className="mt-0.5 text-sm break-words text-ink">{item.value || <span className="text-ink-4">—</span>}</dd>
        </div>
      ))}
    </dl>
  )
}
