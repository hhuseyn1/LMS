import { useId, useRef, type KeyboardEvent, type ReactNode } from 'react'
import { cn } from '@/lib/cn'

export interface TabItem {
  id: string
  label: string
  /** Small count shown beside the label. */
  count?: number
}

interface TabsProps {
  tabs: TabItem[]
  active: string
  onChange: (id: string) => void
  label: string
  children: ReactNode
  className?: string
}

/** Accessible tab list; the panel below is the single visible `children`. */
export function Tabs({ tabs, active, onChange, label, children, className }: TabsProps) {
  const base = useId()
  const refs = useRef<Record<string, HTMLButtonElement | null>>({})

  function onKeyDown(event: KeyboardEvent, index: number) {
    let next = index
    if (event.key === 'ArrowRight') next = (index + 1) % tabs.length
    else if (event.key === 'ArrowLeft') next = (index - 1 + tabs.length) % tabs.length
    else if (event.key === 'Home') next = 0
    else if (event.key === 'End') next = tabs.length - 1
    else return
    event.preventDefault()
    onChange(tabs[next].id)
    refs.current[tabs[next].id]?.focus()
  }

  return (
    <div className={className}>
      <div className="-mx-4 overflow-x-auto px-4 sm:mx-0 sm:px-0 scrollbar-thin">
        <div role="tablist" aria-label={label} className="flex min-w-max gap-1 border-b border-line">
          {tabs.map((tab, index) => {
            const selected = tab.id === active
            return (
              <button
                key={tab.id}
                ref={(node) => {
                  refs.current[tab.id] = node
                }}
                role="tab"
                id={`${base}-tab-${tab.id}`}
                aria-selected={selected}
                aria-controls={`${base}-panel`}
                tabIndex={selected ? 0 : -1}
                onClick={() => onChange(tab.id)}
                onKeyDown={(event) => onKeyDown(event, index)}
                className={cn(
                  '-mb-px inline-flex h-11 items-center gap-2 border-b-2 px-3.5 text-sm font-medium whitespace-nowrap transition-colors sm:h-10',
                  selected
                    ? 'border-brand-600 text-brand-700'
                    : 'border-transparent text-ink-3 hover:border-line-strong hover:text-ink',
                )}
              >
                {tab.label}
                {tab.count !== undefined && (
                  <span className="rounded-full bg-sunken px-1.5 text-xs font-semibold text-ink-2">{tab.count}</span>
                )}
              </button>
            )
          })}
        </div>
      </div>
      <div role="tabpanel" id={`${base}-panel`} aria-labelledby={`${base}-tab-${active}`} tabIndex={0} className="pt-5 outline-offset-4">
        {children}
      </div>
    </div>
  )
}
