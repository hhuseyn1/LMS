import { useId } from 'react'
import { cn } from '@/lib/cn'
import { useFieldProps } from './Field'
import { t } from '@/i18n'

const OPERATORS = ['10', '50', '55', '60', '70', '77', '99']

function split(value: string | null | undefined): { code: string; digits: string } {
  let digits = (value ?? '').replace(/\D/g, '')
  if (digits.startsWith('994')) digits = digits.slice(3)
  let code = '50'
  if (digits.length >= 2 && OPERATORS.includes(digits.slice(0, 2))) {
    code = digits.slice(0, 2)
    digits = digits.slice(2)
  }
  return { code, digits: digits.slice(0, 7) }
}

function format(digits: string): string {
  if (digits.length <= 3) return digits
  if (digits.length <= 5) return `${digits.slice(0, 3)}-${digits.slice(3)}`
  return `${digits.slice(0, 3)}-${digits.slice(3, 5)}-${digits.slice(5)}`
}

interface PhoneInputProps {
  /** Full value in the API's format, e.g. "+994501234-56-7", or empty. */
  value: string | null | undefined
  onChange: (value: string | null) => void
  disabled?: boolean
}

/** Azerbaijani mobile number: fixed +994 prefix, operator code and a masked 7-digit field. */
export function PhoneInput({ value, onChange, disabled }: PhoneInputProps) {
  const field = useFieldProps()
  const codeId = useId()
  const { code, digits } = split(value)

  function emit(nextCode: string, nextDigits: string) {
    onChange(nextDigits ? `+994${nextCode}${format(nextDigits)}` : null)
  }

  const box =
    'h-11 border border-line-strong bg-surface text-base text-ink transition-colors sm:h-9 sm:text-sm disabled:bg-sunken disabled:text-ink-3 focus:border-brand-500 focus:z-10 focus:outline-2 focus:outline-brand-500/30'

  return (
    <div className="flex">
      <span className="flex items-center rounded-l-md border border-r-0 border-line-strong bg-sunken px-3 text-sm text-ink-2">
        +994
      </span>
      <select
        id={codeId}
        aria-label={t('Operator code')}
        disabled={disabled}
        value={code}
        onChange={(event) => emit(event.target.value, digits)}
        className={cn(box, 'w-[4.25rem] shrink-0 px-2')}
      >
        {OPERATORS.map((operator) => (
          <option key={operator} value={operator}>
            {operator}
          </option>
        ))}
      </select>
      <input
        {...field}
        type="tel"
        inputMode="numeric"
        autoComplete="tel-national"
        maxLength={9}
        placeholder="123-45-67"
        disabled={disabled}
        value={format(digits)}
        onChange={(event) => emit(code, event.target.value.replace(/\D/g, '').slice(0, 7))}
        className={cn(box, 'min-w-0 flex-1 rounded-r-md border-l-0 px-3 placeholder:text-ink-4 aria-[invalid=true]:border-danger')}
      />
    </div>
  )
}
