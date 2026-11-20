import { t } from '@/i18n'

/**
 * Length limits mirrored from the API (LMS.Application FieldLimits), which in turn
 * mirror the database columns. Inputs use them as maxLength so a value the server
 * would reject can't be typed in the first place.
 */
export const MAX_LENGTH = {
  personName: 50,
  email: 100,
  roomName: 100,
  catalogName: 200,
  marketItemName: 150,
  title: 200,
  newsDescription: 2000,
  description: 1000,
  shortText: 500,
  supportMessage: 2000,
  teacherNote: 1000,
  rejectionReason: 500,
} as const

export const MAX_MONEY = 1_000_000

/** Validates that a text field has something other than whitespace in it. */
export function requiredText(message: string) {
  return (value: string | null | undefined) => (value ?? '').trim().length > 0 || message
}

interface NumberRuleOptions {
  min?: number
  max?: number
  /** Decimal places allowed; 0 (the default) means whole numbers only. */
  decimals?: number
  required?: boolean
  /** Shown when a required field is empty. */
  requiredMessage?: string
  /** Shown when the number is outside min–max. */
  rangeMessage?: string
}

/**
 * Parses what the user typed. Returns null for an empty field and NaN for anything
 * that isn't a plain number (letters, "1e5", "1.2.3", a lone "-" and so on). Both
 * "." and "," are accepted as the decimal separator.
 */
export function parseNumber(raw: string | null | undefined, decimals = 0): number | null {
  const value = (raw ?? '').trim().replace(',', '.')
  if (value === '') return null
  const pattern = decimals > 0 ? new RegExp(`^-?\\d+(\\.\\d{1,${decimals}})?$`) : /^-?\d+$/
  return pattern.test(value) ? Number(value) : Number.NaN
}

/** A react-hook-form `validate` function for a numeric text field. */
export function numberRule({ min, max, decimals = 0, required = false, requiredMessage, rangeMessage }: NumberRuleOptions = {}) {
  return (raw: string | null | undefined): true | string => {
    const value = parseNumber(raw, decimals)
    if (value === null) return required ? (requiredMessage ?? t('Enter a number.')) : true
    if (Number.isNaN(value)) {
      if (decimals === 0) return t('Enter a whole number.')
      return t('Enter a number with up to {{decimals}} decimal places.', { decimals })
    }
    if ((min !== undefined && value < min) || (max !== undefined && value > max)) {
      if (rangeMessage) return rangeMessage
      if (min !== undefined && max !== undefined) return t('Enter a number from {{min}} to {{max}}.', { min, max })
      if (min !== undefined) return t('Enter {{min}} or more.', { min })
      return t('Enter {{max}} or less.', { max })
    }
    return true
  }
}
