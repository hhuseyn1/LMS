import { useState } from 'react'
import { useParams } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { Plus, UsersRound } from 'lucide-react'
import { Link } from 'react-router-dom'
import { groupsApi } from '@/api/groups'
import { teachersApi } from '@/api/people'
import { Button, ButtonLink } from '@/components/ui/Button'
import { Dialog, DialogBody, DialogFooter, DialogForm } from '@/components/ui/Dialog'
import { EmptyState } from '@/components/ui/EmptyState'
import { Field } from '@/components/ui/Field'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { SearchSelect } from '@/components/ui/SearchSelect'
import { Section } from '@/components/ui/Section'
import { ListSkeleton } from '@/components/ui/Skeleton'
import { useAppMutation } from '@/hooks/useAppMutation'
import { AccountDetailPage } from '../people/AccountDetailPage'
import type { Group, Teacher } from '@/types/models'
import { t } from '@/i18n'

export default function TeacherDetailPage() {
  return (
    <AccountDetailPage
      noun="teacher"
      listTitle={t('Teachers')}
      listPath="/teachers"
      queryKey="teachers"
      get={teachersApi.get}
      update={teachersApi.update}
      remove={teachersApi.remove}
    >
      {(teacher) => <TeacherGroups teacher={teacher} />}
    </AccountDetailPage>
  )
}

function TeacherGroups({ teacher }: { teacher: Teacher }) {
  const { id = '' } = useParams()
  const [assigning, setAssigning] = useState(false)
  const [groupId, setGroupId] = useState('')

  const groups = useQuery({
    queryKey: ['groups', 'by-teacher', id],
    queryFn: async () => {
      // The API pages 30 at a time; collect them all.
      const all: Group[] = []
      for (let skip = 0; ; skip += 30) {
        const page = await groupsApi.byTeacher(id, { skip, take: 30 })
        all.push(...page.items)
        if (all.length >= page.count || page.items.length === 0) break
      }
      return all
    },
  })

  const assign = useAppMutation(() => groupsApi.addTeacher(groupId, id), {
    success: t('Group assigned.'),
    invalidate: [['groups']],
    onSuccess: () => {
      setAssigning(false)
      setGroupId('')
    },
  })

  const assignedIds = new Set(groups.data?.map((group) => group.id))

  return (
    <Section
      title={t('Groups')}
      description={t('Groups {{value}} teaches.', { value: teacher.name ?? 'this teacher' })}
      flush
      actions={
        <Button size="sm" icon={<Plus className="size-3.5" />} onClick={() => setAssigning(true)}>
          {t('Assign group')}
        </Button>
      }
    >
      <QueryBoundary
        query={groups}
        loading={<div className="p-5"><ListSkeleton rows={3} /></div>}
        isEmpty={(items) => items.length === 0}
        empty={<EmptyState icon={UsersRound} title={t('Not teaching any group')} description={t('Assign a group to put this teacher on its schedule.')} />}
      >
        {(items) => (
          <ul className="divide-y divide-line">
            {items.map((group) => (
              <li key={group.id} className="flex items-center justify-between gap-3 px-4 py-3 sm:px-5">
                <div className="min-w-0">
                  <p className="truncate text-sm font-medium text-ink">{group.name}</p>
                  <p className="truncate text-xs text-ink-3">
                    {[group.facultyName, group.courseName].filter(Boolean).join(' · ') || t('No faculty or course')} · {t('{{count}} students', { count: group.students.length })}
                  </p>
                </div>
                <ButtonLink size="sm" to={`/groups/${group.id}?tab=teachers`}>
                  {t('Manage')}
                </ButtonLink>
              </li>
            ))}
          </ul>
        )}
      </QueryBoundary>

      <Dialog open={assigning} onClose={() => setAssigning(false)} dismissible={!assign.isPending} title={t('Assign a group')} description={t('Add {{value}} to a group.', { value: teacher.name ?? 'the teacher' })} size="sm">
        <DialogForm
          onSubmit={(event) => {
            event.preventDefault()
            if (groupId) assign.mutate()
          }}
        >
          <DialogBody>
            <Field label={t('Group')}>
              <SearchSelect
                value={groupId}
                onChange={setGroupId}
                queryKey="groups:assign-teacher"
                searchLabel={t('Groups')}
                placeholder={t('Select a group')}
                search={(term) => groupsApi.list({ take: 30, filterBy: 'Name', filterValue: term }).then((page) => page.items)}
                getId={(group) => group.id}
                getLabel={(group) => group.name ?? t('Unnamed group')}
                isOptionDisabled={(group) => assignedIds.has(group.id)}
              />
            </Field>
            <p className="mt-3 text-xs text-ink-3">
              {t('Teachers are scheduled through the group’s weekly rules.')} <Link to="/groups" className="text-brand-700 hover:underline">{t('Open groups')}</Link> {t('to manage them.')}
            </p>
          </DialogBody>
          <DialogFooter>
            <Button onClick={() => setAssigning(false)} disabled={assign.isPending}>{t('Cancel')}</Button>
            <Button type="submit" variant="primary" disabled={!groupId} loading={assign.isPending}>{t('Assign')}</Button>
          </DialogFooter>
        </DialogForm>
      </Dialog>
    </Section>
  )
}
