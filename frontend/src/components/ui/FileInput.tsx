import { useRef, useState } from 'react'
import { FileText, Upload, X } from 'lucide-react'
import { cn } from '@/lib/cn'
import { ATTACHMENT_ACCEPT, LIMITS } from '@/lib/config'
import { formatBytes } from '@/lib/format'
import { Button } from './Button'
import { useFieldProps } from './Field'
import { t } from '@/i18n'

interface FileInputProps {
  file: File | null | undefined
  onChange: (file: File | null) => void
  accept?: string
  maxBytes?: number
  disabled?: boolean
  /** Shown when no file is chosen yet. */
  placeholder?: string
}

/** File picker that validates type and size before handing the file back. */
export function FileInput({
  file,
  onChange,
  accept = ATTACHMENT_ACCEPT,
  maxBytes = LIMITS.maxAttachmentBytes,
  disabled,
  placeholder = t('No file selected'),
}: FileInputProps) {
  const field = useFieldProps()
  const input = useRef<HTMLInputElement>(null)
  const [problem, setProblem] = useState<string | null>(null)

  function pick(selected: File | undefined) {
    if (!selected) return
    const allowed = accept.split(',').map((ext) => ext.trim().toLowerCase())
    const extension = `.${selected.name.split('.').pop()?.toLowerCase() ?? ''}`
    if (!allowed.includes(extension)) {
      setProblem(t('This file type is not allowed. Accepted: {{value}}.', { value: allowed.join(', ') }))
    } else if (selected.size > maxBytes) {
      setProblem(t('The file is too large. The limit is {{value}}.', { value: formatBytes(maxBytes) }))
    } else {
      setProblem(null)
      onChange(selected)
    }
    if (input.current) input.current.value = ''
  }

  return (
    <div>
      <div
        className={cn(
          'flex items-center gap-3 rounded-md border border-dashed border-line-strong bg-canvas/60 px-3 py-2.5',
          disabled && 'opacity-60',
        )}
      >
        <input
          {...field}
          ref={input}
          type="file"
          accept={accept}
          disabled={disabled}
          className="sr-only"
          onChange={(event) => pick(event.target.files?.[0])}
        />
        {file ? (
          <>
            <FileText className="size-5 shrink-0 text-brand-600" aria-hidden="true" />
            <div className="min-w-0 flex-1">
              <p className="truncate text-sm font-medium text-ink">{file.name}</p>
              <p className="text-xs text-ink-3">{formatBytes(file.size)}</p>
            </div>
            <Button size="sm" variant="ghost" disabled={disabled} onClick={() => input.current?.click()}>
              {t('Replace')}
            </Button>
            <button
              type="button"
              aria-label={t('Remove file')}
              disabled={disabled}
              onClick={() => onChange(null)}
              className="flex size-9 items-center justify-center rounded-md text-ink-3 hover:bg-sunken hover:text-ink sm:size-8"
            >
              <X className="size-4" />
            </button>
          </>
        ) : (
          <>
            <Upload className="size-5 shrink-0 text-ink-3" aria-hidden="true" />
            <p className="min-w-0 flex-1 truncate text-sm text-ink-3">{placeholder}</p>
            <Button size="sm" disabled={disabled} onClick={() => input.current?.click()}>
              {t('Choose file')}
            </Button>
          </>
        )}
      </div>
      <p className="mt-1.5 text-xs text-ink-3">{t('Up to')} {formatBytes(maxBytes)}.</p>
      {problem && (
        <p role="alert" className="mt-1 text-xs font-medium text-danger">
          {problem}
        </p>
      )}
    </div>
  )
}
