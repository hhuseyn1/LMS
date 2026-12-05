import { useState } from 'react'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { BookCheck, Download, Eye, Upload } from 'lucide-react'
import { homeworkApi } from '@/api/homework'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { Dialog, DialogBody, DialogFooter, DialogForm } from '@/components/ui/Dialog'
import { DescriptionList } from '@/components/ui/DescriptionList'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorState } from '@/components/ui/ErrorState'
import { Field } from '@/components/ui/Field'
import { FileInput } from '@/components/ui/FileInput'
import { Textarea } from '@/components/ui/controls'
import { PageHeader } from '@/components/ui/PageHeader'
import { Pagination } from '@/components/ui/Pagination'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { Section } from '@/components/ui/Section'
import { SegmentedControl } from '@/components/ui/SegmentedControl'
import { useAppMutation } from '@/hooks/useAppMutation'
import { useTableState } from '@/hooks/useTableState'
import { LIMITS } from '@/lib/config'
import { describeDeadline, formatDate, formatDateTime } from '@/lib/dates'
import { SubmissionStatus } from '@/types/enums'
import type { Homework } from '@/types/models'
import { SubmissionStatusBadge } from './status'
import { t } from '@/i18n'
import { MAX_LENGTH } from '@/lib/validation'

type Filter = 'all' | 'pending'

export default function StudentHomeworkPage() {
  const table = useTableState({ pageSize: 20 })
  const [filter, setFilter] = useState<Filter>('all')
  const [submitting, setSubmitting] = useState<Homework | null>(null)
  const [viewing, setViewing] = useState<Homework | null>(null)

  const query = useQuery({
    queryKey: ['homework', 'mine', table.params.skip, table.params.take, filter],
    queryFn: () => homeworkApi.mine({ skip: table.params.skip, take: table.params.take, pendingOnly: filter === 'pending' ? true : undefined }),
    placeholderData: keepPreviousData,
  })

  const download = useAppMutation((homework: Homework) => homeworkApi.downloadTask(homework.id, homework.fileName ?? `${homework.title}`))

  const columns: Column<Homework>[] = [
    {
      key: 'title',
      header: t('Homework'),
      cell: (homework) => (
        <span>
          <span className="font-medium text-ink">{homework.title}</span>
          <span className="block text-xs font-normal text-ink-3">{[homework.groupName, homework.createdByTeacherName].filter(Boolean).join(' · ')}</span>
          {homework.comment && <span className="mt-1 line-clamp-2 block max-w-md text-[13px] font-normal text-ink-2">{homework.comment}</span>}
        </span>
      ),
    },
    {
      key: 'deadline',
      header: t('Deadline'),
      cell: (homework) => {
        const countdown = describeDeadline(homework.deadline)
        return (
          <span>
            {formatDate(homework.deadline)}
            {!homework.isSubmitted && (
              <span className={`block text-xs ${homework.isExpired ? 'text-danger' : countdown.tone === 'soon' ? 'text-warning' : 'text-ink-3'}`}>
                {homework.isExpired ? t('Overdue') : countdown.label}
              </span>
            )}
          </span>
        )
      },
    },
    {
      key: 'status',
      header: t('Status'),
      cell: (homework) =>
        homework.isSubmitted && homework.mySubmissionStatus !== null ? (
          <SubmissionStatusBadge status={homework.mySubmissionStatus} />
        ) : homework.isExpired ? (
          <Badge tone="danger" dot>{t('Missed')}</Badge>
        ) : (
          <Badge dot>{t('To do')}</Badge>
        ),
    },
    {
      key: 'grade',
      header: t('Grade'),
      cell: (homework) =>
        homework.myGrade === null ? (
          <span className="text-ink-4">—</span>
        ) : (
          <span>
            <span className="text-base font-semibold text-ink">{homework.myGrade}</span>
            <span className="text-ink-3"> / {LIMITS.maxMark}</span>
          </span>
        ),
    },
    {
      key: 'actions',
      header: t('Actions'),
      srOnlyHeader: true,
      align: 'right',
      mobile: 'footer',
      cell: (homework) => {
        const status = homework.mySubmissionStatus
        // New work until the deadline; rejected or graded work can be sent again at any time.
        const canSubmit = !homework.isSubmitted || status === SubmissionStatus.Rejected || status === SubmissionStatus.Graded
        const allowed = !homework.isExpired || status === SubmissionStatus.Rejected || status === SubmissionStatus.Graded
        return (
          <span className="flex flex-wrap justify-end gap-2">
            <Button size="sm" icon={<Download className="size-3.5" />} loading={download.isPending && download.variables?.id === homework.id} onClick={() => download.mutate(homework)}>
              {t('Task')}
            </Button>
            {homework.isSubmitted && (
              <Button size="sm" icon={<Eye className="size-3.5" />} onClick={() => setViewing(homework)}>
                {t('My work')}
              </Button>
            )}
            {canSubmit && allowed && (
              <Button size="sm" variant="primary" icon={<Upload className="size-3.5" />} onClick={() => setSubmitting(homework)}>
                {status === SubmissionStatus.Rejected ? t('Submit again') : status === SubmissionStatus.Graded ? t('Resubmit') : t('Submit')}
              </Button>
            )}
          </span>
        )
      },
    },
  ]

  return (
    <>
      <PageHeader
        title={t('Homework')}
        description={t('Tasks from your teachers. Download the task, submit your work and track the grade.')}
        actions={
          <SegmentedControl
            label={t('Show')}
            value={filter}
            onChange={(value) => {
              setFilter(value)
              table.resetPage()
            }}
            options={[
              { value: 'all', label: t('All') },
              { value: 'pending', label: t('To do') },
            ]}
          />
        }
      />
      <Section flush>
        {query.isError ? (
          <ErrorState error={query.error} onRetry={() => void query.refetch()} />
        ) : (
          <>
            <DataTable
              caption={t('Your homework')}
              columns={columns}
              rows={query.data ? [...query.data.items] : []}
              getKey={(homework) => homework.id}
              loading={query.isPending}
              empty={<EmptyState icon={BookCheck} title={filter === 'pending' ? t('Nothing left to do') : t('No homework yet')} description={filter === 'pending' ? t('You have no open tasks.') : t('Tasks from your teachers will appear here.')} />}
            />
            <Pagination page={table.page} pageSize={table.pageSize} total={query.data?.count ?? 0} onPageChange={table.setPage} onPageSizeChange={table.setPageSize} pageSizes={[10, 20, 30]} />
          </>
        )}
      </Section>

      <SubmitDialog homework={submitting} onClose={() => setSubmitting(null)} />
      <SubmissionDialog homework={viewing} onClose={() => setViewing(null)} />
    </>
  )
}

function SubmitDialog({ homework, onClose }: { homework: Homework | null; onClose: () => void }) {
  const [file, setFile] = useState<File | null>(null)
  const [note, setNote] = useState('')
  const [previous, setPrevious] = useState<Homework | null>(null)
  if (homework !== previous) {
    setPrevious(homework)
    setFile(null)
    setNote('')
  }

  const submit = useAppMutation(() => homeworkApi.submit(homework!.id, file!, note), {
    success: t('Homework submitted.'),
    invalidate: [['homework']],
    onSuccess: onClose,
  })

  return (
    <Dialog open={homework !== null} onClose={onClose} dismissible={!submit.isPending} title={t('Submit homework')} description={homework?.title} size="md">
      <DialogForm
        onSubmit={(event) => {
          event.preventDefault()
          if (file) submit.mutate()
        }}
      >
        <DialogBody className="space-y-4">
          <Field label={t('File')} required>
            <FileInput file={file} onChange={setFile} disabled={submit.isPending} />
          </Field>
          <Field label={t('Note to your teacher')} hint={t('Optional.')}>
            <Textarea rows={3} maxLength={MAX_LENGTH.teacherNote} value={note} onChange={(event) => setNote(event.target.value)} />
          </Field>
        </DialogBody>
        <DialogFooter>
          <Button onClick={onClose} disabled={submit.isPending}>{t('Cancel')}</Button>
          <Button type="submit" variant="primary" disabled={!file} loading={submit.isPending}>{t('Send')}</Button>
        </DialogFooter>
      </DialogForm>
    </Dialog>
  )
}

function SubmissionDialog({ homework, onClose }: { homework: Homework | null; onClose: () => void }) {
  const query = useQuery({
    queryKey: ['homework', 'my-submission', homework?.id],
    queryFn: () => homeworkApi.mySubmission(homework!.id),
    enabled: homework !== null,
  })
  const download = useAppMutation(() => homeworkApi.downloadMySubmission(homework!.id, query.data?.fileName ?? 'submission'))

  return (
    <Dialog open={homework !== null} onClose={onClose} title={t('My submission')} description={homework?.title} size="md">
      <DialogBody>
        <QueryBoundary query={query} loading={<p className="py-6 text-center text-[13px] text-ink-3">{t('Loading…')}</p>}>
          {(submission) =>
            submission ? (
              <div className="space-y-4">
                <DescriptionList
                  columns={1}
                  items={[
                    { label: t('Status'), value: <SubmissionStatusBadge status={submission.status} /> },
                    { label: t('Submitted'), value: formatDateTime(submission.created) },
                    { label: t('File'), value: submission.fileName },
                    ...(submission.note ? [{ label: t('Your note'), value: submission.note }] : []),
                    ...(submission.point !== null ? [{ label: t('Grade'), value: `${submission.point} / ${LIMITS.maxMark}` }] : []),
                    ...(submission.teacherNote ? [{ label: t('Teacher’s note'), value: submission.teacherNote }] : []),
                    ...(submission.rejectionReason ? [{ label: t('Why it was rejected'), value: <span className="text-danger">{submission.rejectionReason}</span> }] : []),
                  ]}
                />
                <Button icon={<Download className="size-4" />} loading={download.isPending} onClick={() => download.mutate()}>
                  {t('Download my file')}
                </Button>
              </div>
            ) : (
              <p className="text-[13px] text-ink-3">{t('No submission found.')}</p>
            )
          }
        </QueryBoundary>
      </DialogBody>
      <DialogFooter>
        <Button onClick={onClose}>{t('Close')}</Button>
      </DialogFooter>
    </Dialog>
  )
}
