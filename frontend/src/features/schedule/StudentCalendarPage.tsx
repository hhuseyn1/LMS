import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { ChevronLeft, ChevronRight } from 'lucide-react'
import { lessonsApi } from '@/api/groups'
import { Badge } from '@/components/ui/Badge'
import { Button, IconButton } from '@/components/ui/Button'
import { Dialog, DialogBody, DialogFooter } from '@/components/ui/Dialog'
import { PageHeader } from '@/components/ui/PageHeader'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { TableSkeleton } from '@/components/ui/Skeleton'
import { useCurrentUser } from '@/features/auth/AuthProvider'
import { addMonths, endOfMonth, formatLongDate, formatMonth, formatTimeRange, startOfMonth, today } from '@/lib/dates'
import type { Lesson } from '@/types/models'
import { LessonAgenda } from './LessonAgenda'
import { MonthCalendar } from './MonthCalendar'
import { t } from '@/i18n'

const BACK_LIMIT = 3
const FORWARD_LIMIT = 6

export default function StudentCalendarPage() {
  const user = useCurrentUser()
  const [month, setMonth] = useState(startOfMonth(today()))
  const [selected, setSelected] = useState<{ date: string; lessons: Lesson[] } | null>(null)

  const earliest = addMonths(startOfMonth(today()), -BACK_LIMIT)
  const latest = addMonths(startOfMonth(today()), FORWARD_LIMIT)

  const query = useQuery({
    queryKey: ['lessons', 'student', user.id, month],
    queryFn: () => lessonsApi.forStudent(user.id, month, endOfMonth(month)),
  })

  return (
    <>
      <PageHeader title={t('Schedule')} description={t('Your lessons by month.')} />

      <div className="mb-4 flex items-center justify-between gap-3">
        <h2 className="text-base font-semibold text-ink">{formatMonth(month)}</h2>
        <div className="flex items-center gap-1.5">
          <Button size="sm" onClick={() => setMonth(startOfMonth(today()))} disabled={month === startOfMonth(today())}>
            {t('Today')}
          </Button>
          <IconButton label={t('Previous month')} variant="secondary" size="sm" disabled={month <= earliest} onClick={() => setMonth(addMonths(month, -1))}>
            <ChevronLeft className="size-4" />
          </IconButton>
          <IconButton label={t('Next month')} variant="secondary" size="sm" disabled={month >= latest} onClick={() => setMonth(addMonths(month, 1))}>
            <ChevronRight className="size-4" />
          </IconButton>
        </div>
      </div>

      <QueryBoundary query={query} loading={<div className="rounded-lg border border-line bg-surface"><TableSkeleton rows={5} columns={3} /></div>}>
        {(lessons) => (
          <>
            <div className="max-md:hidden">
              <MonthCalendar month={month} lessons={lessons} label={(lesson) => lesson.roomName ?? t('Room {{roomId}}', { roomId: lesson.roomId })} onSelectDay={(date, items) => setSelected({ date, lessons: items })} />
            </div>
            <div className="rounded-lg border border-line bg-surface md:hidden">
              <LessonAgenda
                lessons={lessons}
                emptyTitle={t('No lessons this month')}
                describe={(lesson) => ({
                  title: lesson.topic ?? t('Lesson'),
                  subtitle: [lesson.mainTeacherFullName, lesson.roomName ?? t('Room {{id}}', { id: lesson.roomId })].filter(Boolean).join(' · '),
                })}
              />
            </div>
            {lessons.length === 0 && <p className="mt-4 hidden text-center text-[13px] text-ink-3 md:block">{t('No lessons scheduled this month.')}</p>}
          </>
        )}
      </QueryBoundary>

      <Dialog open={selected !== null} onClose={() => setSelected(null)} title={selected ? formatLongDate(selected.date) : ''} size="md">
        <DialogBody>
          <ul className="divide-y divide-line">
            {selected?.lessons.map((lesson) => (
              <li key={lesson.id} className="py-3 first:pt-0 last:pb-0">
                <div className="flex flex-wrap items-center justify-between gap-2">
                  <p className="text-sm font-semibold text-ink tabular-nums">{formatTimeRange(lesson.startTime, lesson.duration)}</p>
                  {lesson.isCancelled && <Badge tone="danger" dot>{t('Cancelled')}</Badge>}
                </div>
                {lesson.topic && <p className="mt-0.5 text-sm text-ink-2">{lesson.topic}</p>}
                <dl className="mt-2 grid grid-cols-[5rem_1fr] gap-y-1 text-[13px]">
                  <dt className="text-ink-3">{t('Teacher')}</dt>
                  <dd className="text-ink-2">
                    {lesson.substituteTeacherFullName ? (
                      <>
                        {lesson.substituteTeacherFullName} <span className="text-ink-3">{t('(substitute for')} {lesson.mainTeacherFullName})</span>
                      </>
                    ) : (
                      lesson.mainTeacherFullName
                    )}
                  </dd>
                  <dt className="text-ink-3">{t('Room')}</dt>
                  <dd className="text-ink-2">{lesson.roomName ?? t('Room {{roomId}}', { roomId: lesson.roomId })}</dd>
                </dl>
              </li>
            ))}
          </ul>
        </DialogBody>
        <DialogFooter>
          <Button onClick={() => setSelected(null)}>{t('Close')}</Button>
        </DialogFooter>
      </Dialog>
    </>
  )
}
