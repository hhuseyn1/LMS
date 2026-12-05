import { useSearchParams } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { groupsApi, lessonsApi } from '@/api/groups'
import { Badge } from '@/components/ui/Badge'
import { ButtonLink } from '@/components/ui/Button'
import { EmptyState } from '@/components/ui/EmptyState'
import { Field } from '@/components/ui/Field'
import { Input } from '@/components/ui/controls'
import { PageHeader } from '@/components/ui/PageHeader'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { SearchSelect } from '@/components/ui/SearchSelect'
import { Section } from '@/components/ui/Section'
import { TableSkeleton } from '@/components/ui/Skeleton'
import { CalendarDays } from 'lucide-react'
import { addDays, addMonths, today } from '@/lib/dates'
import { useGroupOption } from '../groups/hooks'
import { LessonAgenda } from './LessonAgenda'
import { t } from '@/i18n'

export default function StaffCalendarPage() {
  const [params, setParams] = useSearchParams()
  const groupId = params.get('groupId') ?? ''
  const from = params.get('from') ?? today()
  const to = params.get('to') ?? addDays(today(), 30)
  const groupOption = useGroupOption(groupId)

  function update(next: Record<string, string>) {
    setParams(
      (previous) => {
        const merged = new URLSearchParams(previous)
        for (const [key, value] of Object.entries(next)) {
          if (value) merged.set(key, value)
          else merged.delete(key)
        }
        return merged
      },
      { replace: true },
    )
  }

  const min = addMonths(today(), -3)
  const max = addMonths(today(), 6)
  const valid = from <= to && from >= min && to <= max

  const query = useQuery({
    queryKey: ['lessons', 'group', groupId, from, to],
    queryFn: () => lessonsApi.forGroup(groupId, from, to),
    enabled: Boolean(groupId) && valid,
  })

  return (
    <>
      <PageHeader
        title={t('Calendar')}
        description={t('A group’s lessons over a period.')}
        actions={groupId && <ButtonLink to={`/groups/${groupId}?tab=lessons`}>{t('Manage lessons')}</ButtonLink>}
      />

      <div className="mb-5 grid gap-4 sm:grid-cols-[minmax(0,22rem)_11rem_11rem] sm:items-start">
        <Field label={t('Group')}>
          <SearchSelect
            value={groupId}
            onChange={(id) => update({ groupId: id })}
            queryKey="groups:calendar"
            searchLabel={t('Groups')}
            placeholder={t('Select a group')}
            search={(term) => groupsApi.list({ take: 30, filterBy: 'Name', filterValue: term }).then((page) => page.items)}
            getId={(group) => group.id}
            getLabel={(group) => group.name ?? t('Unnamed group')}
            selected={groupOption}
          />
        </Field>
        <Field label={t('From')}>
          <Input type="date" value={from} min={min} max={to} onChange={(event) => update({ from: event.target.value })} />
        </Field>
        <Field label={t('To')}>
          <Input type="date" value={to} min={from} max={max} onChange={(event) => update({ to: event.target.value })} />
        </Field>
      </div>

      {!groupId ? (
        <Section>
          <EmptyState icon={CalendarDays} title={t('Choose a group')} description={t('Pick a group to see its lessons.')} />
        </Section>
      ) : !valid ? (
        <p className="text-[13px] text-ink-3">{t('Choose dates between three months ago and six months ahead, with the start before the end.')}</p>
      ) : (
        <Section flush>
          <QueryBoundary query={query} loading={<TableSkeleton rows={4} columns={3} />}>
            {(lessons) => (
              <LessonAgenda
                lessons={lessons}
                emptyTitle={t('No lessons in this period')}
                emptyDescription={t('Add weekly rules in the group’s schedule tab, or pick another range.')}
                describe={(lesson) => ({
                  title: lesson.topic ?? lesson.mainTeacherFullName ?? t('Lesson'),
                  subtitle: [lesson.mainTeacherFullName, lesson.substituteTeacherFullName ? `substitute ${lesson.substituteTeacherFullName}` : null, lesson.roomName ?? t('Room {{id}}', { id: lesson.roomId })].filter(Boolean).join(' · '),
                  badge: lesson.substituteTeacherFullName ? <Badge tone="warning">{t('Substitute')}</Badge> : undefined,
                })}
              />
            )}
          </QueryBoundary>
        </Section>
      )}
    </>
  )
}
