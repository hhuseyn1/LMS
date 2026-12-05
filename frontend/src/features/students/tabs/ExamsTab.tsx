import { useMemo } from 'react'
import { useQuery } from '@tanstack/react-query'
import { ClipboardList, Download, RotateCcw } from 'lucide-react'
import { examsApi } from '@/api/exams'
import { Alert } from '@/components/ui/Alert'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { useConfirm } from '@/components/ui/ConfirmProvider'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { EmptyState } from '@/components/ui/EmptyState'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { Section } from '@/components/ui/Section'
import { TableSkeleton } from '@/components/ui/Skeleton'
import { useAppMutation } from '@/hooks/useAppMutation'
import { formatDate, formatDateTime } from '@/lib/dates'
import type { Exam, ExamSubmission, Student } from '@/types/models'
import { attemptsByExam, examState, ExamStateBadge } from '../../exams/status'
import { t } from '@/i18n'

interface Row {
  exam: Exam
  attempts: ExamSubmission[]
}

export function ExamsTab({ student, isAdmin }: { student: Student; isAdmin: boolean }) {
  const confirm = useConfirm()
  const groupId = student.groupId

  const exams = useQuery({
    queryKey: ['exams', 'group', groupId],
    queryFn: () => examsApi.byGroup(groupId!),
    enabled: Boolean(groupId),
  })
  const submissions = useQuery({
    queryKey: ['exams', 'student-submissions', student.id],
    queryFn: () => examsApi.submissionsOfStudent(student.id),
  })

  const rows = useMemo<Row[]>(() => {
    const attempts = attemptsByExam(submissions.data?.items ?? [])
    return [...(exams.data?.items ?? [])]
      .sort((a, b) => a.deadline.localeCompare(b.deadline))
      .map((exam) => ({ exam, attempts: attempts.get(exam.id) ?? [] }))
  }, [exams.data, submissions.data])

  const download = useAppMutation((exam: Exam) => examsApi.downloadGuide(exam.id, `${exam.title ?? 'exam'}-guide`))
  const reset = useAppMutation((submissionId: string) => examsApi.resetSubmission(submissionId), {
    success: t('All attempts deleted. The student can submit again.'),
    invalidate: [['exams']],
  })

  const columns: Column<Row>[] = [
    { key: 'title', header: t('Exam'), cell: ({ exam }) => <span className="font-medium text-ink">{exam.title}</span> },
    { key: 'deadline', header: t('Deadline'), cell: ({ exam }) => formatDate(exam.deadline) },
    {
      key: 'status',
      header: t('Status'),
      cell: ({ exam, attempts }) => {
        const latest = attempts.at(-1)
        return (
          <span className="flex flex-wrap items-center gap-2">
            <ExamStateBadge state={examState(exam, latest)} />
            {latest && <span className="text-xs text-ink-3">{t('Attempt')} {latest.attemptNumber} · {formatDateTime(latest.submittedAt)}</span>}
          </span>
        )
      },
    },
    {
      key: 'grade',
      header: t('Grade'),
      cell: ({ attempts }) => {
        const grade = attempts.at(-1)?.grade
        return grade === null || grade === undefined ? <span className="text-ink-4">—</span> : <Badge tone="brand">{grade}</Badge>
      },
    },
    {
      key: 'actions',
      header: t('Actions'),
      align: 'right',
      mobile: 'footer',
      cell: ({ exam, attempts }) => (
        <span className="relative z-10 flex justify-end gap-2">
          {exam.hasProjectGuide && (
            <Button size="sm" icon={<Download className="size-3.5" />} loading={download.isPending && download.variables?.id === exam.id} onClick={() => download.mutate(exam)}>
              {t('Guide')}
            </Button>
          )}
          {isAdmin && attempts.length > 0 && (
            <Button
              size="sm"
              variant="danger-outline"
              icon={<RotateCcw className="size-3.5" />}
              onClick={async () => {
                const ok = await confirm({
                  title: t('Delete all attempts?'),
                  message:
                    t('This permanently deletes every attempt this student made for the exam, including grades. It cannot be undone. Students can already retake an exam by submitting again after being graded.'),
                  confirmLabel: t('Delete all attempts'),
                  tone: 'danger',
                })
                if (ok) reset.mutate(attempts[0].id)
              }}
            >
              {t('Reset')}
            </Button>
          )}
        </span>
      ),
    },
  ]

  if (!groupId) {
    return <Alert tone="info">{t('Exams are assigned to groups. Add this student to a group to see their exams.')}</Alert>
  }

  return (
    <Section title={t('Exams')} description={t('Read-only view of this student’s exams and submissions.')} flush>
      <QueryBoundary
        query={exams}
        loading={<TableSkeleton rows={4} columns={4} />}
        isEmpty={(page) => page.items.length === 0}
        empty={<EmptyState icon={ClipboardList} title={t('No exams for this group yet')} />}
      >
        {() => <DataTable caption={t('Student exams')} columns={columns} rows={rows} getKey={(row) => row.exam.id} />}
      </QueryBoundary>
    </Section>
  )
}
