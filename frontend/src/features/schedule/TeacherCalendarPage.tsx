import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { lessonsApi } from '@/api/groups'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { Field } from '@/components/ui/Field'
import { Input } from '@/components/ui/controls'
import { PageHeader } from '@/components/ui/PageHeader'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { Section } from '@/components/ui/Section'
import { TableSkeleton } from '@/components/ui/Skeleton'
import { useCurrentUser } from '@/features/auth/AuthProvider'
import { addDays, addMonths, endOfMonth, startOfMonth, today } from '@/lib/dates'
import { LessonAgenda } from './LessonAgenda'
import { t } from '@/i18n'

const PRESETS = [
  { label: t('Next 7 days'), range: () => [today(), addDays(today(), 6)] },
  { label: t('Next 14 days'), range: () => [today(), addDays(today(), 13)] },
  { label: t('This month'), range: () => [startOfMonth(today()), endOfMonth(today())] },
  { label: t('Next month'), range: () => [addMonths(startOfMonth(today()), 1), endOfMonth(addMonths(startOfMonth(today()), 1))] },
] as const

export default function TeacherCalendarPage() {
  const user = useCurrentUser()
  const navigate = useNavigate()
  const [from, setFrom] = useState(today())
  const [to, setTo] = useState(addDays(today(), 13))

  const min = addMonths(today(), -3)
  const max = addMonths(today(), 6)
  const valid = from <= to && from >= min && to <= max

  const query = useQuery({
    queryKey: ['lessons', 'teacher', user.id, from, to],
    queryFn: () => lessonsApi.forTeacher(user.id, from, to),
    enabled: valid,
  })

  return (
    <>
      <PageHeader title={t('Schedule')} description={t('Your lessons, grouped by day. Select one to take attendance.')} />

      <div className="mb-5 flex flex-col gap-4 sm:flex-row sm:flex-wrap sm:items-end">
        <Field label={t('From')} className="sm:w-44">
          <Input type="date" value={from} min={min} max={to} onChange={(event) => event.target.value && setFrom(event.target.value)} />
        </Field>
        <Field label={t('To')} className="sm:w-44">
          <Input type="date" value={to} min={from} max={max} onChange={(event) => event.target.value && setTo(event.target.value)} />
        </Field>
        <div className="flex flex-wrap gap-2">
          {PRESETS.map((preset) => (
            <Button
              key={preset.label}
              size="sm"
              onClick={() => {
                const [start, end] = preset.range()
                setFrom(start)
                setTo(end)
              }}
            >
              {preset.label}
            </Button>
          ))}
        </div>
      </div>

      {!valid ? (
        <p className="text-[13px] text-ink-3">{t('Choose dates between three months ago and six months ahead, with the start before the end.')}</p>
      ) : (
        <Section flush>
          <QueryBoundary query={query} loading={<TableSkeleton rows={4} columns={3} />}>
            {(lessons) => (
              <LessonAgenda
                lessons={lessons}
                emptyTitle={t('No lessons in this period')}
                emptyDescription={t('Try a wider date range.')}
                onSelect={(lesson) => navigate(`/attendance?date=${lesson.date}&lesson=${lesson.id}`)}
                describe={(lesson) => ({
                  title: lesson.groupName ?? t('Lesson'),
                  subtitle: [lesson.roomName ?? t('Room {{id}}', { id: lesson.roomId }), lesson.topic].filter(Boolean).join(' · '),
                  badge: lesson.substituteTeacherId === user.id ? <Badge tone="warning">{t('Substitute')}</Badge> : undefined,
                })}
              />
            )}
          </QueryBoundary>
        </Section>
      )}
    </>
  )
}
