import type { ReactNode } from 'react'
import { CalendarX2 } from 'lucide-react'
import { Badge } from '@/components/ui/Badge'
import { EmptyState } from '@/components/ui/EmptyState'
import { cn } from '@/lib/cn'
import { formatDayMonth, formatTimeRange, formatWeekday, today } from '@/lib/dates'
import type { Lesson } from '@/types/models'
import { t } from '@/i18n'

interface LessonAgendaProps {
  lessons: Lesson[]
  /** Title and secondary line for one lesson, plus any extra badge. */
  describe: (lesson: Lesson) => { title: string; subtitle?: string; badge?: ReactNode }
  emptyTitle?: string
  emptyDescription?: string
  onSelect?: (lesson: Lesson) => void
}

/** Lessons grouped by day: the schedule view that reads well at any width. */
export function LessonAgenda({ lessons, describe, emptyTitle = t('No lessons in this period'), emptyDescription, onSelect }: LessonAgendaProps) {
  if (lessons.length === 0) {
    return <EmptyState icon={CalendarX2} title={emptyTitle} description={emptyDescription} />
  }

  const byDate = new Map<string, Lesson[]>()
  for (const lesson of [...lessons].sort((a, b) => `${a.date}${a.startTime}`.localeCompare(`${b.date}${b.startTime}`))) {
    byDate.set(lesson.date, [...(byDate.get(lesson.date) ?? []), lesson])
  }
  const now = today()

  return (
    <div className="divide-y divide-line">
      {[...byDate.entries()].map(([date, items]) => (
        <section key={date} aria-label={`${formatWeekday(date)}, ${formatDayMonth(date)}`} className="grid gap-x-6 gap-y-2 px-4 py-4 sm:grid-cols-[8rem_minmax(0,1fr)] sm:px-5">
          <h3 className="flex items-baseline gap-2 sm:block">
            <span className={cn('text-sm font-semibold', date === now ? 'text-brand-700' : 'text-ink')}>{formatWeekday(date)}</span>
            <span className="text-[13px] text-ink-3 sm:block">{formatDayMonth(date)}</span>
            {date === now && <Badge tone="brand" className="sm:mt-1">{t('Today')}</Badge>}
          </h3>
          <ul className="space-y-2">
            {items.map((lesson) => {
              const info = describe(lesson)
              const content = (
                <>
                  <span className="w-28 shrink-0 text-[13px] font-medium text-ink tabular-nums">{formatTimeRange(lesson.startTime, lesson.duration)}</span>
                  <span className="min-w-0 flex-1">
                    <span className={cn('block truncate text-sm text-ink', lesson.isCancelled && 'text-ink-3 line-through')}>{info.title}</span>
                    {info.subtitle && <span className="block truncate text-xs text-ink-3">{info.subtitle}</span>}
                  </span>
                  <span className="flex shrink-0 items-center gap-1.5">
                    {info.badge}
                    {lesson.isCancelled && <Badge tone="danger" dot>{t('Cancelled')}</Badge>}
                  </span>
                </>
              )
              return (
                <li key={lesson.id}>
                  {onSelect ? (
                    <button type="button" onClick={() => onSelect(lesson)} className="flex w-full items-center gap-3 rounded-md border border-line px-3 py-2.5 text-left hover:bg-canvas/70">
                      {content}
                    </button>
                  ) : (
                    <div className="flex items-center gap-3 rounded-md border border-line px-3 py-2.5">{content}</div>
                  )}
                </li>
              )
            })}
          </ul>
        </section>
      ))}
    </div>
  )
}
