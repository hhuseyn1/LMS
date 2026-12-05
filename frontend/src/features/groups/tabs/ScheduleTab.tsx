import { useEffect, useMemo, useState } from 'react'
import { Controller, useForm } from 'react-hook-form'
import { useQuery } from '@tanstack/react-query'
import { CalendarClock, CalendarRange, MoreHorizontal, Pencil, Plus, Trash2 } from 'lucide-react'
import { rulesApi } from '@/api/groups'
import { Badge } from '@/components/ui/Badge'
import { Button, IconButton } from '@/components/ui/Button'
import { useConfirm } from '@/components/ui/ConfirmProvider'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { Dialog, DialogBody, DialogFooter, DialogForm } from '@/components/ui/Dialog'
import { EmptyState } from '@/components/ui/EmptyState'
import { Field } from '@/components/ui/Field'
import { Checkbox, Input, Select } from '@/components/ui/controls'
import { Menu } from '@/components/ui/Menu'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { Section } from '@/components/ui/Section'
import { TableSkeleton } from '@/components/ui/Skeleton'
import { useAppMutation } from '@/hooks/useAppMutation'
import { WEEKDAYS, addDays, formatDate, formatTime, formatTimeRange, parseTimeInput, today } from '@/lib/dates'
import type { GroupScheduleRule } from '@/types/models'
import { useAllTeachers, useRooms } from '../hooks'
import { t } from '@/i18n'

/** Monday-first display order for the weekday picker. */
const DAY_ORDER = [1, 2, 3, 4, 5, 6, 0]

function ruleState(rule: GroupScheduleRule): 'active' | 'upcoming' | 'ended' {
  const now = today()
  if (rule.validTo < now) return 'ended'
  if (rule.validFrom > now) return 'upcoming'
  return 'active'
}

export function ScheduleTab({ groupId }: { groupId: string }) {
  const confirm = useConfirm()
  const [editing, setEditing] = useState<GroupScheduleRule | 'new' | null>(null)
  const [changing, setChanging] = useState<GroupScheduleRule | null>(null)

  const query = useQuery({ queryKey: ['groups', 'rules', groupId], queryFn: () => rulesApi.list(groupId) })

  const remove = useAppMutation((rule: GroupScheduleRule) => rulesApi.remove(groupId, rule.id), {
    success: t('Rule deleted.'),
    invalidate: [['groups', 'rules', groupId], ['lessons']],
  })

  const columns: Column<GroupScheduleRule>[] = [
    { key: 'day', header: t('Day'), cell: (rule) => WEEKDAYS[rule.dayOfWeek] },
    { key: 'time', header: t('Time'), cell: (rule) => formatTimeRange(rule.startTime, rule.duration) },
    { key: 'room', header: t('Room'), cell: (rule) => rule.roomName ?? t('Room {{id}}', { id: rule.roomId }) },
    { key: 'teacher', header: t('Teacher'), cell: (rule) => rule.mainTeacherName },
    { key: 'valid', header: t('Valid'), cell: (rule) => `${formatDate(rule.validFrom)} – ${formatDate(rule.validTo)}` },
    {
      key: 'status',
      header: t('Status'),
      cell: (rule) => {
        const state = ruleState(rule)
        return state === 'active' ? <Badge tone="success" dot>{t('Active')}</Badge> : state === 'upcoming' ? <Badge tone="info" dot>{t('Upcoming')}</Badge> : <Badge dot>{t('Ended')}</Badge>
      },
    },
    {
      key: 'actions',
      header: t('Actions'),
      srOnlyHeader: true,
      align: 'right',
      mobile: 'footer',
      cell: (rule) => (
        <Menu
          items={[
            { label: t('Edit rule'), icon: <Pencil className="size-4 text-ink-3" />, onSelect: () => setEditing(rule) },
            { label: t('Change from a date'), icon: <CalendarRange className="size-4 text-ink-3" />, onSelect: () => setChanging(rule) },
            {
              label: t('Delete rule'),
              icon: <Trash2 className="size-4" />,
              tone: 'danger',
              onSelect: async () => {
                const ok = await confirm({
                  title: t('Delete this rule?'),
                  message: t('Every {{value}} at {{value2}} ({{mainTeacherName}}) will be removed from the weekly schedule.', { value: WEEKDAYS[rule.dayOfWeek], value2: formatTime(rule.startTime), mainTeacherName: rule.mainTeacherName }),
                  confirmLabel: t('Delete rule'),
                  tone: 'danger',
                })
                if (ok) remove.mutate(rule)
              },
            },
          ]}
          trigger={(props) => (
            <IconButton label={t('Rule actions')} size="sm" variant="secondary" className="relative z-10" {...props}>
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
      title={t('Weekly schedule')}
      description={t('Rules repeat every week between their valid dates and generate the group’s lessons.')}
      actions={
        <Button size="sm" variant="primary" icon={<Plus className="size-3.5" />} onClick={() => setEditing('new')}>
          {t('Add rule')}
        </Button>
      }
    >
      <QueryBoundary query={query} loading={<TableSkeleton rows={4} columns={5} />}>
        {(rules) => (
          <DataTable
            caption={t('Weekly schedule rules')}
            columns={columns}
            rows={[...rules].sort((a, b) => ((a.dayOfWeek + 6) % 7) - ((b.dayOfWeek + 6) % 7) || a.startTime.localeCompare(b.startTime))}
            getKey={(rule) => rule.id}
            empty={<EmptyState icon={CalendarClock} title={t('No weekly rules yet')} description={t('Add the days and times this group meets.')} action={<Button variant="primary" icon={<Plus className="size-4" />} onClick={() => setEditing('new')}>{t('Add rule')}</Button>} />}
          />
        )}
      </QueryBoundary>

      <RuleDialog groupId={groupId} target={editing} onClose={() => setEditing(null)} />
      <ChangeFromDialog groupId={groupId} rule={changing} onClose={() => setChanging(null)} />
    </Section>
  )
}

/* ---------------------------------------------------------------- add / edit */

interface RuleValues {
  days: string[]
  day: string
  start: string
  duration: string
  roomId: string
  teacherId: string
  validFrom: string
  validTo: string
}

function RuleDialog({ groupId, target, onClose }: { groupId: string; target: GroupScheduleRule | 'new' | null; onClose: () => void }) {
  const open = target !== null
  const editing = target !== null && target !== 'new' ? target : null
  const teachers = useAllTeachers(open)
  const rooms = useRooms(open)

  const defaults = useMemo<RuleValues>(
    () =>
      editing
        ? {
            days: [],
            day: String(editing.dayOfWeek),
            start: formatTime(editing.startTime),
            duration: formatTime(editing.duration),
            roomId: String(editing.roomId),
            teacherId: editing.mainTeacherId,
            validFrom: editing.validFrom,
            validTo: editing.validTo,
          }
        : { days: [], day: '1', start: '09:00', duration: '01:20', roomId: '', teacherId: '', validFrom: today(), validTo: addDays(today(), 90) },
    [editing],
  )

  const { register, control, handleSubmit, reset, watch, formState } = useForm<RuleValues>({ defaultValues: defaults })
  const { errors } = formState
  const validFrom = watch('validFrom')

  useEffect(() => {
    if (open) reset(defaults)
  }, [open, defaults, reset])

  const save = useAppMutation(
    async (v: RuleValues) => {
      const base = {
        startTime: parseTimeInput(v.start)!,
        duration: parseTimeInput(v.duration)!,
        roomId: Number(v.roomId),
        mainTeacherId: v.teacherId,
        validFrom: v.validFrom,
        validTo: v.validTo,
      }
      if (editing) {
        await rulesApi.update(groupId, editing.id, { ...base, dayOfWeek: Number(v.day) })
      } else {
        // One rule per selected weekday, created in sequence so the first conflict stops the rest.
        for (const day of v.days) await rulesApi.create(groupId, { ...base, dayOfWeek: Number(day) })
      }
      return v.days.length
    },
    {
      success: (count) => (editing ? t('Rule updated.') : count === 1 ? t('Rule created.') : t('{{count}} rules created.', { count })),
      invalidate: [['groups', 'rules', groupId], ['lessons']],
      onSuccess: onClose,
    },
  )

  const timeValidate = (zeroOk: boolean) => (value: string) => {
    const parsed = parseTimeInput(value)
    if (!parsed) return t('Use the format HH:mm.')
    if (!zeroOk && parsed === '00:00:00') return t('Duration must be above zero.')
    return true
  }

  return (
    <Dialog open={open} onClose={onClose} dismissible={!save.isPending} title={editing ? t('Edit weekly rule') : t('Add weekly rule')} size="lg">
      <DialogForm onSubmit={handleSubmit((v) => save.mutate(v))}>
        <DialogBody className="space-y-5">
          {editing ? (
            <Field label={t('Day')} required>
              <Select {...register('day')}>
                {DAY_ORDER.map((day) => (
                  <option key={day} value={day}>{WEEKDAYS[day]}</option>
                ))}
              </Select>
            </Field>
          ) : (
            <fieldset>
              <legend className="mb-1.5 text-[13px] font-medium text-ink">
                {t('Days')} <span className="text-danger" aria-hidden="true">*</span>
              </legend>
              <Controller
                control={control}
                name="days"
                rules={{ validate: (value) => value.length > 0 || t('Select at least one day.') }}
                render={({ field }) => (
                  <div className="grid grid-cols-2 gap-x-4 sm:grid-cols-4">
                    {DAY_ORDER.map((day) => (
                      <Checkbox
                        key={day}
                        name={`day-${day}`}
                        label={WEEKDAYS[day]}
                        checked={field.value.includes(String(day))}
                        onChange={(event) =>
                          field.onChange(event.target.checked ? [...field.value, String(day)] : field.value.filter((d) => d !== String(day)))
                        }
                      />
                    ))}
                  </div>
                )}
              />
              {errors.days && <p role="alert" className="mt-1 text-xs font-medium text-danger">{errors.days.message}</p>}
            </fieldset>
          )}

          <div className="grid gap-4 sm:grid-cols-2">
            <Field label={t('Start (HH:mm)')} required error={errors.start?.message}>
              <Input inputMode="numeric" placeholder="09:00" {...register('start', { validate: timeValidate(true) })} />
            </Field>
            <Field label={t('Duration (HH:mm)')} required error={errors.duration?.message}>
              <Input inputMode="numeric" placeholder="01:20" {...register('duration', { validate: timeValidate(false) })} />
            </Field>
            <Field label={t('Room')} required error={errors.roomId?.message}>
              <Select {...register('roomId', { required: t('Choose a room.') })}>
                <option value="">{t('Select a room')}</option>
                {rooms.data?.map((room) => (
                  <option key={room.id} value={room.id} disabled={!room.isAvailable && String(room.id) !== editing?.roomId.toString()}>
                    {room.name}{room.isAvailable ? '' : t('(unavailable)')}
                  </option>
                ))}
              </Select>
            </Field>
            <Field label={t('Teacher')} required error={errors.teacherId?.message}>
              <Select {...register('teacherId', { required: t('Choose a teacher.') })}>
                <option value="">{t('Select a teacher')}</option>
                {teachers.data?.map((teacher) => (
                  <option key={teacher.id} value={teacher.id}>{[teacher.name, teacher.surname].filter(Boolean).join(' ')}</option>
                ))}
              </Select>
            </Field>
            <Field label={t('Valid from')} required error={errors.validFrom?.message}>
              <Input type="date" {...register('validFrom', { required: t('Choose a date.') })} />
            </Field>
            <Field label={t('Valid to')} required error={errors.validTo?.message}>
              <Input
                type="date"
                {...register('validTo', {
                  required: t('Choose a date.'),
                  validate: (value) => value >= validFrom || t('This can’t be before the start date.'),
                })}
              />
            </Field>
          </div>
        </DialogBody>
        <DialogFooter>
          <Button onClick={onClose} disabled={save.isPending}>{t('Cancel')}</Button>
          <Button type="submit" variant="primary" loading={save.isPending}>{editing ? t('Save rule') : t('Create rule')}</Button>
        </DialogFooter>
      </DialogForm>
    </Dialog>
  )
}

/* ---------------------------------------------------------------- change from a date */

interface ChangeValues {
  effectiveFrom: string
  start: string
  duration: string
  roomId: string
  teacherId: string
}

function ChangeFromDialog({ groupId, rule, onClose }: { groupId: string; rule: GroupScheduleRule | null; onClose: () => void }) {
  const open = rule !== null
  const teachers = useAllTeachers(open)
  const rooms = useRooms(open)
  const { register, handleSubmit, reset, formState } = useForm<ChangeValues>({
    defaultValues: { effectiveFrom: today(), start: '', duration: '', roomId: '', teacherId: '' },
  })
  const { errors } = formState

  useEffect(() => {
    if (rule) reset({ effectiveFrom: today() < rule.validFrom ? rule.validFrom : today() > rule.validTo ? rule.validTo : today(), start: '', duration: '', roomId: '', teacherId: '' })
  }, [rule, reset])

  const apply = useAppMutation(
    (v: ChangeValues) =>
      rulesApi.changeFrom(groupId, rule!.id, {
        effectiveFrom: v.effectiveFrom,
        startTime: v.start ? parseTimeInput(v.start) : null,
        duration: v.duration ? parseTimeInput(v.duration) : null,
        roomId: v.roomId ? Number(v.roomId) : 0,
        mainTeacherId: v.teacherId || null,
      }),
    {
      success: (_, v) => t('Rule updated from {{value}}.', { value: formatDate(v.effectiveFrom) }),
      invalidate: [['groups', 'rules', groupId], ['lessons']],
      onSuccess: onClose,
    },
  )

  const optionalTime = (zeroOk: boolean) => (value: string) => {
    if (!value) return true
    const parsed = parseTimeInput(value)
    if (!parsed) return t('Use the format HH:mm.')
    if (!zeroOk && parsed === '00:00:00') return t('Duration must be above zero.')
    return true
  }

  return (
    <Dialog
      open={open}
      onClose={onClose}
      dismissible={!apply.isPending}
      title={t('Change from a date')}
      description={rule ? t('Applies to every {{value}} lesson from the chosen date. Earlier lessons stay as they are.', { value: WEEKDAYS[rule.dayOfWeek] }) : undefined}
      size="md"
    >
      <DialogForm onSubmit={handleSubmit((v) => apply.mutate(v))}>
        <DialogBody className="space-y-4">
          <Field
            label={t('Effective from')}
            required
            hint={rule ? t('Between {{value}} and {{value2}}.', { value: formatDate(rule.validFrom), value2: formatDate(rule.validTo) }) : undefined}
            error={errors.effectiveFrom?.message}
          >
            <Input
              type="date"
              {...register('effectiveFrom', {
                required: t('Choose a date.'),
                validate: (value) => !rule || (value >= rule.validFrom && value <= rule.validTo) || t('The date must fall within the rule’s valid dates.'),
              })}
            />
          </Field>
          <p className="text-[13px] text-ink-3">{t('Fill in only what changes; empty fields keep their current value.')}</p>
          <div className="grid gap-4 sm:grid-cols-2">
            <Field label={t('New start (HH:mm)')} error={errors.start?.message} hint={rule ? t('Currently {{value}}', { value: formatTime(rule.startTime) }) : undefined}>
              <Input inputMode="numeric" placeholder="10:00" {...register('start', { validate: optionalTime(true) })} />
            </Field>
            <Field label={t('New duration (HH:mm)')} error={errors.duration?.message} hint={rule ? t('Currently {{value}}', { value: formatTime(rule.duration) }) : undefined}>
              <Input inputMode="numeric" placeholder="01:30" {...register('duration', { validate: optionalTime(false) })} />
            </Field>
            <Field label={t('New room')}>
              <Select {...register('roomId')}>
                <option value="">{t('Keep')} {rule?.roomName ?? t('current room')}</option>
                {rooms.data?.map((room) => (
                  <option key={room.id} value={room.id} disabled={!room.isAvailable}>
                    {room.name}{room.isAvailable ? '' : t('(unavailable)')}
                  </option>
                ))}
              </Select>
            </Field>
            <Field label={t('New teacher')}>
              <Select {...register('teacherId')}>
                <option value="">{t('Keep')} {rule?.mainTeacherName ?? t('current teacher')}</option>
                {teachers.data?.map((teacher) => (
                  <option key={teacher.id} value={teacher.id}>{[teacher.name, teacher.surname].filter(Boolean).join(' ')}</option>
                ))}
              </Select>
            </Field>
          </div>
        </DialogBody>
        <DialogFooter>
          <Button onClick={onClose} disabled={apply.isPending}>{t('Cancel')}</Button>
          <Button type="submit" variant="primary" loading={apply.isPending}>{t('Apply change')}</Button>
        </DialogFooter>
      </DialogForm>
    </Dialog>
  )
}
