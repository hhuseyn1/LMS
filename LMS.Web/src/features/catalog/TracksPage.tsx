import { useEffect, useState } from 'react'
import { ArrowDown, ArrowUp, Plus, Route, X } from 'lucide-react'
import { coursesApi, tracksApi } from '@/api/content'
import { useQuery } from '@tanstack/react-query'
import { Badge } from '@/components/ui/Badge'
import { Button, IconButton } from '@/components/ui/Button'
import { useConfirm } from '@/components/ui/ConfirmProvider'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { Dialog, DialogBody, DialogFooter, DialogForm } from '@/components/ui/Dialog'
import { EmptyState } from '@/components/ui/EmptyState'
import { Field } from '@/components/ui/Field'
import { Checkbox, Input, Select, Textarea } from '@/components/ui/controls'
import { PageHeader } from '@/components/ui/PageHeader'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { RowActions } from '@/components/ui/RowActions'
import { Section } from '@/components/ui/Section'
import { TableSkeleton } from '@/components/ui/Skeleton'
import { useAppMutation } from '@/hooks/useAppMutation'
import { formatDate } from '@/lib/dates'
import type { Track } from '@/types/models'
import { t } from '@/i18n'

export default function TracksPage() {
  const confirm = useConfirm()
  const [editing, setEditing] = useState<Track | 'new' | null>(null)
  const query = useQuery({ queryKey: ['tracks'], queryFn: tracksApi.list })

  const remove = useAppMutation((track: Track) => tracksApi.remove(track.id), {
    success: t('Track deleted.'),
    invalidate: [['tracks']],
  })

  const columns: Column<Track>[] = [
    {
      key: 'name',
      header: t('Track'),
      cell: (track) => (
        <span>
          <span className="font-medium text-ink">{track.name}</span>
          {track.description && <span className="block max-w-sm truncate text-xs text-ink-3">{track.description}</span>}
        </span>
      ),
    },
    {
      key: 'courses',
      header: t('Courses, in order'),
      cell: (track) =>
        track.courses.length === 0 ? (
          <span className="text-ink-4">{t('No courses')}</span>
        ) : (
          <ol className="flex flex-wrap gap-1.5">
            {[...track.courses]
              .sort((a, b) => a.order - b.order)
              .map((course) => (
                <li key={course.courseId} className="inline-flex items-center gap-1.5 rounded-sm bg-sunken px-1.5 py-0.5 text-xs text-ink-2">
                  <span className="font-semibold text-ink-3">{course.order}</span>
                  {course.courseName}
                </li>
              ))}
          </ol>
        ),
    },
    { key: 'status', header: t('Status'), cell: (track) => (track.isActive ? <Badge tone="success" dot>{t('Active')}</Badge> : <Badge dot>{t('Inactive')}</Badge>) },
    { key: 'created', header: t('Created'), hideBelow: 'lg', cell: (track) => formatDate(track.created) },
    {
      key: 'actions',
      header: t('Actions'),
      srOnlyHeader: true,
      align: 'right',
      mobile: 'footer',
      cell: (track) => (
        <RowActions
          subject={track.name}
          onEdit={() => setEditing(track)}
          deleting={remove.isPending && remove.variables?.id === track.id}
          onDelete={async () => {
            const ok = await confirm({
              title: t('Delete track?'),
              message: (
                <>
                  <strong>{track.name}</strong> {t('will be removed. This cannot be undone.')}
                </>
              ),
              confirmLabel: t('Delete track'),
              tone: 'danger',
            })
            if (ok) remove.mutate(track)
          }}
        />
      ),
    },
  ]

  return (
    <>
      <PageHeader
        title={t('Tracks')}
        description={t('A track is an ordered sequence of courses a student works through.')}
        actions={
          <Button variant="primary" icon={<Plus className="size-4" />} onClick={() => setEditing('new')}>
            {t('New track')}
          </Button>
        }
      />
      <Section flush>
        <QueryBoundary query={query} loading={<TableSkeleton rows={4} columns={4} />}>
          {(tracks) => (
            <DataTable
              caption={t('Tracks')}
              columns={columns}
              rows={[...tracks]}
              getKey={(track) => track.id}
              empty={<EmptyState icon={Route} title={t('No tracks yet')} description={t('Combine courses into a track to give students a learning path.')} action={<Button variant="primary" icon={<Plus className="size-4" />} onClick={() => setEditing('new')}>{t('New track')}</Button>} />}
            />
          )}
        </QueryBoundary>
      </Section>
      <TrackDialog target={editing} onClose={() => setEditing(null)} />
    </>
  )
}

function TrackDialog({ target, onClose }: { target: Track | 'new' | null; onClose: () => void }) {
  const track = target !== null && target !== 'new' ? target : null
  const open = target !== null
  const courses = useQuery({ queryKey: ['courses'], queryFn: coursesApi.list, enabled: open })

  const [name, setName] = useState('')
  const [description, setDescription] = useState('')
  const [isActive, setIsActive] = useState(true)
  const [courseIds, setCourseIds] = useState<string[]>([])
  const [pick, setPick] = useState('')
  const [touched, setTouched] = useState(false)

  useEffect(() => {
    if (!open) return
    setName(track?.name ?? '')
    setDescription(track?.description ?? '')
    setIsActive(track?.isActive ?? true)
    setCourseIds(track ? [...track.courses].sort((a, b) => a.order - b.order).map((course) => course.courseId) : [])
    setPick('')
    setTouched(false)
  }, [open, track])

  const save = useAppMutation(
    () => {
      const body = { name: name.trim(), description: description.trim() || null, courseIds }
      return track ? tracksApi.update(track.id, { ...body, isActive }) : tracksApi.create(body)
    },
    { success: track ? t('Track updated.') : t('Track created.'), invalidate: [['tracks']], onSuccess: onClose },
  )

  const nameOf = (id: string) => courses.data?.find((course) => course.id === id)?.name ?? t('Unknown course')
  const available = (courses.data ?? []).filter((course) => !courseIds.includes(course.id))
  const nameError = touched && !name.trim() ? t('Enter a track name.') : undefined

  function move(index: number, delta: number) {
    const next = [...courseIds]
    ;[next[index], next[index + delta]] = [next[index + delta], next[index]]
    setCourseIds(next)
  }

  return (
    <Dialog open={open} onClose={onClose} dismissible={!save.isPending} title={track ? t('Edit track') : t('New track')} size="lg">
      <DialogForm
        onSubmit={(event) => {
          event.preventDefault()
          setTouched(true)
          if (name.trim()) save.mutate()
        }}
      >
        <DialogBody className="space-y-5">
          <Field label={t('Name')} required error={nameError}>
            <Input autoFocus autoComplete="off" value={name} onChange={(event) => setName(event.target.value)} placeholder={t('e.g. Software development')} />
          </Field>
          <Field label={t('Description')}>
            <Textarea rows={2} value={description} onChange={(event) => setDescription(event.target.value)} />
          </Field>
          {track && <Checkbox label={t('Active')} checked={isActive} onChange={(event) => setIsActive(event.target.checked)} />}

          <fieldset>
            <legend className="mb-2 text-sm font-semibold text-ink">{t('Course sequence')}</legend>
            {courseIds.length === 0 ? (
              <p className="rounded-md border border-dashed border-line-strong px-3 py-4 text-center text-[13px] text-ink-3">{t('No courses yet. Add them in the order students should take them.')}</p>
            ) : (
              <ol className="divide-y divide-line rounded-md border border-line">
                {courseIds.map((id, index) => (
                  <li key={id} className="flex items-center gap-2 px-3 py-2">
                    <span className="flex size-6 shrink-0 items-center justify-center rounded-full bg-sunken text-xs font-semibold text-ink-2">{index + 1}</span>
                    <span className="min-w-0 flex-1 truncate text-sm text-ink">{nameOf(id)}</span>
                    <IconButton label={t('Move {{value}} up', { value: nameOf(id) })} size="sm" disabled={index === 0} onClick={() => move(index, -1)}>
                      <ArrowUp className="size-4" />
                    </IconButton>
                    <IconButton label={t('Move {{value}} down', { value: nameOf(id) })} size="sm" disabled={index === courseIds.length - 1} onClick={() => move(index, 1)}>
                      <ArrowDown className="size-4" />
                    </IconButton>
                    <IconButton label={t('Remove {{value}}', { value: nameOf(id) })} size="sm" onClick={() => setCourseIds(courseIds.filter((courseId) => courseId !== id))}>
                      <X className="size-4" />
                    </IconButton>
                  </li>
                ))}
              </ol>
            )}
            <div className="mt-3 flex gap-2">
              <div className="min-w-0 flex-1">
                <Select aria-label={t('Course to add')} value={pick} onChange={(event) => setPick(event.target.value)} disabled={available.length === 0}>
                  <option value="">{available.length === 0 ? t('All courses added') : t('Select a course to add')}</option>
                  {available.map((course) => (
                    <option key={course.id} value={course.id}>{course.name}</option>
                  ))}
                </Select>
              </div>
              <Button
                disabled={!pick}
                icon={<Plus className="size-4" />}
                onClick={() => {
                  setCourseIds([...courseIds, pick])
                  setPick('')
                }}
              >
                {t('Add')}
              </Button>
            </div>
          </fieldset>
        </DialogBody>
        <DialogFooter>
          <Button onClick={onClose} disabled={save.isPending}>{t('Cancel')}</Button>
          <Button type="submit" variant="primary" loading={save.isPending}>{track ? t('Save changes') : t('Create track')}</Button>
        </DialogFooter>
      </DialogForm>
    </Dialog>
  )
}
