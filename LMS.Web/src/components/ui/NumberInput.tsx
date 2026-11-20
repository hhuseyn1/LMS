import { forwardRef, type InputEvent, type InputHTMLAttributes } from 'react'
import { Input } from './controls'

interface NumberInputProps extends Omit<InputHTMLAttributes<HTMLInputElement>, 'type' | 'inputMode'> {
  /** Decimal places allowed; 0 (the default) means whole numbers only. */
  decimals?: number
  allowNegative?: boolean
}

/**
 * A text input for numbers. Unlike `type="number"`, the browser never turns what was
 * typed into an empty value (Firefox does that for "abc"), so validation always sees
 * the real text. Characters that can't be part of a number are ignored as you type;
 * pair it with `numberRule` from `@/lib/validation` for the actual checks.
 */
export const NumberInput = forwardRef<HTMLInputElement, NumberInputProps>(function NumberInput(
  { decimals = 0, allowNegative = false, onBeforeInput, ...props },
  ref,
) {
  const allowed = new RegExp(`^[0-9${decimals > 0 ? '.,' : ''}${allowNegative ? '\\-' : ''}]*$`)

  function handleBeforeInput(event: InputEvent<HTMLInputElement>) {
    if (event.data && !allowed.test(event.data)) event.preventDefault()
    onBeforeInput?.(event)
  }

  return (
    <Input
      ref={ref}
      type="text"
      inputMode={decimals > 0 ? 'decimal' : 'numeric'}
      autoComplete="off"
      onBeforeInput={handleBeforeInput}
      {...props}
    />
  )
})
