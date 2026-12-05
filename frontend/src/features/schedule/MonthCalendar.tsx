import { cn } from '@/lib/cn'
import { WEEKDAYS_SHORT_MON_FIRST, addDays, dayOfWeek, endOfMonth, formatTime, startOfMonth, today } from '@/lib/dates'
import type { Lesson } from '@/types/models'
import { t } from '@/i18n'

const HEADERS = WEEKDAYS_SHORT_MON_FIRST

/** Dates of every cell in the Monday-first grid covering the month. */
function gridDays(month: string): string[] {
  const first = startOfMonth(month)
  const lead = (dayOfWeek(first) + 6) % 7
  const last = endOfMonth(month)
  const trail = 6 - ((dayOfWeek(last) + 6) % 7)
  const days: string[] = []
  for (let day = addDays(first, -lead); day <= addDays(last, trail); day = addDays(day, 1)) days.push(day)
  return days
}

interface MonthCalendarProps {
  /** Any date inside the month to show. */
  month: string
  lessons: Lesson[]
  onSelectDay: (date: string, lessons: Lesson[]) => void
  /** Short label for a lesson chip. */
  label: (lesson: Lesson) => string
}

const MAX_CHIPS = 3

export function MonthCalendar({ month, lessons, onSelectDay, label }: MonthCalendarProps) {
  const byDate = new Map<string, Lesson[]>()
  for (const lesson of lessons) byDate.set(lesson.date, [...(byDate.get(lesson.date) ?? []), lesson])
  const now = today()
  const currentMonth = startOfMonth(month).slice(0, 7)

  return (
    <div role="group" aria-label={t('Month calendar')} className="overflow-hidden rounded-lg border border-line bg-surface">
      <div className="grid grid-cols-7 border-b border-line bg-canvas/70">
        {HEADERS.map((header) => (
          <div key={header} aria-hidden="true" className="px-2 py-2 text-center text-xs font-semibold tracking-wide text-ink-3 uppercase">
            {header}
          </div>
        ))}
      </div>
      <div className="grid grid-cols-7">
        {gridDays(month).map((date) => {
          const items = (byDate.get(date) ?? []).sort((a, b) => a.startTime.localeCompare(b.startTime))
          const inMonth = date.slice(0, 7) === currentMonth
          const isToday = date === now
          const hasLessons = items.length > 0
          return (
            <div
              key={date}
              className={cn('min-h-24 border-r border-b border-line p-1.5 [&:nth-child(7n)]:border-r-0', !inMonth && 'bg-canvas/60')}
            >
              <button
                type="button"
                disabled={!hasLessons}
                onClick={() => onSelectDay(date, items)}
                aria-label={`${date}${hasLessons ? `, ${items.length} ${items.length === 1 ? 'lesson' : 'lessons'}` : ', no lessons'}`}
                className={cn('group block w-full rounded-sm text-left', hasLessons && 'cursor-pointer hover:bg-brand-50')}
              >
                <span
                  className={cn(
                    'mb-1 inline-flex size-6 items-center justify-center rounded-full text-xs font-medium',
                    isToday ? 'bg-brand-600 text-white' : inMonth ? 'text-ink-2' : 'text-ink-4',
                  )}
                >
                  {Number(date.slice(8))}
                </span>
                <span className="block space-y-0.5">
                  {items.slice(0, MAX_CHIPS).map((lesson) => (
                    <span
                      key={lesson.id}
                      className={cn(
                        'block truncate rounded-xs px-1.5 py-0.5 text-[11px] leading-tight',
                        lesson.isCancelled ? 'bg-danger-soft text-danger line-through' : 'bg-brand-50 text-brand-800',
                      )}
                    >
                      <span className="font-semibold tabular-nums">{formatTime(lesson.startTime)}</span> {label(lesson)}
                    </span>
                  ))}
                  {items.length > MAX_CHIPS && <span className="block px-1.5 text-[11px] font-medium text-ink-3">{t('+{{count}} more', { count: items.length - MAX_CHIPS })}</span>}
                </span>
              </button>
            </div>
          )
        })}
      </div>
    </div>
  )
}
