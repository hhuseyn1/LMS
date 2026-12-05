import { useEffect, useId, useRef, useState, type ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { cn } from '@/lib/cn'

export interface MenuItem {
  label: string
  icon?: ReactNode
  onSelect?: () => void
  href?: string
  tone?: 'default' | 'danger'
  disabled?: boolean
}

interface MenuProps {
  /** Receives props to spread on the trigger button. */
  trigger: (props: {
    ref: React.RefObject<HTMLButtonElement | null>
    onClick: () => void
    'aria-haspopup': 'menu'
    'aria-expanded': boolean
    'aria-controls': string
  }) => ReactNode
  items: MenuItem[]
  align?: 'start' | 'end'
  /** Open upwards (for menus anchored to the bottom of the screen). */
  placement?: 'bottom' | 'top'
  className?: string
}

export function Menu({ trigger, items, align = 'end', placement = 'bottom', className }: MenuProps) {
  const [open, setOpen] = useState(false)
  const id = useId()
  const root = useRef<HTMLDivElement>(null)
  const triggerRef = useRef<HTMLButtonElement>(null)
  const itemRefs = useRef<(HTMLElement | null)[]>([])

  useEffect(() => {
    if (!open) return
    const enabled = itemRefs.current.find((node) => node && !node.hasAttribute('aria-disabled'))
    enabled?.focus()

    function onPointerDown(event: PointerEvent) {
      if (!root.current?.contains(event.target as Node)) setOpen(false)
    }
    document.addEventListener('pointerdown', onPointerDown)
    return () => document.removeEventListener('pointerdown', onPointerDown)
  }, [open])

  function close(returnFocus = true) {
    setOpen(false)
    if (returnFocus) triggerRef.current?.focus()
  }

  function onKeyDown(event: React.KeyboardEvent) {
    const nodes = itemRefs.current.filter((node): node is HTMLElement => !!node && !node.hasAttribute('aria-disabled'))
    const index = nodes.indexOf(document.activeElement as HTMLElement)
    if (event.key === 'Escape') {
      event.preventDefault()
      close()
    } else if (event.key === 'ArrowDown') {
      event.preventDefault()
      nodes[(index + 1) % nodes.length]?.focus()
    } else if (event.key === 'ArrowUp') {
      event.preventDefault()
      nodes[(index - 1 + nodes.length) % nodes.length]?.focus()
    } else if (event.key === 'Tab') {
      setOpen(false)
    }
  }

  const itemClass = (item: MenuItem) =>
    cn(
      'flex w-full items-center gap-2.5 rounded-sm px-2.5 py-2 text-left text-[13px] outline-none',
      item.disabled
        ? 'cursor-not-allowed text-ink-4'
        : item.tone === 'danger'
          ? 'text-danger hover:bg-danger-soft focus:bg-danger-soft'
          : 'text-ink hover:bg-sunken focus:bg-sunken',
    )

  return (
    <div ref={root} className={cn('relative inline-block', className)}>
      {trigger({
        ref: triggerRef,
        onClick: () => setOpen((value) => !value),
        'aria-haspopup': 'menu',
        'aria-expanded': open,
        'aria-controls': id,
      })}
      {open && (
        <div
          id={id}
          role="menu"
          onKeyDown={onKeyDown}
          className={cn(
            'absolute z-40 min-w-48 animate-pop-in rounded-lg bg-surface p-1 shadow-pop',
            align === 'end' ? 'right-0' : 'left-0',
            placement === 'bottom' ? 'top-full mt-1.5' : 'bottom-full mb-1.5',
          )}
        >
          {items.map((item, index) =>
            item.href && !item.disabled ? (
              <Link
                key={item.label}
                ref={(node) => {
                  itemRefs.current[index] = node
                }}
                to={item.href}
                role="menuitem"
                className={itemClass(item)}
                onClick={() => close(false)}
              >
                {item.icon}
                {item.label}
              </Link>
            ) : (
              <button
                key={item.label}
                ref={(node) => {
                  itemRefs.current[index] = node
                }}
                type="button"
                role="menuitem"
                aria-disabled={item.disabled || undefined}
                className={itemClass(item)}
                onClick={() => {
                  if (item.disabled) return
                  close(false)
                  item.onSelect?.()
                }}
              >
                {item.icon}
                {item.label}
              </button>
            ),
          )}
        </div>
      )}
    </div>
  )
}
