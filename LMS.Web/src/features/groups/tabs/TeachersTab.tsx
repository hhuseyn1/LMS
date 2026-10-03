import { useState } from 'react'
import { Plus, UserMinus, Users } from 'lucide-react'
import { groupsApi } from '@/api/groups'
import { teachersApi } from '@/api/people'
import { Avatar } from '@/components/ui/Avatar'
import { Button } from '@/components/ui/Button'
import { useConfirm } from '@/components/ui/ConfirmProvider'
import { Dialog, DialogBody, DialogFooter, DialogForm } from '@/components/ui/Dialog'
import { EmptyState } from '@/components/ui/EmptyState'
import { Field } from '@/components/ui/Field'
import { SearchSelect } from '@/components/ui/SearchSelect'
import { Section } from '@/components/ui/Section'
import { useAppMutation } from '@/hooks/useAppMutation'
import { fullName } from '@/lib/format'
import type { Group, Teacher } from '@/types/models'
import { Link } from 'react-router-dom'
import { t } from '@/i18n'

export function TeachersTab({ group }: { group: Group }) {
  const confirm = useConfirm()
  const [adding, setAdding] = useState(false)
  const [teacherId, setTeacherId] = useState('')

  const add = useAppMutation(() => groupsApi.addTeacher(group.id, teacherId), {
    success: t('Teacher assigned to the group.'),
    invalidate: [['groups'], ['teachers']],
    onSuccess: () => {
      setAdding(false)
      setTeacherId('')
    },
  })
  const remove = useAppMutation((teacher: Teacher) => groupsApi.removeTeacher(group.id, teacher.id), {
    success: t('Teacher removed from the group.'),
    invalidate: [['groups'], ['teachers']],
  })

  const assigned = new Set(group.teachers.map((teacher) => teacher.id))

  return (
    <Section
      title={t('Assigned teachers')}
      description={t('Teachers who can take attendance and grade for this group.')}
      flush
      actions={
        <Button size="sm" icon={<Plus className="size-3.5" />} onClick={() => setAdding(true)}>
          {t('Add teacher')}
        </Button>
      }
    >
      {group.teachers.length === 0 ? (
        <EmptyState icon={Users} title={t('No teachers assigned')} description={t('Add a teacher so they can run lessons for this group.')} />
      ) : (
        <ul className="divide-y divide-line">
          {group.teachers.map((teacher) => (
            <li key={teacher.id} className="flex items-center gap-3 px-4 py-3 sm:px-5">
              <Avatar name={fullName(teacher)} size="sm" />
              <div className="min-w-0 flex-1">
                <Link to={`/teachers/${teacher.id}`} className="block truncate text-sm font-medium text-ink hover:text-brand-700 hover:underline">
                  {fullName(teacher)}
                </Link>
                <p className="truncate text-xs text-ink-3">{teacher.email}</p>
              </div>
              <Button
                size="sm"
                variant="danger-outline"
                icon={<UserMinus className="size-3.5" />}
                loading={remove.isPending && remove.variables?.id === teacher.id}
                onClick={async () => {
                  const ok = await confirm({
                    title: t('Remove teacher from group?'),
                    message: t('{{value}} will no longer teach {{name}}.', { value: fullName(teacher), name: group.name }),
                    confirmLabel: t('Remove'),
                  })
                  if (ok) remove.mutate(teacher)
                }}
              >
                {t('Remove')}
              </Button>
            </li>
          ))}
        </ul>
      )}

      <Dialog open={adding} onClose={() => setAdding(false)} dismissible={!add.isPending} title={t('Add a teacher')} size="sm">
        <DialogForm
          onSubmit={(event) => {
            event.preventDefault()
            if (teacherId) add.mutate()
          }}
        >
          <DialogBody>
            <Field label={t('Teacher')}>
              <SearchSelect
                value={teacherId}
                onChange={setTeacherId}
                queryKey="teachers:assign"
                searchLabel={t('Teachers')}
                placeholder={t('Select a teacher')}
                search={(term) => teachersApi.list({ take: 30, filterBy: 'Name', filterValue: term }).then((page) => page.items)}
                getId={(teacher) => teacher.id}
                getLabel={(teacher) => `${fullName({ name: teacher.name, surname: teacher.surname })} (${teacher.email})`}
                isOptionDisabled={(teacher) => assigned.has(teacher.id)}
              />
            </Field>
          </DialogBody>
          <DialogFooter>
            <Button onClick={() => setAdding(false)} disabled={add.isPending}>{t('Cancel')}</Button>
            <Button type="submit" variant="primary" disabled={!teacherId} loading={add.isPending}>{t('Add to group')}</Button>
          </DialogFooter>
        </DialogForm>
      </Dialog>
    </Section>
  )
}
