import { useEffect, useMemo, useState } from 'react'
import { useForm } from 'react-hook-form'
import { useQuery } from '@tanstack/react-query'
import { CalendarClock, CalendarPlus, DoorOpen, MoreHorizontal, RotateCcw, UserRoundCog, XCircle } from 'lucide-react'
import { lessonsApi, type LessonOverride } from '@/api/groups'
import { Badge } from '@/components/ui/Badge'
import { Button, IconButton } from '@/components/ui/Button'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { Dialog, DialogBody, DialogFooter, DialogForm } from '@/components/ui/Dialog'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorState } from '@/components/ui/ErrorState'
import { Field } from '@/components/ui/Field'
import { Input, Select } from '@/components/ui/controls'
import { useConfirm } from '@/components/ui/ConfirmProvider'
import { Menu } from '@/components/ui/Menu'
import { Section } from '@/components/ui/Section'
import { TableSkeleton } from '@/components/ui/Skeleton'
import { Toolbar } from '@/components/ui/Toolbar'
import { useAppMutation } from '@/hooks/useAppMutation'
import { addDays, formatDate, formatTime, formatTimeRange, formatWeekday, parseTimeInput, today } from '@/lib/dates'
import { fullName } from '@/lib/format'
import type { Lesson } from '@/types/models'
import { useAllTeachers, useRooms } from '../hooks'
import { t } from '@/i18n'

export function LessonsTab({ groupId }: { groupId: string }) {
  const [from, setFrom] = useState(addDays(today(), -7))
  const [to, setTo] = useState(addDays(today(), 14))
  const [creating, setCreating] = useState(false)
  const [substituting, setSubstituting] = useState<Lesson | null>(null)
  const [changingRoom, setChangingRoom] = useState<Lesson | null>(null)

  const valid = from <= to
  const query = useQuery({
    queryKey: ['lessons', 'group', groupId, from, to],
    queryFn: () => lessonsApi.forGroup(groupId, from, to),
    enabled: valid,
  })

  const confirm = useConfirm()
  const setCancelled = useAppMutation(
    (change: { lesson: Lesson; cancelled: boolean }) =>
      lessonsApi.override(overrideFor(change.lesson, { isCancelled: change.cancelled })),
    {
      success: (_, change) => (change.cancelled ? t('Lesson cancelled.') : t('Lesson restored.')),
      invalidate: [['lessons']],
    },
  )

  function overrideFor(lesson: Lesson, changes: Partial<LessonOverride>): LessonOverride {
    return {
      lessonId: lesson.id,
      groupId: lesson.groupId,
      date: lesson.date,
      startTime: lesson.startTime,
      duration: lesson.duration,
      roomId: lesson.roomId,
      mainTeacherId: lesson.mainTeacherId,
      substituteTeacherId: lesson.substituteTeacherId,
      isCancelled: lesson.isCancelled,
      note: lesson.note,
      ...changes,
    }
  }

  const columns: Column<Lesson>[] = [
    {
      key: 'date',
      header: t('Date'),
      cell: (lesson) => (
        <span className={lesson.isCancelled ? 'text-ink-3 line-through' : ''}>
          {formatWeekday(lesson.date)}, {formatDate(lesson.date)}
        </span>
      ),
    },
    { key: 'time', header: t('Time'), cell: (lesson) => formatTimeRange(lesson.startTime, lesson.duration) },
    { key: 'room', header: t('Room'), cell: (lesson) => lesson.roomName ?? t('Room {{id}}', { id: lesson.roomId }) },
    {
      key: 'teacher',
      header: t('Teacher'),
      cell: (lesson) => (
        <span>
          {lesson.mainTeacherFullName}
          {lesson.substituteTeacherFullName && <span className="block text-xs text-ink-3">{t('Substitute:')} {lesson.substituteTeacherFullName}</span>}
        </span>
      ),
    },
    { key: 'topic', header: t('Topic'), hideBelow: 'xl', cell: (lesson) => lesson.topic ?? <span className="text-ink-4">—</span> },
    {
      key: 'status',
      header: t('Status'),
      cell: (lesson) => (lesson.isCancelled ? <Badge tone="danger" dot>{t('Cancelled')}</Badge> : <Badge tone="success" dot>{t('Scheduled')}</Badge>),
    },
    {
      key: 'actions',
      header: t('Actions'),
      srOnlyHeader: true,
      align: 'right',
      mobile: 'footer',
      cell: (lesson) => (
        <Menu
          items={[
            { label: t('Assign substitute'), icon: <UserRoundCog className="size-4 text-ink-3" />, onSelect: () => setSubstituting(lesson), disabled: lesson.isCancelled },
            { label: t('Change room'), icon: <DoorOpen className="size-4 text-ink-3" />, onSelect: () => setChangingRoom(lesson), disabled: lesson.isCancelled },
            lesson.isCancelled
              ? {
                  label: t('Restore lesson'),
                  icon: <RotateCcw className="size-4 text-ink-3" />,
                  onSelect: () => setCancelled.mutate({ lesson, cancelled: false }),
                }
              : {
                  label: t('Cancel lesson'),
                  icon: <XCircle className="size-4" />,
                  tone: 'danger',
                  onSelect: async () => {
                    const ok = await confirm({
                      title: t('Cancel this lesson?'),
                      message: t('The {{value}} lesson at {{value2}} will be marked as cancelled. You can restore it later.', { value: formatDate(lesson.date), value2: formatTime(lesson.startTime) }),
                      confirmLabel: t('Cancel lesson'),
                      tone: 'danger',
                    })
                    if (ok) setCancelled.mutate({ lesson, cancelled: true })
                  },
                },
          ]}
          trigger={(props) => (
            <IconButton label={t('Lesson actions')} size="sm" variant="secondary" className="relative z-10" {...props}>
              <MoreHorizontal className="size-4" />
            </IconButton>
          )}
        />
      ),
    },
  ]

  return (
    <Section
      flush
      title={t('Lessons')}
      description={t('Generated from the weekly schedule. Cancel, move or add one-off lessons here.')}
      actions={
        <Button size="sm" variant="primary" icon={<CalendarPlus className="size-3.5" />} onClick={() => setCreating(true)}>
          {t('Add one-off lesson')}
        </Button>
      }
    >
      <Toolbar>
        <Field label={t('From')} className="sm:w-44">
          <Input type="date" value={from} max={to} onChange={(event) => setFrom(event.target.value)} />
        </Field>
        <Field label={t('To')} className="sm:w-44">
          <Input type="date" value={to} min={from} onChange={(event) => setTo(event.target.value)} />
        </Field>
      </Toolbar>

      {!valid ? (
        <p className="px-5 py-8 text-center text-[13px] text-ink-3">{t('The start date must be before the end date.')}</p>
      ) : query.isPending ? (
        <TableSkeleton rows={5} columns={5} />
      ) : query.isError ? (
        <ErrorState error={query.error} onRetry={() => void query.refetch()} />
      ) : (
        <DataTable
          caption={t('Group lessons')}
          columns={columns}
          rows={[...query.data].sort((a, b) => `${a.date}${a.startTime}`.localeCompare(`${b.date}${b.startTime}`))}
          getKey={(lesson) => lesson.id}
          rowClassName={(lesson) => (lesson.isCancelled ? 'bg-danger-soft/40' : undefined)}
          empty={<EmptyState icon={CalendarClock} title={t('No lessons in this period')} description={t('Pick a different date range, or add weekly rules in the schedule tab.')} />}
        />
      )}

      <NewLessonDialog open={creating} onClose={() => setCreating(false)} groupId={groupId} />
      <SubstituteDialog lesson={substituting} onClose={() => setSubstituting(null)} />
      <RoomDialog lesson={changingRoom} onClose={() => setChangingRoom(null)} overrideFor={overrideFor} />
    </Section>
  )
}

/* ---------------------------------------------------------------- one-off lesson */

interface NewLessonValues {
  date: string
  start: string
  duration: string
  roomId: string
  teacherId: string
  substituteId: string
}

function NewLessonDialog({ open, onClose, groupId }: { open: boolean; onClose: () => void; groupId: string }) {
  const defaults: NewLessonValues = { date: today(), start: '09:00', duration: '01:30', roomId: '', teacherId: '', substituteId: '' }
  const { register, handleSubmit, reset, watch, formState } = useForm<NewLessonValues>({ defaultValues: defaults })
  const { errors } = formState
  const teachers = useAllTeachers(open)
  const rooms = useRooms(open)
  const mainId = watch('teacherId')

  useEffect(() => {
    if (open) reset(defaults)
  }, [open, reset])

  const create = useAppMutation(
    (v: NewLessonValues) =>
      lessonsApi.override({
        lessonId: null,
        groupId,
        date: v.date,
        startTime: parseTimeInput(v.start)!,
        duration: parseTimeInput(v.duration)!,
        roomId: Number(v.roomId),
        mainTeacherId: v.teacherId,
        substituteTeacherId: v.substituteId || null,
        isCancelled: false,
        note: null,
      }),
    { success: t('Lesson created.'), invalidate: [['lessons']], onSuccess: onClose },
  )

  const timeRule = (label: string, allowZero = false) => ({
    validate: (value: string) => {
      const parsed = parseTimeInput(value)
      if (!parsed) return t('Use the format HH:mm.')
      if (!allowZero && label === 'duration' && parsed === '00:00:00') return t('Duration must be above zero.')
      return true
    },
  })

  return (
    <Dialog open={open} onClose={onClose} dismissible={!create.isPending} title={t('Add a one-off lesson')} description={t('A single extra lesson outside the weekly schedule.')} size="md">
      <DialogForm onSubmit={handleSubmit((v) => create.mutate(v))}>
        <DialogBody>
          <div className="grid gap-4 sm:grid-cols-3">
            <Field label={t('Date')} required error={errors.date?.message}>
              <Input type="date" {...register('date', { required: t('Choose a date.') })} />
            </Field>
            <Field label={t('Start (HH:mm)')} required error={errors.start?.message}>
              <Input inputMode="numeric" placeholder="09:00" {...register('start', timeRule('start'))} />
            </Field>
            <Field label={t('Duration (HH:mm)')} required error={errors.duration?.message}>
              <Input inputMode="numeric" placeholder="01:30" {...register('duration', timeRule('duration'))} />
            </Field>
            <Field label={t('Room')} required error={errors.roomId?.message} className="sm:col-span-3">
              <Select {...register('roomId', { required: t('Choose a room.') })}>
                <option value="">{t('Select a room')}</option>
                {rooms.data?.map((room) => (
                  <option key={room.id} value={room.id} disabled={!room.isAvailable}>
                    {room.name}{room.isAvailable ? '' : t('(unavailable)')}
                  </option>
                ))}
              </Select>
            </Field>
            <Field label={t('Main teacher')} required error={errors.teacherId?.message} className="sm:col-span-3">
              <Select {...register('teacherId', { required: t('Choose a teacher.') })}>
                <option value="">{t('Select a teacher')}</option>
                {teachers.data?.map((teacher) => (
                  <option key={teacher.id} value={teacher.id}>{fullName({ name: teacher.name, surname: teacher.surname })}</option>
                ))}
              </Select>
            </Field>
            <Field label={t('Substitute teacher')} className="sm:col-span-3">
              <Select {...register('substituteId')}>
                <option value="">{t('None')}</option>
                {teachers.data?.map((teacher) => (
                  <option key={teacher.id} value={teacher.id} disabled={teacher.id === mainId}>
                    {fullName({ name: teacher.name, surname: teacher.surname })}
                  </option>
                ))}
              </Select>
            </Field>
          </div>
        </DialogBody>
        <DialogFooter>
          <Button onClick={onClose} disabled={create.isPending}>{t('Cancel')}</Button>
          <Button type="submit" variant="primary" loading={create.isPending}>{t('Create lesson')}</Button>
        </DialogFooter>
      </DialogForm>
    </Dialog>
  )
}

/* ---------------------------------------------------------------- substitute / room */

function SubstituteDialog({ lesson, onClose }: { lesson: Lesson | null; onClose: () => void }) {
  const teachers = useAllTeachers(lesson !== null)
  const [pick, setPick] = useState('')

  useEffect(() => {
    if (lesson) setPick(lesson.substituteTeacherId ?? '')
  }, [lesson])

  const assign = useAppMutation(() => lessonsApi.assignSubstitute(lesson!.id, pick || null), {
    success: t('Substitute saved.'),
    invalidate: [['lessons']],
    onSuccess: onClose,
  })

  return (
    <Dialog open={lesson !== null} onClose={onClose} dismissible={!assign.isPending} title={t('Assign a substitute')} description={lesson ? `${formatDate(lesson.date)} · ${formatTime(lesson.startTime)} · ${lesson.mainTeacherFullName}` : undefined} size="sm">
      <DialogForm
        onSubmit={(event) => {
          event.preventDefault()
          assign.mutate()
        }}
      >
        <DialogBody>
          <Field label={t('Substitute teacher')} hint={t('Choose “None” to remove the substitute.')}>
            <Select value={pick} onChange={(event) => setPick(event.target.value)}>
              <option value="">{t('None')}</option>
              {teachers.data?.map((teacher) => (
                <option key={teacher.id} value={teacher.id} disabled={teacher.id === lesson?.mainTeacherId}>
                  {fullName({ name: teacher.name, surname: teacher.surname })}
                </option>
              ))}
            </Select>
          </Field>
        </DialogBody>
        <DialogFooter>
          <Button onClick={onClose} disabled={assign.isPending}>{t('Cancel')}</Button>
          <Button type="submit" variant="primary" loading={assign.isPending}>{t('Save')}</Button>
        </DialogFooter>
      </DialogForm>
    </Dialog>
  )
}

function RoomDialog({ lesson, onClose, overrideFor }: { lesson: Lesson | null; onClose: () => void; overrideFor: (lesson: Lesson, changes: Partial<LessonOverride>) => LessonOverride }) {
  const rooms = useRooms(lesson !== null)
  const [roomId, setRoomId] = useState('')

  useEffect(() => {
    if (lesson) setRoomId(String(lesson.roomId))
  }, [lesson])

  const change = useAppMutation(() => lessonsApi.override(overrideFor(lesson!, { roomId: Number(roomId) })), {
    success: t('Room updated.'),
    invalidate: [['lessons']],
    onSuccess: onClose,
  })

  const options = useMemo(() => rooms.data ?? [], [rooms.data])

  return (
    <Dialog open={lesson !== null} onClose={onClose} dismissible={!change.isPending} title={t('Change room')} description={lesson ? `${formatDate(lesson.date)} · ${formatTime(lesson.startTime)}` : undefined} size="sm">
      <DialogForm
        onSubmit={(event) => {
          event.preventDefault()
          if (roomId) change.mutate()
        }}
      >
        <DialogBody>
          <Field label={t('Room')}>
            <Select value={roomId} onChange={(event) => setRoomId(event.target.value)}>
              {options.map((room) => (
                <option key={room.id} value={room.id} disabled={!room.isAvailable && String(room.id) !== String(lesson?.roomId)}>
                  {room.name}{room.isAvailable ? '' : t('(unavailable)')}
                </option>
              ))}
            </Select>
          </Field>
        </DialogBody>
        <DialogFooter>
          <Button onClick={onClose} disabled={change.isPending}>{t('Cancel')}</Button>
          <Button type="submit" variant="primary" loading={change.isPending}>{t('Save')}</Button>
        </DialogFooter>
      </DialogForm>
    </Dialog>
  )
}
