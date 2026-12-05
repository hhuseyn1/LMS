import { useEffect, useId, useRef, type FormHTMLAttributes, type ReactNode } from 'react'
import { X } from 'lucide-react'
import { cn } from '@/lib/cn'
import { IconButton } from './Button'
import { t } from '@/i18n'

let lockCount = 0

function lockScroll() {
  lockCount += 1
  document.documentElement.style.overflow = 'hidden'
}

function unlockScroll() {
  lockCount = Math.max(0, lockCount - 1)
  if (lockCount === 0) document.documentElement.style.overflow = ''
}

const widths = {
  sm: 'sm:max-w-sm',
  md: 'sm:max-w-lg',
  lg: 'sm:max-w-2xl',
  xl: 'sm:max-w-4xl',
} as const

interface DialogProps {
  open: boolean
  onClose: () => void
  title: string
  description?: string
  size?: keyof typeof widths
  /** Set to false while a request is in flight so the dialog can't be dismissed. */
  dismissible?: boolean
  children: ReactNode
}

/**
 * Modal built on the native <dialog>: focus trap, Escape handling and inert
 * background come from the browser. On phones it presents as a bottom sheet.
 */
export function Dialog({ open, onClose, title, description, size = 'md', dismissible = true, children }: DialogProps) {
  const ref = useRef<HTMLDialogElement>(null)
  const titleId = useId()
  const descriptionId = useId()

  useEffect(() => {
    const dialog = ref.current
    if (!open || !dialog) return
    if (!dialog.open) dialog.showModal()
    lockScroll()
    return () => {
      unlockScroll()
      if (dialog.open) dialog.close()
    }
  }, [open])

  function handleClose() {
    // Fires for Escape, the close button and backdrop clicks; programmatic
    // closes happen after `open` is already false and are ignored.
    if (open) onClose()
  }

  return (
    <dialog
      ref={ref}
      aria-labelledby={titleId}
      aria-describedby={description ? descriptionId : undefined}
      className={cn('dialog-sheet w-full sm:w-[calc(100%-2rem)]', widths[size])}
      onClose={handleClose}
      onCancel={(event) => {
        if (!dismissible) event.preventDefault()
      }}
      onMouseDown={(event) => {
        if (dismissible && event.target === event.currentTarget) event.currentTarget.close()
      }}
    >
      {open && (
        <div className="dialog-panel flex max-h-[92dvh] flex-col overflow-hidden rounded-t-xl bg-surface shadow-dialog sm:max-h-[86dvh] sm:rounded-xl">
          <header className="flex items-start justify-between gap-4 border-b border-line px-5 py-4">
            <div className="min-w-0">
              <h2 id={titleId} className="text-base font-semibold text-ink">
                {title}
              </h2>
              {description && (
                <p id={descriptionId} className="mt-1 text-[13px] text-ink-3">
                  {description}
                </p>
              )}
            </div>
            <IconButton label={t('Close')} size="sm" onClick={() => ref.current?.close()} disabled={!dismissible} className="-mt-1 -mr-2">
              <X className="size-4" />
            </IconButton>
          </header>
          {children}
        </div>
      )}
    </dialog>
  )
}

export function DialogBody({ className, children }: { className?: string; children: ReactNode }) {
  return <div className={cn('min-h-0 flex-1 overflow-y-auto px-5 py-4', className)}>{children}</div>
}

export function DialogFooter({ children }: { children: ReactNode }) {
  return (
    <footer className="flex flex-col-reverse gap-2 border-t border-line bg-canvas/60 px-5 py-3 sm:flex-row sm:justify-end">
      {children}
    </footer>
  )
}

/** A <form> that lays out DialogBody + DialogFooter correctly inside the panel. */
export function DialogForm({ className, ...props }: FormHTMLAttributes<HTMLFormElement>) {
  return <form noValidate className={cn('flex min-h-0 flex-1 flex-col', className)} {...props} />
}
