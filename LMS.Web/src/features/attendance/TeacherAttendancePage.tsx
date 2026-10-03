import { useEffect, useMemo, useRef, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { CalendarCheck, Check, ChevronLeft, ChevronRight, CircleAlert, Snowflake } from 'lucide-react'
import { attendanceApi } from '@/api/attendance'
import { Avatar } from '@/components/ui/Avatar'
import { Badge } from '@/components/ui/Badge'
import { Button, IconButton } from '@/components/ui/Button'
import { EmptyState } from '@/components/ui/EmptyState'
import { Field } from '@/components/ui/Field'
import { Input, Select } from '@/components/ui/controls'
import { PageHeader } from '@/components/ui/PageHeader'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { Section } from '@/components/ui/Section'
import { ListSkeleton } from '@/components/ui/Skeleton'
import { Spinner } from '@/components/ui/Spinner'
import { useToast } from '@/components/ui/Toast'
import { useCurrentUser } from '@/features/auth/AuthProvider'
import { useAppMutation } from '@/hooks/useAppMutation'
import { cn } from '@/lib/cn'
import { LIMITS } from '@/lib/config'
import { addDays, formatDayMonth, formatLongDate, formatTime, formatTimeRange, today } from '@/lib/dates'
import { AttendanceStatus } from '@/types/enums'
import type { LessonAttendanceDetails, LessonAttendanceStudent } from '@/types/models'
import { ATTENDANCE_LABEL } from './status'
import { t } from '@/i18n'

const STATUS_CHOICES = [AttendanceStatus.Present, AttendanceStatus.Late, AttendanceStatus.Absent] as const
const MARKS = Array.from({ length: LIMITS.maxMark - LIMITS.minMark + 1 }, (_, i) => i + LIMITS.minMark)

export default function TeacherAttendancePage() {
  const user = useCurrentUser()
  const [params, setParams] = useSearchParams()
  const date = params.get('date') ?? today()
  const lessonId = params.get('lesson') ?? ''

  function update(next: { date?: string; lesson?: string }) {
    setParams(
      (previous) => {
        const merged = new URLSearchParams(previous)
        if (next.date !== undefined) merged.set('date', next.date)
        if (next.lesson !== undefined) {
          if (next.lesson) merged.set('lesson', next.lesson)
          else merged.delete('lesson')
        }
        return merged
      },
      { replace: true },
    )
  }

  const lessons = useQuery({
    queryKey: ['attendance', 'teacher-lessons', user.id, date],
    queryFn: () => attendanceApi.lessonsOn(user.id, date),
  })

  return (
    <>
      <PageHeader title={t('Attendance')} description={t('Pick a lesson, set its topic, then mark who attended and give marks. Changes save as you go.')} />

      <div className="grid items-start gap-6 lg:grid-cols-[19rem_minmax(0,1fr)]">
        <div className="space-y-4">
          <div className="flex items-end gap-2">
            <IconButton label={t('Previous day')} variant="secondary" onClick={() => update({ date: addDays(date, -1), lesson: '' })}>
              <ChevronLeft className="size-4" />
            </IconButton>
            <Field label={t('Date')} className="flex-1">
              <Input type="date" value={date} onChange={(event) => event.target.value && update({ date: event.target.value, lesson: '' })} />
            </Field>
            <IconButton label={t('Next day')} variant="secondary" onClick={() => update({ date: addDays(date, 1), lesson: '' })}>
              <ChevronRight className="size-4" />
            </IconButton>
          </div>
          {date !== today() && (
            <Button size="sm" onClick={() => update({ date: today(), lesson: '' })}>
              {t('Back to today')}
            </Button>
          )}

          <Section title={formatLongDate(date)} flush>
            <QueryBoundary
              query={lessons}
              loading={<div className="p-5"><ListSkeleton rows={3} /></div>}
              isEmpty={(items) => items.length === 0}
              empty={<EmptyState icon={CalendarCheck} title={t('No lessons on this day')} description={t('Try another date.')} />}
            >
              {(items) => (
                <ul className="divide-y divide-line">
                  {items.map((lesson) => {
                    const active = lesson.lessonId === lessonId
                    return (
                      <li key={lesson.lessonId}>
                        <button
                          type="button"
                          aria-current={active || undefined}
                          onClick={() => update({ lesson: lesson.lessonId })}
                          className={cn('block w-full px-4 py-3 text-left hover:bg-canvas/70 sm:px-5', active && 'bg-brand-50 hover:bg-brand-50')}
                        >
                          <span className="block text-sm font-semibold text-ink tabular-nums">
                            {formatTime(lesson.startTime)} – {formatTime(lesson.endTime)}
                          </span>
                          <span className="block text-[13px] text-ink-2">{lesson.groupName}</span>
                          <span className="mt-0.5 flex flex-wrap items-center gap-x-2 text-xs text-ink-3">
                            {lesson.roomName && <span>{lesson.roomName}</span>}
                            {lesson.substituteTeacherFullName && <Badge tone="warning">{t('Substitute lesson')}</Badge>}
                            {lesson.topic ? <span className="truncate">· {lesson.topic}</span> : <span className="text-warning">{t('· No topic yet')}</span>}
                          </span>
                        </button>
                      </li>
                    )
                  })}
                </ul>
              )}
            </QueryBoundary>
          </Section>
        </div>

        {lessonId ? (
          <LessonWorkspace key={lessonId} lessonId={lessonId} />
        ) : (
          <Section>
            <EmptyState icon={CalendarCheck} title={t('Select a lesson')} description={t('Choose a lesson from the list to take attendance.')} />
          </Section>
        )}
      </div>
    </>
  )
}

/* ---------------------------------------------------------------- one lesson */

function LessonWorkspace({ lessonId }: { lessonId: string }) {
  const user = useCurrentUser()
  const queryClient = useQueryClient()
  const key = useMemo(() => ['attendance', 'lesson', lessonId], [lessonId])
  const query = useQuery({ queryKey: key, queryFn: () => attendanceApi.lessonDetails(lessonId) })

  const [topic, setTopic] = useState('')
  const [bySubstitute, setBySubstitute] = useState(false)
  const loadedFor = useRef<string | null>(null)

  useEffect(() => {
    if (query.data && loadedFor.current !== query.data.lessonId) {
      loadedFor.current = query.data.lessonId
      setTopic(query.data.topic ?? '')
      setBySubstitute(query.data.substituteTeacherId === user.id)
    }
  }, [query.data, user.id])

  const saveTopic = useAppMutation((value: string) => attendanceApi.saveTopic(lessonId, value.trim()), {
    success: t('Topic saved.'),
    invalidate: [['attendance', 'teacher-lessons']],
    onSuccess: (_, value) =>
      queryClient.setQueryData<LessonAttendanceDetails>(key, (current) => (current ? { ...current, topic: value.trim() } : current)),
  })

  return (
    <QueryBoundary query={query} loading={<Section><ListSkeleton rows={5} /></Section>}>
      {(details) => {
        const hasTopic = Boolean(details.topic?.trim())
        const topicChanged = topic.trim() !== (details.topic ?? '')
        return (
          <div className="space-y-6">
            <Section title={details.groupName ?? t('Lesson')} description={`${formatDayMonth(details.date)} · ${formatTimeRange(details.startTime, details.duration)}${details.roomName ? ` · ${details.roomName}` : ''}`}>
              <form
                noValidate
                className="space-y-4"
                onSubmit={(event) => {
                  event.preventDefault()
                  if (topic.trim()) saveTopic.mutate(topic)
                }}
              >
                <Field label={t('Lesson topic')} required hint={hasTopic ? undefined : t('Save a topic before marking attendance.')}>
                  <div className="flex gap-2">
                    <Input value={topic} maxLength={300} onChange={(event) => setTopic(event.target.value)} placeholder={t('What did you teach today?')} />
                    <Button type="submit" variant="primary" disabled={!topic.trim() || !topicChanged} loading={saveTopic.isPending}>
                      {t('Save')}
                    </Button>
                  </div>
                </Field>

                {details.substituteTeacherId && (
                  <fieldset>
                    <legend className="mb-1.5 text-[13px] font-medium text-ink">{t('Conducted by')}</legend>
                    <div className="flex flex-wrap gap-x-6 gap-y-1">
                      <label className="flex items-center gap-2 text-sm">
                        <input type="radio" name="conductor" className="accent-brand-600" checked={!bySubstitute} onChange={() => setBySubstitute(false)} />
                        {t('Main teacher')}{details.mainTeacherFullName ? ` (${details.mainTeacherFullName})` : ''}
                      </label>
                      <label className="flex items-center gap-2 text-sm">
                        <input type="radio" name="conductor" className="accent-brand-600" checked={bySubstitute} onChange={() => setBySubstitute(true)} />
                        {t('Substitute')}{details.substituteTeacherFullName ? ` (${details.substituteTeacherFullName})` : ''}
                      </label>
                    </div>
                  </fieldset>
                )}
              </form>
            </Section>

            <StudentsSection details={details} cacheKey={key} disabled={!hasTopic} bySubstitute={bySubstitute} />
          </div>
        )
      }}
    </QueryBoundary>
  )
}

type RowState = 'idle' | 'saving' | 'saved' | 'failed'

function StudentsSection({ details, cacheKey, disabled, bySubstitute }: { details: LessonAttendanceDetails; cacheKey: unknown[]; disabled: boolean; bySubstitute: boolean }) {
  const queryClient = useQueryClient()
  const toast = useToast()
  const [rowState, setRowState] = useState<Record<string, RowState>>({})
  const timers = useRef<Record<string, number>>({})

  useEffect(() => {
    const pending = timers.current
    return () => Object.values(pending).forEach((timer) => window.clearTimeout(timer))
  }, [])

  function patchCache(studentId: string, changes: Partial<LessonAttendanceStudent>) {
    queryClient.setQueryData<LessonAttendanceDetails>(cacheKey, (current) =>
      current ? { ...current, students: current.students.map((student) => (student.studentId === studentId ? { ...student, ...changes } : student)) } : current,
    )
  }

  /** Saves one student's attendance; rapid changes are coalesced into one request. */
  function save(student: LessonAttendanceStudent, status: AttendanceStatus, mark: number | null) {
    const id = student.studentId
    patchCache(id, { status, mark })
    setRowState((previous) => ({ ...previous, [id]: 'saving' }))
    window.clearTimeout(timers.current[id])
    timers.current[id] = window.setTimeout(async () => {
      try {
        await attendanceApi.markStudent(details.lessonId, id, { status, mark, isConductedBySubstitute: bySubstitute })
        setRowState((previous) => ({ ...previous, [id]: 'saved' }))
      } catch (error) {
        setRowState((previous) => ({ ...previous, [id]: 'failed' }))
        toast.error(error)
      }
    }, 150)
  }

  const [markingAll, setMarkingAll] = useState(false)
  const unmarked = details.students.filter((student) => student.status === null && !student.isFrozen)

  async function markAllPresent() {
    setMarkingAll(true)
    try {
      for (const student of unmarked) {
        patchCache(student.studentId, { status: AttendanceStatus.Present })
        await attendanceApi.markStudent(details.lessonId, student.studentId, { status: AttendanceStatus.Present, mark: null, isConductedBySubstitute: bySubstitute })
        setRowState((previous) => ({ ...previous, [student.studentId]: 'saved' }))
      }
      toast.success(t('{{count}} students marked present.', { count: unmarked.length }))
    } catch (error) {
      toast.error(error)
      void queryClient.invalidateQueries({ queryKey: cacheKey })
    } finally {
      setMarkingAll(false)
    }
  }

  const counts = useMemo(() => {
    const count = (status: AttendanceStatus) => details.students.filter((student) => student.status === status).length
    return { present: count(AttendanceStatus.Present), late: count(AttendanceStatus.Late), absent: count(AttendanceStatus.Absent), unmarked: details.students.filter((s) => s.status === null).length }
  }, [details.students])

  return (
    <Section
      flush
      title={t('Students ({{length}})', { length: details.students.length })}
      description={`${t('{{present}} present · {{late}} late · {{absent}} absent', { present: counts.present, late: counts.late, absent: counts.absent })}${counts.unmarked ? ` · ${t('{{count}} not marked', { count: counts.unmarked })}` : ''}`}
      actions={
        <Button size="sm" disabled={disabled || unmarked.length === 0} loading={markingAll} onClick={() => void markAllPresent()}>
          {t('Mark all present')}
        </Button>
      }
    >
      {disabled && (
        <p className="flex items-center gap-2 border-b border-line bg-warning-soft/60 px-4 py-2.5 text-[13px] text-warning sm:px-5" role="status">
          <CircleAlert className="size-4 shrink-0" aria-hidden="true" />
          {t('Save the lesson topic above before marking attendance.')}
        </p>
      )}
      {details.students.length === 0 ? (
        <EmptyState title={t('No students in this group')} />
      ) : (
        <ul className="divide-y divide-line">
          {details.students.map((student) => (
            <li key={student.studentId} className="flex flex-col gap-3 px-4 py-3 sm:flex-row sm:items-center sm:gap-4 sm:px-5">
              <div className="flex min-w-0 flex-1 items-center gap-3">
                <Avatar name={student.studentFullName} src={student.photoUrl} size="sm" />
                <div className="min-w-0">
                  <p className="truncate text-sm font-medium text-ink">{student.studentFullName}</p>
                  {student.isFrozen && (
                    <p className="flex items-center gap-1 text-xs text-danger">
                      <Snowflake className="size-3" aria-hidden="true" />
                      {t('Account frozen: attendance can’t be recorded')}
                    </p>
                  )}
                </div>
              </div>

              <div className="flex flex-wrap items-center gap-3">
                <div role="group" aria-label={t('Attendance for {{studentFullName}}', { studentFullName: student.studentFullName })} className="inline-flex rounded-md bg-sunken p-0.5">
                  {STATUS_CHOICES.map((status) => {
                    const selected = student.status === status
                    return (
                      <button
                        key={status}
                        type="button"
                        aria-pressed={selected}
                        disabled={disabled || student.isFrozen}
                        onClick={() => save(student, status, status === AttendanceStatus.Absent ? null : student.mark)}
                        className={cn(
                          'h-10 min-w-[4.5rem] rounded-[5px] px-3 text-[13px] font-medium transition-colors disabled:cursor-not-allowed disabled:opacity-50 sm:h-8',
                          selected
                            ? status === AttendanceStatus.Present
                              ? 'bg-success-solid text-white'
                              : status === AttendanceStatus.Late
                                ? 'bg-warning-solid text-white'
                                : 'bg-danger-solid text-white'
                            : 'text-ink-2 hover:bg-surface hover:text-ink',
                        )}
                      >
                        {ATTENDANCE_LABEL[status]}
                      </button>
                    )
                  })}
                </div>

                <div className="w-28">
                  <Select
                    aria-label={t('Mark for {{studentFullName}}', { studentFullName: student.studentFullName })}
                    value={student.mark ?? ''}
                    disabled={disabled || student.isFrozen || student.status === AttendanceStatus.Absent}
                    onChange={(event) => save(student, student.status ?? AttendanceStatus.Present, event.target.value === '' ? null : Number(event.target.value))}
                  >
                    <option value="">{t('No mark')}</option>
                    {MARKS.map((mark) => (
                      <option key={mark} value={mark}>
                        {mark}
                      </option>
                    ))}
                  </Select>
                </div>

                <span className="flex w-16 items-center gap-1 text-xs" aria-live="polite">
                  {rowState[student.studentId] === 'saving' && (
                    <>
                      <Spinner className="size-3" /> <span className="text-ink-3">{t('Saving')}</span>
                    </>
                  )}
                  {rowState[student.studentId] === 'saved' && (
                    <>
                      <Check className="size-3.5 text-success" aria-hidden="true" /> <span className="text-success">{t('Saved')}</span>
                    </>
                  )}
                  {rowState[student.studentId] === 'failed' && <span className="font-medium text-danger">{t('Not saved')}</span>}
                  {!rowState[student.studentId] && student.status === null && !student.isFrozen && <span className="text-ink-4">{t('Not marked')}</span>}
                </span>
              </div>
            </li>
          ))}
        </ul>
      )}
    </Section>
  )
}
