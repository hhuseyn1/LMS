
import { intlLocale, t } from '@/i18n'
/**
 * Date helpers. The API stores instants in UTC and the academy runs on Baku
 * time (UTC+4), so instants are always displayed in that zone. Lesson dates and
 * times (DateOnly / TimeSpan) are already local and never converted.
 */
export const APP_TIME_ZONE = 'Asia/Baku'

const DATE_ONLY = /^\d{4}-\d{2}-\d{2}$/

const AZ = {
  monthLong: ['yanvar', 'fevral', 'mart', 'aprel', 'may', 'iyun', 'iyul', 'avqust', 'sentyabr', 'oktyabr', 'noyabr', 'dekabr'],
  monthShort: ['yan', 'fev', 'mar', 'apr', 'may', 'iyn', 'iyl', 'avq', 'sen', 'okt', 'noy', 'dek'],
  weekdayLong: ['bazar', 'bazar ertəsi', 'çərşənbə axşamı', 'çərşənbə', 'cümə axşamı', 'cümə', 'şənbə'],
  weekdayShort: ['B.', 'B.e.', 'Ç.a.', 'Ç.', 'C.a.', 'C.', 'Ş.'],
}

interface Formatter {
  format(date: Date): string
}

/**
 * Browsers often ship without Azerbaijani locale data, so month and weekday
 * names for `az` come from the tables above. Other languages use Intl.
 */
function makeFormat(options: Intl.DateTimeFormatOptions): Formatter {
  if (intlLocale !== 'az') return new Intl.DateTimeFormat(intlLocale, options)

  const zone = new Intl.DateTimeFormat('en-GB', {
    timeZone: options.timeZone,
    year: 'numeric',
    month: 'numeric',
    day: 'numeric',
    hour: 'numeric',
    minute: 'numeric',
    hourCycle: 'h23',
  })
  return {
    format(date) {
      const p = Object.fromEntries(zone.formatToParts(date).map((part) => [part.type, part.value]))
      const [y, m, d] = [Number(p.year), Number(p.month) - 1, Number(p.day)]
      const weekday = new Date(Date.UTC(y, m, d)).getUTCDay()
      const day: string[] = []
      if (options.day) day.push(String(d))
      if (options.month) day.push((options.month === 'long' ? AZ.monthLong : AZ.monthShort)[m])
      if (options.year) day.push(String(y))
      let text = day.join(' ')
      if (options.weekday) {
        const name = (options.weekday === 'long' ? AZ.weekdayLong : AZ.weekdayShort)[weekday]
        text = text ? `${name}, ${text}` : name
      }
      if (options.hour) {
        const time = `${String(p.hour).padStart(2, '0')}:${String(p.minute).padStart(2, '0')}`
        text = text ? `${text} ${time}` : time
      }
      return text
    },
  }
}

const dateFormat = makeFormat({
  day: 'numeric',
  month: 'short',
  year: 'numeric',
  timeZone: APP_TIME_ZONE,
})
const dateTimeFormat = makeFormat({
  day: 'numeric',
  month: 'short',
  year: 'numeric',
  hour: '2-digit',
  minute: '2-digit',
  hour12: false,
  timeZone: APP_TIME_ZONE,
})
const timeFormat = makeFormat({
  hour: '2-digit',
  minute: '2-digit',
  hour12: false,
  timeZone: APP_TIME_ZONE,
})
const partsFormat = new Intl.DateTimeFormat('en-CA', {
  year: 'numeric',
  month: '2-digit',
  day: '2-digit',
  timeZone: APP_TIME_ZONE,
})
const utcDateFormat = makeFormat({
  day: 'numeric',
  month: 'short',
  year: 'numeric',
  timeZone: 'UTC',
})
const utcLongFormat = makeFormat({
  weekday: 'long',
  day: 'numeric',
  month: 'long',
  year: 'numeric',
  timeZone: 'UTC',
})
const utcMonthFormat = makeFormat({ month: 'long', year: 'numeric', timeZone: 'UTC' })
const utcWeekdayShort = makeFormat({ weekday: 'short', timeZone: 'UTC' })
const utcDayMonth = makeFormat({ day: 'numeric', month: 'short', timeZone: 'UTC' })

const weekdayLong = makeFormat({ weekday: 'long', timeZone: 'UTC' })
/** Weekday names indexed like .NET's DayOfWeek (0 = Sunday). */
export const WEEKDAYS: string[] = Array.from({ length: 7 }, (_, day) => weekdayLong.format(new Date(Date.UTC(2024, 0, 7 + day))))
const weekdayShort = makeFormat({ weekday: 'short', timeZone: 'UTC' })
/** Short weekday names, Monday first. */
export const WEEKDAYS_SHORT_MON_FIRST: string[] = Array.from({ length: 7 }, (_, i) => weekdayShort.format(new Date(Date.UTC(2024, 0, 8 + i))))
const monthShort = makeFormat({ month: 'short', timeZone: 'UTC' })
/** Short month names, January first. */
export const MONTHS_SHORT: string[] = Array.from({ length: 12 }, (_, i) => monthShort.format(new Date(Date.UTC(2024, i, 1))))

/** Parses an API timestamp. Values without a zone designator are UTC. */
export function parseInstant(value: string | Date): Date {
  if (value instanceof Date) return value
  const hasZone = /[zZ]$|[+-]\d{2}:?\d{2}$/.test(value)
  return new Date(hasZone ? value : `${value}Z`)
}

function utcFromDateOnly(value: string): Date {
  const [y, m, d] = value.split('-').map(Number)
  return new Date(Date.UTC(y, m - 1, d))
}

export function toDateOnly(date: Date): string {
  return date.toISOString().slice(0, 10)
}

/** Today's calendar date in Baku as yyyy-MM-dd. */
export function today(): string {
  return partsFormat.format(new Date())
}

/** Calendar date (yyyy-MM-dd) of an instant, in Baku. */
export function dateOf(value: string | Date): string {
  return partsFormat.format(parseInstant(value))
}

export function addDays(value: string, days: number): string {
  const date = utcFromDateOnly(value)
  date.setUTCDate(date.getUTCDate() + days)
  return toDateOnly(date)
}

export function addMonths(value: string, months: number): string {
  const date = utcFromDateOnly(value)
  date.setUTCDate(1)
  date.setUTCMonth(date.getUTCMonth() + months)
  return toDateOnly(date)
}

export function startOfMonth(value: string): string {
  return `${value.slice(0, 7)}-01`
}

export function endOfMonth(value: string): string {
  return addDays(addMonths(startOfMonth(value), 1), -1)
}

export function dayOfWeek(value: string): number {
  return utcFromDateOnly(value).getUTCDay()
}

export function formatDate(value: string | null | undefined): string {
  if (!value) return '—'
  if (DATE_ONLY.test(value)) return utcDateFormat.format(utcFromDateOnly(value))
  return dateFormat.format(parseInstant(value))
}

export function formatDateTime(value: string | null | undefined): string {
  if (!value) return '—'
  return dateTimeFormat.format(parseInstant(value)).replace(',', '')
}

export function formatLongDate(value: string): string {
  return utcLongFormat.format(utcFromDateOnly(value))
}

export function formatMonth(value: string): string {
  return utcMonthFormat.format(utcFromDateOnly(value))
}

export function formatWeekday(value: string): string {
  return utcWeekdayShort.format(utcFromDateOnly(value))
}

export function formatDayMonth(value: string): string {
  return utcDayMonth.format(utcFromDateOnly(value))
}

export function formatInstantTime(value: string): string {
  return timeFormat.format(parseInstant(value))
}

/** "09:00:00" → "09:00" */
export function formatTime(span: string | null | undefined): string {
  return span ? span.slice(0, 5) : '—'
}

function spanMinutes(span: string): number {
  const [h, m] = span.split(':').map(Number)
  return h * 60 + m
}

export function addSpan(start: string, duration: string): string {
  const total = (spanMinutes(start) + spanMinutes(duration)) % (24 * 60)
  return `${String(Math.floor(total / 60)).padStart(2, '0')}:${String(total % 60).padStart(2, '0')}`
}

export function formatTimeRange(start: string, duration: string): string {
  return `${formatTime(start)} – ${addSpan(start, duration)}`
}

export function formatDuration(span: string): string {
  const minutes = spanMinutes(span)
  const h = Math.floor(minutes / 60)
  const m = minutes % 60
  if (h && m) return `${h}h ${m}m`
  return h ? `${h}h` : `${m}m`
}

/** Parses "HH:mm" from a form field into the API's TimeSpan string, or null if invalid. */
export function parseTimeInput(value: string): string | null {
  const match = /^(\d{1,2}):(\d{2})$/.exec(value.trim())
  if (!match) return null
  const [h, m] = [Number(match[1]), Number(match[2])]
  if (h > 23 || m > 59) return null
  return `${String(h).padStart(2, '0')}:${match[2]}:00`
}

export interface Countdown {
  label: string
  tone: 'overdue' | 'soon' | 'later'
}

/** Describes how far away a deadline is, relative to now. */
export function describeDeadline(deadline: string): Countdown {
  const ms = parseInstant(deadline).getTime() - Date.now()
  const day = 24 * 60 * 60 * 1000
  const days = Math.ceil(ms / day)
  if (ms < 0) {
    const late = Math.max(1, Math.floor(-ms / day))
    return { label: late === 1 && -ms < day ? t('Passed today') : t('Passed {{count}} d ago', { count: late }), tone: 'overdue' }
  }
  if (days <= 1) return { label: t('Due today'), tone: 'soon' }
  if (days <= 3) return { label: t('Due in {{count}} days', { count: days }), tone: 'soon' }
  return { label: t('Due in {{count}} days', { count: days }), tone: 'later' }
}

/** A deadline stored as an instant → the Baku calendar date a teacher picked. */
export function deadlineToInput(deadline: string): string {
  return dateOf(deadline)
}

/** Form date → the value the API expects for deadlines. */
export function inputToDeadline(date: string): string {
  return `${date}T00:00:00`
}
