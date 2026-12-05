import { useEffect, useMemo, useState } from 'react'
import { useForm } from 'react-hook-form'
import { useSearchParams } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { ClipboardList, Download, Plus, Upload } from 'lucide-react'
import { groupsApi } from '@/api/groups'
import { examsApi } from '@/api/exams'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { Dialog, DialogBody, DialogFooter, DialogForm } from '@/components/ui/Dialog'
import { EmptyState } from '@/components/ui/EmptyState'
import { Field } from '@/components/ui/Field'
import { FileInput } from '@/components/ui/FileInput'
import { Input, Select } from '@/components/ui/controls'
import { PageHeader } from '@/components/ui/PageHeader'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { SearchSelect } from '@/components/ui/SearchSelect'
import { Section } from '@/components/ui/Section'
import { ListSkeleton } from '@/components/ui/Skeleton'
import { useRole } from '@/features/auth/AuthProvider'
import { useAppMutation } from '@/hooks/useAppMutation'
import { cn } from '@/lib/cn'
import { describeDeadline, formatDate, inputToDeadline, today, addDays } from '@/lib/dates'
import { Role } from '@/types/enums'
import type { Exam } from '@/types/models'
import { useGroupOption } from '../groups/hooks'
import { SubmissionsPanel } from './SubmissionsPanel'
import { t } from '@/i18n'
import { MAX_LENGTH } from '@/lib/validation'

export function ExamsManagePage() {
  const role = useRole()
  const isTeacher = role === Role.Teacher
  const canCreate = role === Role.Admin || role === Role.Manager
  const [params, setParams] = useSearchParams()
  const groupId = params.get('groupId') ?? ''
  const examId = params.get('examId') ?? ''
  const [creating, setCreating] = useState(false)
  const groupOption = useGroupOption(isTeacher ? '' : groupId)

  function select(next: { groupId?: string; examId?: string }) {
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

  const teacherGroups = useQuery({
    queryKey: ['groups', 'teaching', 'all'],
    queryFn: () => groupsApi.teaching({ take: 30 }).then((page) => page.items),
    enabled: isTeacher,
  })

  const exams = useQuery({
    queryKey: ['exams', 'group', groupId],
    queryFn: () => examsApi.byGroup(groupId),
    enabled: Boolean(groupId),
  })

  const selected = useMemo(() => exams.data?.items.find((exam) => exam.id === examId), [exams.data, examId])

  return (
    <>
      <PageHeader
        title={t('Exams')}
        description={isTeacher ? t('Upload project guides and grade your students’ submissions.') : t('Exams by group, with each student’s submissions.')}
        actions={
          canCreate && (
            <Button variant="primary" icon={<Plus className="size-4" />} onClick={() => setCreating(true)}>
              {t('New exam')}
            </Button>
          )
        }
      />

      <div className="mb-5 max-w-md">
        <Field label={t('Group')}>
          {isTeacher ? (
            <Select value={groupId} onChange={(event) => select({ groupId: event.target.value, examId: '' })}>
              <option value="">{teacherGroups.isPending ? t('Loading…') : t('Select a group')}</option>
              {teacherGroups.data?.map((group) => (
                <option key={group.id} value={group.id}>{group.name}</option>
              ))}
            </Select>
          ) : (
            <SearchSelect
              value={groupId}
              onChange={(id) => select({ groupId: id, examId: '' })}
              queryKey="groups:exams"
              searchLabel={t('Groups')}
              placeholder={t('Select a group')}
              search={(term) => groupsApi.list({ take: 30, filterBy: 'Name', filterValue: term }).then((page) => page.items)}
              getId={(group) => group.id}
              getLabel={(group) => group.name ?? t('Unnamed group')}
              selected={groupOption}
            />
          )}
        </Field>
      </div>

      {!groupId ? (
        <Section>
          <EmptyState icon={ClipboardList} title={t('Choose a group')} description={t('Pick a group above to see its exams.')} />
        </Section>
      ) : (
        <div className="grid items-start gap-6 lg:grid-cols-[22rem_minmax(0,1fr)]">
          <Section title={t('Exams')} flush>
            <QueryBoundary
              query={exams}
              loading={<div className="p-5"><ListSkeleton rows={3} /></div>}
              isEmpty={(page) => page.items.length === 0}
              empty={<EmptyState icon={ClipboardList} title={t('No exams for this group')} description={canCreate ? t('Create the first exam for this group.') : t('Exams are created by administrators and managers.')} />}
            >
              {(page) => (
                <ul className="divide-y divide-line">
                  {page.items.map((exam) => {
                    const countdown = describeDeadline(exam.deadline)
                    const active = exam.id === examId
                    return (
                      <li key={exam.id}>
                        <button
                          type="button"
                          aria-current={active || undefined}
                          onClick={() => select({ examId: exam.id })}
                          className={cn('block w-full px-4 py-3 text-left hover:bg-canvas/70 sm:px-5', active && 'bg-brand-50 hover:bg-brand-50')}
                        >
                          <span className="flex items-start justify-between gap-3">
                            <span className="min-w-0 text-sm font-medium text-ink">{exam.title}</span>
                            {exam.hasProjectGuide && <Badge tone="brand">{t('Guide')}</Badge>}
                          </span>
                          <span className={cn('mt-0.5 block text-xs', countdown.tone === 'overdue' ? 'text-ink-3' : countdown.tone === 'soon' ? 'text-warning' : 'text-ink-3')}>
                            {t('Deadline')} {formatDate(exam.deadline)} · {countdown.label}
                          </span>
                        </button>
                      </li>
                    )
                  })}
                </ul>
              )}
            </QueryBoundary>
          </Section>

          {selected ? (
            <ExamDetail exam={selected} canUploadGuide={isTeacher} canGrade={isTeacher} />
          ) : (
            exams.data &&
            exams.data.items.length > 0 && (
              <Section>
                <EmptyState icon={ClipboardList} title={t('Select an exam')} description={t('Choose an exam on the left to see its submissions.')} />
              </Section>
            )
          )}
        </div>
      )}

      <CreateExamDialog open={creating} onClose={() => setCreating(false)} defaultGroupId={groupId} onCreated={(id) => select({ groupId: id, examId: '' })} />
    </>
  )
}

function ExamDetail({ exam, canUploadGuide, canGrade }: { exam: Exam; canUploadGuide: boolean; canGrade: boolean }) {
  const [uploading, setUploading] = useState(false)
  const download = useAppMutation(() => examsApi.downloadGuide(exam.id, `${exam.title ?? 'exam'}-guide`))

  return (
    <div className="space-y-6">
      <Section
        title={exam.title ?? t('Exam')}
        description={t('Deadline {{value}}', { value: formatDate(exam.deadline) })}
        actions={
          <>
            {exam.hasProjectGuide && (
              <Button size="sm" icon={<Download className="size-3.5" />} loading={download.isPending} onClick={() => download.mutate()}>
                {t('Download guide')}
              </Button>
            )}
            {canUploadGuide && (
              <Button size="sm" icon={<Upload className="size-3.5" />} onClick={() => setUploading(true)}>
                {exam.hasProjectGuide ? t('Replace guide') : t('Upload guide')}
              </Button>
            )}
          </>
        }
      >
        <p className="text-[13px] text-ink-3">
          {exam.hasProjectGuide ? t('Students can download the project guide.') : t('No project guide has been uploaded yet.')}
        </p>
      </Section>

      <SubmissionsPanel exam={exam} canGrade={canGrade} />

      <GuideDialog exam={uploading ? exam : null} onClose={() => setUploading(false)} />
    </div>
  )
}

function GuideDialog({ exam, onClose }: { exam: Exam | null; onClose: () => void }) {
  const [file, setFile] = useState<File | null>(null)

  useEffect(() => {
    if (exam) setFile(null)
  }, [exam])

  const upload = useAppMutation(() => examsApi.uploadGuide(exam!.id, file!), {
    success: t('Project guide uploaded.'),
    invalidate: [['exams']],
    onSuccess: onClose,
  })

  return (
    <Dialog open={exam !== null} onClose={onClose} dismissible={!upload.isPending} title={t('Upload project guide')} description={exam?.title ?? undefined} size="sm">
      <DialogForm
        onSubmit={(event) => {
          event.preventDefault()
          if (file) upload.mutate()
        }}
      >
        <DialogBody>
          <Field label={t('Guide file')} required>
            <FileInput file={file} onChange={setFile} disabled={upload.isPending} />
          </Field>
        </DialogBody>
        <DialogFooter>
          <Button onClick={onClose} disabled={upload.isPending}>{t('Cancel')}</Button>
          <Button type="submit" variant="primary" disabled={!file} loading={upload.isPending}>{t('Upload')}</Button>
        </DialogFooter>
      </DialogForm>
    </Dialog>
  )
}

interface CreateValues {
  title: string
  groupId: string
  deadline: string
}

function CreateExamDialog({ open, onClose, defaultGroupId, onCreated }: { open: boolean; onClose: () => void; defaultGroupId: string; onCreated: (groupId: string) => void }) {
  const { register, handleSubmit, reset, setValue, watch, formState } = useForm<CreateValues>({
    defaultValues: { title: '', groupId: '', deadline: addDays(today(), 7) },
  })
  const groupId = watch('groupId')
  const groupOption = useGroupOption(groupId)

  useEffect(() => {
    if (open) reset({ title: '', groupId: defaultGroupId, deadline: addDays(today(), 7) })
  }, [open, defaultGroupId, reset])

  useEffect(() => {
    register('groupId', { required: t('Choose a group.') })
  }, [register])

  const create = useAppMutation(
    (values: CreateValues) => examsApi.create({ title: values.title.trim(), groupId: values.groupId, deadline: inputToDeadline(values.deadline) }),
    {
      success: t('Exam created.'),
      invalidate: [['exams']],
      onSuccess: (_, values) => {
        onCreated(values.groupId)
        onClose()
      },
    },
  )

  return (
    <Dialog open={open} onClose={onClose} dismissible={!create.isPending} title={t('New exam')} size="sm">
      <DialogForm onSubmit={handleSubmit((values) => create.mutate(values))}>
        <DialogBody className="space-y-4">
          <Field label={t('Title')} required error={formState.errors.title?.message}>
            <Input autoFocus autoComplete="off" maxLength={MAX_LENGTH.title} {...register('title', { validate: (value) => value.trim().length > 0 || t('Enter a title.') })} />
          </Field>
          <Field label={t('Group')} required error={formState.errors.groupId?.message}>
            <SearchSelect
              value={groupId}
              onChange={(id) => setValue('groupId', id, { shouldValidate: true })}
              queryKey="groups:new-exam"
              searchLabel={t('Groups')}
              placeholder={t('Select a group')}
              search={(term) => groupsApi.list({ take: 30, filterBy: 'Name', filterValue: term }).then((page) => page.items)}
              getId={(group) => group.id}
              getLabel={(group) => group.name ?? t('Unnamed group')}
              selected={groupOption}
            />
          </Field>
          <Field label={t('Deadline')} required error={formState.errors.deadline?.message} hint={t('Students can submit until the end of this day.')}>
            <Input type="date" {...register('deadline', { required: t('Choose a deadline.') })} />
          </Field>
        </DialogBody>
        <DialogFooter>
          <Button onClick={onClose} disabled={create.isPending}>{t('Cancel')}</Button>
          <Button type="submit" variant="primary" loading={create.isPending}>{t('Create exam')}</Button>
        </DialogFooter>
      </DialogForm>
    </Dialog>
  )
}
