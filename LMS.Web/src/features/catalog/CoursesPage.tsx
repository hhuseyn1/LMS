import { useEffect, useState } from 'react'
import { useForm } from 'react-hook-form'
import { BookOpen, Plus } from 'lucide-react'
import { coursesApi } from '@/api/content'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { useConfirm } from '@/components/ui/ConfirmProvider'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { Dialog, DialogBody, DialogFooter, DialogForm } from '@/components/ui/Dialog'
import { EmptyState } from '@/components/ui/EmptyState'
import { Field } from '@/components/ui/Field'
import { Checkbox, Input, Textarea } from '@/components/ui/controls'
import { PageHeader } from '@/components/ui/PageHeader'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { RowActions } from '@/components/ui/RowActions'
import { Section } from '@/components/ui/Section'
import { TableSkeleton } from '@/components/ui/Skeleton'
import { useAppMutation } from '@/hooks/useAppMutation'
import { formatDate } from '@/lib/dates'
import type { Course } from '@/types/models'
import { useCourses } from '../groups/hooks'
import { t } from '@/i18n'
import { MAX_LENGTH } from '@/lib/validation'

export default function CoursesPage() {
  const confirm = useConfirm()
  const [editing, setEditing] = useState<Course | 'new' | null>(null)
  const query = useCourses()

  const remove = useAppMutation((course: Course) => coursesApi.remove(course.id), {
    success: t('Course deleted.'),
    invalidate: [['courses']],
  })

  const columns: Column<Course>[] = [
    { key: 'name', header: t('Course'), cell: (course) => <span className="font-medium text-ink">{course.name}</span> },
    { key: 'description', header: t('Description'), hideBelow: 'md', cell: (course) => course.description ?? <span className="text-ink-4">—</span> },
    { key: 'groups', header: t('Groups'), cell: (course) => course.groupCount },
    { key: 'status', header: t('Status'), cell: (course) => (course.isActive ? <Badge tone="success" dot>{t('Active')}</Badge> : <Badge dot>{t('Inactive')}</Badge>) },
    { key: 'created', header: t('Created'), hideBelow: 'lg', cell: (course) => formatDate(course.created) },
    {
      key: 'actions',
      header: t('Actions'),
      srOnlyHeader: true,
      align: 'right',
      mobile: 'footer',
      cell: (course) => (
        <RowActions
          subject={course.name}
          onEdit={() => setEditing(course)}
          deleting={remove.isPending && remove.variables?.id === course.id}
          onDelete={async () => {
            const ok = await confirm({
              title: t('Delete course?'),
              message: (
                <>
                  <strong>{course.name}</strong> {t('will be removed from the catalog. This cannot be undone.')}
                </>
              ),
              confirmLabel: t('Delete course'),
              tone: 'danger',
            })
            if (ok) remove.mutate(course)
          }}
        />
      ),
    },
  ]

  return (
    <>
      <PageHeader
        title={t('Courses')}
        description={t('The subjects groups study. Courses are sequenced into tracks.')}
        actions={
          <Button variant="primary" icon={<Plus className="size-4" />} onClick={() => setEditing('new')}>
            {t('New course')}
          </Button>
        }
      />
      <Section flush>
        <QueryBoundary query={query} loading={<TableSkeleton rows={5} columns={5} />}>
          {(courses) => (
            <DataTable
              caption={t('Courses')}
              columns={columns}
              rows={[...courses]}
              getKey={(course) => course.id}
              empty={<EmptyState icon={BookOpen} title={t('No courses yet')} description={t('Add the courses your academy teaches.')} action={<Button variant="primary" icon={<Plus className="size-4" />} onClick={() => setEditing('new')}>{t('New course')}</Button>} />}
            />
          )}
        </QueryBoundary>
      </Section>
      <CourseDialog target={editing} onClose={() => setEditing(null)} />
    </>
  )
}

interface CourseValues {
  name: string
  description: string
  isActive: boolean
}

function CourseDialog({ target, onClose }: { target: Course | 'new' | null; onClose: () => void }) {
  const course = target !== null && target !== 'new' ? target : null
  const { register, handleSubmit, reset, formState } = useForm<CourseValues>({ defaultValues: { name: '', description: '', isActive: true } })

  useEffect(() => {
    if (target !== null) reset({ name: course?.name ?? '', description: course?.description ?? '', isActive: course?.isActive ?? true })
  }, [target, course, reset])

  const save = useAppMutation(
    (values: CourseValues) => {
      const body = { name: values.name.trim(), description: values.description.trim() || null }
      return course ? coursesApi.update(course.id, { ...body, isActive: values.isActive }) : coursesApi.create(body)
    },
    { success: course ? t('Course updated.') : t('Course created.'), invalidate: [['courses']], onSuccess: onClose },
  )

  return (
    <Dialog open={target !== null} onClose={onClose} dismissible={!save.isPending} title={course ? t('Edit course') : t('New course')} size="md">
      <DialogForm onSubmit={handleSubmit((values) => save.mutate(values))}>
        <DialogBody className="space-y-4">
          <Field label={t('Name')} required error={formState.errors.name?.message}>
            <Input autoFocus autoComplete="off" maxLength={MAX_LENGTH.catalogName} {...register('name', { validate: (value) => value.trim().length > 0 || t('Enter a course name.') })} />
          </Field>
          <Field label={t('Description')}>
            <Textarea rows={3} maxLength={MAX_LENGTH.description} {...register('description')} />
          </Field>
          {course && <Checkbox label={t('Active')} {...register('isActive')} />}
        </DialogBody>
        <DialogFooter>
          <Button onClick={onClose} disabled={save.isPending}>{t('Cancel')}</Button>
          <Button type="submit" variant="primary" loading={save.isPending}>{course ? t('Save changes') : t('Create course')}</Button>
        </DialogFooter>
      </DialogForm>
    </Dialog>
  )
}
