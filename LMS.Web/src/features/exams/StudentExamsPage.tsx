import { useMemo, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { ClipboardList, Download, Trash2, Upload } from 'lucide-react'
import { examsApi } from '@/api/exams'
import { Button } from '@/components/ui/Button'
import { useConfirm } from '@/components/ui/ConfirmProvider'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { Dialog, DialogBody, DialogFooter, DialogForm } from '@/components/ui/Dialog'
import { EmptyState } from '@/components/ui/EmptyState'
import { Field } from '@/components/ui/Field'
import { FileInput } from '@/components/ui/FileInput'
import { PageHeader } from '@/components/ui/PageHeader'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { Section } from '@/components/ui/Section'
import { TableSkeleton } from '@/components/ui/Skeleton'
import { useAppMutation } from '@/hooks/useAppMutation'
import { LIMITS } from '@/lib/config'
import { describeDeadline, formatDate, formatDateTime } from '@/lib/dates'
import type { Exam, ExamSubmission } from '@/types/models'
import { attemptsByExam, examState, ExamStateBadge } from './status'
import { t } from '@/i18n'

interface Row {
  exam: Exam
  attempts: ExamSubmission[]
}

export function StudentExamsPage() {
  const confirm = useConfirm()
  const [submitting, setSubmitting] = useState<Row | null>(null)

  const exams = useQuery({ queryKey: ['exams', 'mine'], queryFn: () => examsApi.forStudent() })
  const submissions = useQuery({ queryKey: ['exams', 'my-submissions'], queryFn: () => examsApi.mySubmissions() })

  const rows = useMemo<Row[]>(() => {
    const attempts = attemptsByExam(submissions.data?.items ?? [])
    return [...(exams.data?.items ?? [])]
      .sort((a, b) => a.deadline.localeCompare(b.deadline))
      .map((exam) => ({ exam, attempts: attempts.get(exam.id) ?? [] }))
  }, [exams.data, submissions.data])

  const download = useAppMutation((exam: Exam) => examsApi.downloadGuide(exam.id, `${exam.title ?? 'exam'}-guide`))
  const remove = useAppMutation((submissionId: string) => examsApi.deleteMySubmission(submissionId), {
    success: t('Submission deleted. You can upload a new file.'),
    invalidate: [['exams']],
  })

  const columns: Column<Row>[] = [
    {
      key: 'exam',
      header: t('Exam'),
      cell: ({ exam }) => <span className="font-medium text-ink">{exam.title}</span>,
    },
    {
      key: 'deadline',
      header: t('Deadline'),
      cell: ({ exam }) => {
        const countdown = describeDeadline(exam.deadline)
        return (
          <span>
            {formatDate(exam.deadline)}
            <span className={`block text-xs ${countdown.tone === 'overdue' ? 'text-ink-3' : countdown.tone === 'soon' ? 'text-warning' : 'text-ink-3'}`}>{countdown.label}</span>
          </span>
        )
      },
    },
    { key: 'status', header: t('Status'), cell: ({ exam, attempts }) => <ExamStateBadge state={examState(exam, attempts.at(-1))} /> },
    {
      key: 'grade',
      header: t('Grade'),
      cell: ({ attempts }) => {
        const grade = attempts.at(-1)?.grade
        return grade === null || grade === undefined ? (
          <span className="text-ink-4">—</span>
        ) : (
          <span>
            <span className="text-base font-semibold text-ink">{grade}</span>
            <span className="text-ink-3"> / {LIMITS.maxMark}</span>
          </span>
        )
      },
    },
    {
      key: 'submission',
      header: t('Your submission'),
      cell: ({ exam, attempts }) => {
        const latest = attempts.at(-1)
        return (
          <span className="block text-[13px]">
            {latest ? (
              <span className="text-ink-2">{t('Attempt')} {latest.attemptNumber} · {formatDateTime(latest.submittedAt)}</span>
            ) : (
              <span className="text-ink-3">{exam.isPastDeadline ? t('Deadline passed, nothing submitted.') : t('Not submitted yet.')}</span>
            )}
            {latest?.teacherNote && <span className="mt-1 block text-ink-3">“{latest.teacherNote}”</span>}
            {attempts.length > 1 && (
              <details className="mt-1 text-xs text-ink-3">
                <summary className="cursor-pointer">{t('{{count}} attempts', { count: attempts.length })}</summary>
                <ul className="mt-1 space-y-0.5">
                  {[...attempts].reverse().map((attempt) => (
                    <li key={attempt.id}>
                      #{attempt.attemptNumber} · {formatDate(attempt.submittedAt)} · {attempt.grade === null ? t('not graded') : `${attempt.grade} / ${LIMITS.maxMark}`}
                    </li>
                  ))}
                </ul>
              </details>
            )}
          </span>
        )
      },
    },
    {
      key: 'actions',
      header: t('Actions'),
      srOnlyHeader: true,
      align: 'right',
      mobile: 'footer',
      cell: (row) => {
        const { exam, attempts } = row
        const latest = attempts.at(-1)
        const graded = latest?.grade !== null && latest?.grade !== undefined
        // Open submissions can be replaced or removed until the deadline; graded work can be retaken.
        const canSubmit = graded || !exam.isPastDeadline
        const canDelete = latest && !graded && !exam.isPastDeadline
        return (
          <span className="flex flex-wrap justify-end gap-2">
            {exam.hasProjectGuide && (
              <Button size="sm" icon={<Download className="size-3.5" />} loading={download.isPending && download.variables?.id === exam.id} onClick={() => download.mutate(exam)}>
                {t('Guide')}
              </Button>
            )}
            {canSubmit && (
              <Button size="sm" variant="primary" icon={<Upload className="size-3.5" />} onClick={() => setSubmitting(row)}>
                {graded ? t('Retake') : latest ? t('Replace') : t('Submit')}
              </Button>
            )}
            {canDelete && latest && (
              <Button
                size="sm"
                variant="danger-outline"
                icon={<Trash2 className="size-3.5" />}
                loading={remove.isPending && remove.variables === latest.id}
                onClick={async () => {
                  const ok = await confirm({
                    title: t('Delete your submission?'),
                    message: t('This can’t be undone. You can upload a new file until the deadline.'),
                    confirmLabel: t('Delete submission'),
                    tone: 'danger',
                  })
                  if (ok) remove.mutate(latest.id)
                }}
              >
                {t('Delete')}
              </Button>
            )}
          </span>
        )
      },
    },
  ]

  return (
    <>
      <PageHeader title={t('Exams')} description={t('Exams assigned to your group. Download the project guide, submit your work and see your grade.')} />
      <Section flush>
        <QueryBoundary
          query={exams}
          loading={<TableSkeleton rows={4} columns={5} />}
          isEmpty={(page) => page.items.length === 0}
          empty={<EmptyState icon={ClipboardList} title={t('No exams yet')} description={t('When your group has an exam it will appear here.')} />}
        >
          {() => <DataTable caption={t('Your exams')} columns={columns} rows={rows} getKey={(row) => row.exam.id} />}
        </QueryBoundary>
      </Section>
      <SubmitDialog row={submitting} onClose={() => setSubmitting(null)} />
    </>
  )
}

function SubmitDialog({ row, onClose }: { row: Row | null; onClose: () => void }) {
  const [file, setFile] = useState<File | null>(null)
  const [prevRow, setPrevRow] = useState<Row | null>(null)
  if (row !== prevRow) {
    setPrevRow(row)
    setFile(null)
  }

  const graded = row?.attempts.at(-1)?.grade !== null && row?.attempts.at(-1)?.grade !== undefined
  const submit = useAppMutation(() => examsApi.submit(row!.exam.id, file!), {
    success: graded ? t('Retake submitted.') : t('Exam file submitted.'),
    invalidate: [['exams']],
    onSuccess: onClose,
  })

  return (
    <Dialog
      open={row !== null}
      onClose={onClose}
      dismissible={!submit.isPending}
      title={graded ? t('Submit a retake') : t('Submit your work')}
      description={row?.exam.title ?? undefined}
      size="sm"
    >
      <DialogForm
        onSubmit={(event) => {
          event.preventDefault()
          if (file) submit.mutate()
        }}
      >
        <DialogBody className="space-y-3">
          <Field label={t('File')} required>
            <FileInput file={file} onChange={setFile} disabled={submit.isPending} />
          </Field>
          {row && row.attempts.length > 0 && !graded && <p className="text-[13px] text-ink-3">{t('Uploading a new file replaces your current submission.')}</p>}
        </DialogBody>
        <DialogFooter>
          <Button onClick={onClose} disabled={submit.isPending}>{t('Cancel')}</Button>
          <Button type="submit" variant="primary" disabled={!file} loading={submit.isPending}>{t('Submit')}</Button>
        </DialogFooter>
      </DialogForm>
    </Dialog>
  )
}
