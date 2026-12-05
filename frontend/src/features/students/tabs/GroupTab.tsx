import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { CalendarOff, CalendarPlus, UserMinus, UsersRound } from 'lucide-react'
import { Link } from 'react-router-dom'
import { groupsApi, leaveApi } from '@/api/groups'
import { studentsApi } from '@/api/people'
import { Alert } from '@/components/ui/Alert'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { useConfirm } from '@/components/ui/ConfirmProvider'
import { Field } from '@/components/ui/Field'
import { Input, Textarea } from '@/components/ui/controls'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { SearchSelect } from '@/components/ui/SearchSelect'
import { Section } from '@/components/ui/Section'
import { ListSkeleton } from '@/components/ui/Skeleton'
import { useAppMutation } from '@/hooks/useAppMutation'
import { formatDate, today } from '@/lib/dates'
import type { AcademicLeave, Student } from '@/types/models'
import { t } from '@/i18n'

export function GroupTab({ student }: { student: Student }) {
  return (
    <div className="grid gap-6 lg:grid-cols-2">
      <GroupSection student={student} />
      <LeaveSection student={student} />
    </div>
  )
}

function GroupSection({ student }: { student: Student }) {
  const confirm = useConfirm()
  const [groupId, setGroupId] = useState('')

  const assign = useAppMutation((id: string) => studentsApi.assignToGroup(student.id, id), {
    success: t('Student assigned to group.'),
    invalidate: [['students'], ['groups']],
    onSuccess: () => setGroupId(''),
  })
  const remove = useAppMutation(() => studentsApi.removeFromGroup(student.id), {
    success: t('Student removed from group.'),
    invalidate: [['students'], ['groups']],
  })

  return (
    <Section title={t('Group')} className="self-start">
      <div className="space-y-5">
        <div>
          <p className="text-xs font-medium text-ink-3">{t('Current group')}</p>
          {student.groupId ? (
            <div className="mt-1 flex flex-wrap items-center justify-between gap-3">
              <Link to={`/groups/${student.groupId}`} className="inline-flex items-center gap-2 text-sm font-medium text-brand-700 hover:underline">
                <UsersRound className="size-4" aria-hidden="true" />
                {student.groupName}
              </Link>
              <Button
                size="sm"
                variant="danger-outline"
                icon={<UserMinus className="size-3.5" />}
                loading={remove.isPending}
                onClick={async () => {
                  const ok = await confirm({
                    title: t('Remove from group?'),
                    message: t('{{name}} will no longer belong to {{groupName}}.', { name: student.name, groupName: student.groupName }),
                    confirmLabel: t('Remove'),
                  })
                  if (ok) remove.mutate()
                }}
              >
                {t('Remove')}
              </Button>
            </div>
          ) : (
            <p className="mt-1 text-sm text-ink-3">{t('Not assigned to a group.')}</p>
          )}
        </div>

        <form
          noValidate
          className="space-y-3 border-t border-line pt-5"
          onSubmit={(event) => {
            event.preventDefault()
            if (groupId) assign.mutate(groupId)
          }}
        >
          <Field label={student.groupId ? t('Move to another group') : t('Assign to a group')}>
            <SearchSelect
              value={groupId}
              onChange={setGroupId}
              queryKey="groups:all"
              searchLabel={t('Groups')}
              placeholder={t('Select a group')}
              search={(term) => groupsApi.list({ take: 30, filterBy: 'Name', filterValue: term }).then((page) => page.items)}
              getId={(group) => group.id}
              getLabel={(group) => `${group.name} (${group.students.length}/${group.maxStudent})`}
              isOptionDisabled={(group) => group.id === student.groupId || group.students.length >= group.maxStudent}
            />
          </Field>
          <Button type="submit" variant="primary" disabled={!groupId} loading={assign.isPending}>
            {student.groupId ? t('Move student') : t('Assign')}
          </Button>
        </form>
      </div>
    </Section>
  )
}

function LeaveSection({ student }: { student: Student }) {
  const [granting, setGranting] = useState(false)
  const [startDate, setStartDate] = useState(today())
  const [endDate, setEndDate] = useState('')
  const [reason, setReason] = useState('')

  const leaves = useQuery({ queryKey: ['students', 'leaves', student.id], queryFn: () => leaveApi.list(student.id) })
  const active = leaves.data?.find((leave) => leave.isActive)

  const grant = useAppMutation(
    () => leaveApi.grant(student.id, { startDate, endDate: endDate || null, reason: reason.trim() || null }),
    {
      success: t('Academic leave granted.'),
      invalidate: [['students']],
      onSuccess: () => {
        setGranting(false)
        setEndDate('')
        setReason('')
      },
    },
  )
  const end = useAppMutation((leave: AcademicLeave) => leaveApi.end(student.id, leave.id), {
    success: t('Academic leave ended.'),
    invalidate: [['students']],
  })

  const endBeforeStart = Boolean(endDate && endDate < startDate)

  return (
    <Section
      title={t('Academic leave')}
      className="self-start"
      actions={
        !active &&
        !granting && (
          <Button size="sm" icon={<CalendarPlus className="size-3.5" />} onClick={() => setGranting(true)}>
            {t('Grant leave')}
          </Button>
        )
      }
    >
      <div className="space-y-5">
        {active && (
          <Alert
            tone="warning"
            title={t('On academic leave')}
            action={
              <Button size="sm" loading={end.isPending} onClick={() => end.mutate(active)}>
                {t('End leave')}
              </Button>
            }
          >
            {t('Since')} {formatDate(active.startDate)}
            {active.endDate ? t(', until {{value}}', { value: formatDate(active.endDate) }) : t(', no end date')}.
            {active.reason ? ` ${active.reason}` : ''}
          </Alert>
        )}

        {granting && (
          <form
            noValidate
            className="space-y-4 rounded-md border border-line bg-canvas/60 p-4"
            onSubmit={(event) => {
              event.preventDefault()
              if (startDate && !endBeforeStart) grant.mutate()
            }}
          >
            <div className="grid gap-4 sm:grid-cols-2">
              <Field label={t('Start date')} required>
                <Input type="date" value={startDate} onChange={(event) => setStartDate(event.target.value)} required />
              </Field>
              <Field label={t('End date')} hint={t('Leave empty for an open-ended leave.')} error={endBeforeStart ? t('End date can’t be before the start date.') : undefined}>
                <Input type="date" value={endDate} min={startDate} onChange={(event) => setEndDate(event.target.value)} />
              </Field>
            </div>
            <Field label={t('Reason')}>
              <Textarea value={reason} onChange={(event) => setReason(event.target.value)} rows={2} />
            </Field>
            <div className="flex flex-col-reverse gap-2 sm:flex-row sm:justify-end">
              <Button onClick={() => setGranting(false)} disabled={grant.isPending}>
                {t('Cancel')}
              </Button>
              <Button type="submit" variant="primary" loading={grant.isPending} disabled={!startDate || endBeforeStart}>
                {t('Grant leave')}
              </Button>
            </div>
          </form>
        )}

        <QueryBoundary
          query={leaves}
          loading={<ListSkeleton rows={2} />}
          isEmpty={(items) => items.length === 0}
          empty={!granting && !active ? <p className="flex items-center gap-2 text-[13px] text-ink-3"><CalendarOff className="size-4" aria-hidden="true" />{t('No academic leave on record.')}</p> : <></>}
        >
          {(items) => (
            <ul className="divide-y divide-line">
              {items.map((leave) => (
                <li key={leave.id} className="flex flex-wrap items-center justify-between gap-2 py-2.5">
                  <div className="min-w-0">
                    <p className="text-sm text-ink">
                      {formatDate(leave.startDate)} – {leave.endDate ? formatDate(leave.endDate) : t('open-ended')}
                    </p>
                    {leave.reason && <p className="truncate text-xs text-ink-3">{leave.reason}</p>}
                  </div>
                  <Badge tone={leave.isActive ? 'warning' : 'neutral'} dot>
                    {leave.isActive ? t('Active') : t('Ended')}
                  </Badge>
                </li>
              ))}
            </ul>
          )}
        </QueryBoundary>
      </div>
    </Section>
  )
}
