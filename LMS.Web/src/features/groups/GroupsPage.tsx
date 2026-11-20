import { useEffect, useState } from 'react'
import { useForm } from 'react-hook-form'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { Plus, UsersRound } from 'lucide-react'
import { groupsApi } from '@/api/groups'
import { Button } from '@/components/ui/Button'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { Dialog, DialogBody, DialogFooter, DialogForm } from '@/components/ui/Dialog'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorState } from '@/components/ui/ErrorState'
import { Field } from '@/components/ui/Field'
import { Input, Select } from '@/components/ui/controls'
import { PageHeader } from '@/components/ui/PageHeader'
import { Pagination } from '@/components/ui/Pagination'
import { ProgressBar } from '@/components/ui/ProgressBar'
import { SearchInput } from '@/components/ui/SearchInput'
import { Section } from '@/components/ui/Section'
import { Toolbar } from '@/components/ui/Toolbar'
import { useAppMutation } from '@/hooks/useAppMutation'
import { useTableState } from '@/hooks/useTableState'
import { fullName } from '@/lib/format'
import type { Group } from '@/types/models'
import { useFaculties } from './hooks'
import { t } from '@/i18n'
import { MAX_LENGTH } from '@/lib/validation'

export default function GroupsPage() {
  const table = useTableState({ sort: { key: 'Name', desc: false } })
  const [facultyId, setFacultyId] = useState('')
  const [creating, setCreating] = useState(false)
  const faculties = useFaculties()

  const query = useQuery({
    queryKey: ['groups', 'list', table.params, table.debouncedSearch, facultyId],
    queryFn: () =>
      groupsApi.list({
        ...table.params,
        filterBy: 'Name',
        filterValue: table.debouncedSearch,
        facultyId: facultyId || undefined,
      }),
    placeholderData: keepPreviousData,
  })

  const columns: Column<Group>[] = [
    { key: 'name', header: t('Group'), sortKey: 'Name', cell: (group) => group.name },
    { key: 'faculty', header: t('Faculty'), cell: (group) => group.facultyName ?? <span className="text-ink-4">{t('None')}</span> },
    { key: 'course', header: t('Course'), hideBelow: 'lg', cell: (group) => group.courseName ?? <span className="text-ink-4">{t('None')}</span> },
    {
      key: 'students',
      header: t('Students'),
      cell: (group) => (
        <span className="flex items-center gap-3">
          <span className="w-12 text-[13px] tabular-nums">
            {group.students.length}
            <span className="text-ink-4"> / {group.maxStudent}</span>
          </span>
          <ProgressBar
            className="w-20 max-md:hidden"
            value={group.students.length}
            max={group.maxStudent}
            tone={group.students.length >= group.maxStudent ? 'warning' : 'brand'}
            label={t('{{name}} capacity', { name: group.name })}
          />
        </span>
      ),
    },
    {
      key: 'teachers',
      header: t('Teachers'),
      hideBelow: 'xl',
      cell: (group) =>
        group.teachers.length ? (
          <span className="line-clamp-1">{group.teachers.map((teacher) => fullName({ name: teacher.name, surname: teacher.surname })).join(', ')}</span>
        ) : (
          <span className="text-ink-4">{t('None assigned')}</span>
        ),
    },
  ]

  const searching = Boolean(table.debouncedSearch || facultyId)

  return (
    <>
      <PageHeader
        title={t('Groups')}
        description={t('Classes with their students, teachers and weekly schedule.')}
        actions={
          <Button variant="primary" icon={<Plus className="size-4" />} onClick={() => setCreating(true)}>
            {t('New group')}
          </Button>
        }
      />

      <Section flush>
        <Toolbar>
          <SearchInput className="sm:w-72" value={table.search} onChange={table.setSearch} label={t('Search groups')} placeholder={t('Search groups')} />
          <div className="sm:w-52">
            <Select
              aria-label={t('Faculty')}
              value={facultyId}
              onChange={(event) => {
                setFacultyId(event.target.value)
                table.resetPage()
              }}
            >
              <option value="">{t('All faculties')}</option>
              {faculties.data?.map((faculty) => (
                <option key={faculty.id} value={faculty.id}>
                  {faculty.name}
                </option>
              ))}
            </Select>
          </div>
        </Toolbar>

        {query.isError ? (
          <ErrorState error={query.error} onRetry={() => void query.refetch()} />
        ) : (
          <>
            <DataTable
              caption={t('Groups')}
              columns={columns}
              rows={query.data ? [...query.data.items] : []}
              getKey={(group) => group.id}
              loading={query.isPending}
              rowHref={(group) => `/groups/${group.id}`}
              sort={table.sort}
              onSortChange={table.setSort}
              empty={
                <EmptyState
                  icon={UsersRound}
                  title={searching ? t('No groups match your filters') : t('No groups yet')}
                  description={searching ? t('Try a different search or clear the faculty filter.') : t('Create a group to start enrolling students.')}
                  action={
                    !searching && (
                      <Button variant="primary" icon={<Plus className="size-4" />} onClick={() => setCreating(true)}>
                        {t('New group')}
                      </Button>
                    )
                  }
                />
              }
            />
            <Pagination
              page={table.page}
              pageSize={table.pageSize}
              total={query.data?.count ?? 0}
              onPageChange={table.setPage}
              onPageSizeChange={table.setPageSize}
            />
          </>
        )}
      </Section>

      <CreateGroupDialog open={creating} onClose={() => setCreating(false)} />
    </>
  )
}

function CreateGroupDialog({ open, onClose }: { open: boolean; onClose: () => void }) {
  const { register, handleSubmit, reset, formState } = useForm<{ name: string; facultyId: string }>({ defaultValues: { name: '', facultyId: '' } })
  const faculties = useFaculties(open)

  useEffect(() => {
    if (open) reset({ name: '', facultyId: '' })
  }, [open, reset])

  const create = useAppMutation((values: { name: string; facultyId: string }) => groupsApi.create({ name: values.name.trim(), facultyId: values.facultyId }), {
    success: (_, values) => t('Group created: {{name}}.', { name: values.name }),
    invalidate: [['groups']],
    onSuccess: onClose,
  })

  return (
    <Dialog open={open} onClose={onClose} dismissible={!create.isPending} title={t('New group')} description={t('You can add students, teachers and a schedule after creating it.')} size="sm">
      <DialogForm onSubmit={handleSubmit((values) => create.mutate(values))}>
        <DialogBody className="space-y-4">
          <Field label={t('Group name')} required error={formState.errors.name?.message}>
            <Input autoComplete="off" autoFocus maxLength={MAX_LENGTH.catalogName} {...register('name', { validate: (value) => value.trim().length > 0 || t('Enter a group name.') })} />
          </Field>
          <Field label={t('Faculty')} required error={formState.errors.facultyId?.message}>
            <Select {...register('facultyId', { required: t('Choose a faculty.') })}>
              <option value="">{t('Select a faculty')}</option>
              {faculties.data?.map((faculty) => (
                <option key={faculty.id} value={faculty.id}>
                  {faculty.name}
                </option>
              ))}
            </Select>
          </Field>
        </DialogBody>
        <DialogFooter>
          <Button onClick={onClose} disabled={create.isPending}>
            {t('Cancel')}
          </Button>
          <Button type="submit" variant="primary" loading={create.isPending}>
            {t('Create group')}
          </Button>
        </DialogFooter>
      </DialogForm>
    </Dialog>
  )
}
