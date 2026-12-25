import { useEffect, useState } from 'react'
import { useParams } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { Ban, Download, FileCheck2, Star, Trash2 } from 'lucide-react'
import { homeworkApi } from '@/api/homework'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { useConfirm } from '@/components/ui/ConfirmProvider'
import { DescriptionList } from '@/components/ui/DescriptionList'
import { Dialog, DialogBody, DialogFooter, DialogForm } from '@/components/ui/Dialog'
import { EmptyState } from '@/components/ui/EmptyState'
import { Field } from '@/components/ui/Field'
import { Select, Textarea } from '@/components/ui/controls'
import { PageHeader } from '@/components/ui/PageHeader'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { Section } from '@/components/ui/Section'
import { useRole } from '@/features/auth/AuthProvider'
import { useAppMutation } from '@/hooks/useAppMutation'
import { LIMITS } from '@/lib/config'
import { formatDate, formatDateTime } from '@/lib/dates'
import { Role, SubmissionStatus } from '@/types/enums'
import type { HomeworkSubmission } from '@/types/models'
import { SubmissionStatusBadge } from './status'
import { t } from '@/i18n'
import { NumberInput } from '@/components/ui/NumberInput'
import { MAX_LENGTH, parseNumber } from '@/lib/validation'

export default function HomeworkDetailPage() {
  const { homeworkId = '' } = useParams()
  const role = useRole()
  const [filter, setFilter] = useState('')
  const [grading, setGrading] = useState<HomeworkSubmission | null>(null)
  const [rejecting, setRejecting] = useState<HomeworkSubmission | null>(null)
  const confirm = useConfirm()

  const query = useQuery({ queryKey: ['homework', 'detail', homeworkId], queryFn: () => homeworkApi.get(homeworkId) })

  const downloadTask = useAppMutation(() => homeworkApi.downloadTask(homeworkId, query.data?.fileName ?? query.data?.title ?? 'homework'))
  const downloadSubmission = useAppMutation((submission: HomeworkSubmission) =>
    homeworkApi.downloadSubmission(submission.id, submission.fileName ?? `${submission.studentName}-${submission.studentSurname}`),
  )
  const removeSubmission = useAppMutation((submission: HomeworkSubmission) => homeworkApi.removeSubmission(submission.id), {
    success: t('Submission deleted.'),
    invalidate: [['homework']],
  })

  const canDeleteSubmissions = role === Role.Admin || role === Role.Manager
  const backTo = role === Role.Teacher ? '/homework' : '/dashboard'

  return (
    <QueryBoundary query={query}>
      {(homework) => {
        const submissions = homework.submissions.filter((submission) => filter === '' || submission.status === Number(filter))
        const count = (status: SubmissionStatus) => homework.submissions.filter((submission) => submission.status === status).length
        return (
          <>
            <PageHeader
              breadcrumbs={[{ label: role === Role.Teacher ? t('Homework') : t('Dashboard'), to: backTo }, { label: homework.title ?? t('Homework') }]}
              title={homework.title ?? t('Homework')}
              meta={homework.isExpired ? <Badge>{t('Ended')}</Badge> : <Badge tone="success" dot>{t('Active')}</Badge>}
              description={homework.groupName ?? undefined}
              actions={
                homework.hasFile && (
                  <Button icon={<Download className="size-4" />} loading={downloadTask.isPending} onClick={() => downloadTask.mutate()}>
                    {t('Download task')}
                  </Button>
                )
              }
            />

            <div className="space-y-6">
              <Section title={t('Details')}>
                <DescriptionList
                  columns={3}
                  items={[
                    { label: t('Deadline'), value: formatDate(homework.deadline) },
                    { label: t('Created by'), value: homework.createdByTeacherName },
                    { label: t('Created'), value: formatDate(homework.created) },
                    { label: t('File'), value: homework.fileName },
                    ...(homework.lessonDate ? [{ label: t('Lesson'), value: formatDate(homework.lessonDate) }] : []),
                    ...(homework.comment ? [{ label: t('Instructions'), value: <span className="whitespace-pre-wrap">{homework.comment}</span> }] : []),
                  ]}
                />
              </Section>

              <Section
                flush
                title={t('Submissions')}
                description={t('{{length}} of {{totalStudentsInGroup}} students have submitted · {{value}} graded · {{value2}} to review · {{value3}} rejected', { length: homework.submissions.length, totalStudentsInGroup: homework.totalStudentsInGroup, value: count(SubmissionStatus.Graded), value2: count(SubmissionStatus.Pending), value3: count(SubmissionStatus.Rejected) })}
                actions={
                  <div className="w-40">
                    <Select aria-label={t('Filter by status')} value={filter} onChange={(event) => setFilter(event.target.value)}>
                      <option value="">{t('All statuses')}</option>
                      <option value={SubmissionStatus.Pending}>{t('To review')}</option>
                      <option value={SubmissionStatus.Graded}>{t('Graded')}</option>
                      <option value={SubmissionStatus.Rejected}>{t('Rejected')}</option>
                    </Select>
                  </div>
                }
              >
                {submissions.length === 0 ? (
                  <EmptyState icon={FileCheck2} title={filter ? t('No submissions with this status') : t('Nothing submitted yet')} description={filter ? undefined : t('Student work appears here as it comes in.')} />
                ) : (
                  <ul className="divide-y divide-line">
                    {submissions.map((submission) => (
                      <li key={submission.id} className="px-4 py-4 sm:px-5">
                        <div className="flex flex-wrap items-start justify-between gap-3">
                          <div className="min-w-0">
                            <p className="text-sm font-medium text-ink">{[submission.studentName, submission.studentSurname].filter(Boolean).join(' ')}</p>
                            <p className="mt-0.5 flex flex-wrap items-center gap-2 text-xs text-ink-3">
                              {t('Submitted')} {formatDateTime(submission.created)}
                              <SubmissionStatusBadge status={submission.status} />
                              {submission.point !== null && <Badge tone="brand">{submission.point} / {LIMITS.maxMark}</Badge>}
                            </p>
                            {submission.note && <p className="mt-2 text-[13px] text-ink-2">“{submission.note}”</p>}
                            {submission.teacherNote && <p className="mt-1 text-[13px] text-ink-3">{t('Your note:')} {submission.teacherNote}</p>}
                            {submission.rejectionReason && <p className="mt-1 text-[13px] text-danger">{t('Rejected:')} {submission.rejectionReason}</p>}
                          </div>
                          <div className="flex flex-wrap gap-2">
                            <Button size="sm" icon={<Download className="size-3.5" />} loading={downloadSubmission.isPending && downloadSubmission.variables?.id === submission.id} onClick={() => downloadSubmission.mutate(submission)}>
                              {t('File')}
                            </Button>
                            <Button size="sm" variant="primary" icon={<Star className="size-3.5" />} onClick={() => setGrading(submission)}>
                              {submission.status === SubmissionStatus.Graded ? t('Regrade') : t('Grade')}
                            </Button>
                            <Button size="sm" icon={<Ban className="size-3.5" />} onClick={() => setRejecting(submission)}>
                              {t('Reject')}
                            </Button>
                            {canDeleteSubmissions && (
                              <Button
                                size="sm"
                                variant="danger-outline"
                                icon={<Trash2 className="size-3.5" />}
                                loading={removeSubmission.isPending && removeSubmission.variables?.id === submission.id}
                                onClick={async () => {
                                  const ok = await confirm({
                                    title: t('Delete this submission?'),
                                    message: t('The student’s file and grade are removed. This cannot be undone.'),
                                    confirmLabel: t('Delete submission'),
                                    tone: 'danger',
                                  })
                                  if (ok) removeSubmission.mutate(submission)
                                }}
                              >
                                {t('Delete')}
                              </Button>
                            )}
                          </div>
                        </div>
                      </li>
                    ))}
                  </ul>
                )}
              </Section>
            </div>

            <GradeDialog submission={grading} onClose={() => setGrading(null)} />
            <RejectDialog submission={rejecting} onClose={() => setRejecting(null)} />
          </>
        )
      }}
    </QueryBoundary>
  )
}

function GradeDialog({ submission, onClose }: { submission: HomeworkSubmission | null; onClose: () => void }) {
  const [point, setPoint] = useState('')
  const [note, setNote] = useState('')
  const [touched, setTouched] = useState(false)

  useEffect(() => {
    if (submission) {
      setPoint(submission.point === null ? '' : String(submission.point))
      setNote(submission.teacherNote ?? '')
      setTouched(false)
    }
  }, [submission])

  const value = parseNumber(point)
  const invalid = value === null || Number.isNaN(value) || value < LIMITS.minMark || value > LIMITS.maxMark

  const grade = useAppMutation(() => homeworkApi.grade(submission!.id, value as number, note.trim() || null), {
    success: t('Grade saved.'),
    invalidate: [['homework'], ['watchlist'], ['scoreboard']],
    onSuccess: onClose,
  })

  return (
    <Dialog open={submission !== null} onClose={onClose} dismissible={!grade.isPending} title={t('Grade submission')} description={submission ? [submission.studentName, submission.studentSurname].filter(Boolean).join(' ') : undefined} size="sm">
      <DialogForm
        onSubmit={(event) => {
          event.preventDefault()
          setTouched(true)
          if (!invalid) grade.mutate()
        }}
      >
        <DialogBody className="space-y-4">
          <Field label={t('Grade ({{minMark}}–{{maxMark}})', { minMark: LIMITS.minMark, maxMark: LIMITS.maxMark })} required error={touched && invalid ? t('Enter a whole number from {{minMark}} to {{maxMark}}.', { minMark: LIMITS.minMark, maxMark: LIMITS.maxMark }) : undefined}>
            <NumberInput maxLength={2} autoFocus value={point} onChange={(event) => setPoint(event.target.value)} />
          </Field>
          <Field label={t('Note to the student')} hint={t('Optional.')}>
            <Textarea rows={3} maxLength={MAX_LENGTH.teacherNote} value={note} onChange={(event) => setNote(event.target.value)} />
          </Field>
        </DialogBody>
        <DialogFooter>
          <Button onClick={onClose} disabled={grade.isPending}>{t('Cancel')}</Button>
          <Button type="submit" variant="primary" loading={grade.isPending}>{t('Save grade')}</Button>
        </DialogFooter>
      </DialogForm>
    </Dialog>
  )
}

function RejectDialog({ submission, onClose }: { submission: HomeworkSubmission | null; onClose: () => void }) {
  const [reason, setReason] = useState('')

  useEffect(() => {
    if (submission) setReason(submission.rejectionReason ?? '')
  }, [submission])

  const reject = useAppMutation(() => homeworkApi.reject(submission!.id, reason.trim() || null), {
    success: t('Submission rejected. The student can submit again.'),
    invalidate: [['homework']],
    onSuccess: onClose,
  })

  return (
    <Dialog open={submission !== null} onClose={onClose} dismissible={!reject.isPending} title={t('Reject submission')} description={submission ? [submission.studentName, submission.studentSurname].filter(Boolean).join(' ') : undefined} size="sm">
      <DialogForm
        onSubmit={(event) => {
          event.preventDefault()
          reject.mutate()
        }}
      >
        <DialogBody>
          <Field label={t('Reason')} hint={t('Optional. The student sees this and can submit again.')}>
            <Textarea rows={3} maxLength={MAX_LENGTH.rejectionReason} autoFocus value={reason} onChange={(event) => setReason(event.target.value)} placeholder={t('What needs to change?')} />
          </Field>
        </DialogBody>
        <DialogFooter>
          <Button onClick={onClose} disabled={reject.isPending}>{t('Cancel')}</Button>
          <Button type="submit" variant="danger" loading={reject.isPending}>{t('Reject')}</Button>
        </DialogFooter>
      </DialogForm>
    </Dialog>
  )
}
