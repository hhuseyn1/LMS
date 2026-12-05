import { useQuery } from '@tanstack/react-query'
import { Download, GraduationCap, MessageSquareText } from 'lucide-react'
import { paymentsApi } from '@/api/payments'
import { studentsApi } from '@/api/people'
import { Alert } from '@/components/ui/Alert'
import { Avatar } from '@/components/ui/Avatar'
import { Button } from '@/components/ui/Button'
import { useConfirm } from '@/components/ui/ConfirmProvider'
import { EmptyState } from '@/components/ui/EmptyState'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { Section } from '@/components/ui/Section'
import { ListSkeleton } from '@/components/ui/Skeleton'
import { useAppMutation } from '@/hooks/useAppMutation'
import { formatDate, formatDateTime } from '@/lib/dates'
import { summarize } from '../../payments/shared'
import type { Student } from '@/types/models'
import { t } from '@/i18n'

export function AdministrationTab({ student }: { student: Student }) {
  const confirm = useConfirm()
  const schedules = useQuery({ queryKey: ['students', 'schedules', student.id], queryFn: () => paymentsApi.schedules(student.id) })
  const comments = useQuery({ queryKey: ['students', 'comments', student.id], queryFn: () => studentsApi.comments(student.id) })

  const hasUnpaid = schedules.data?.some((schedule) => summarize(schedule).hasUnpaid) ?? false
  const graduated = Boolean(student.graduatedAt)

  const graduate = useAppMutation(() => studentsApi.recordGraduation(student.id), {
    success: t('Graduation recorded.'),
    invalidate: [['students']],
  })
  const transcript = useAppMutation(() => studentsApi.downloadTranscript(student.id, `Transcript_${student.name}_${student.surname}.pdf`), {
    success: t('Transcript download started.'),
  })

  return (
    <div className="grid gap-6 lg:grid-cols-2">
      <Section title={t('Graduation & transcript')} className="self-start">
        <div className="space-y-4">
          {graduated ? (
            <Alert tone="success" title={t('Graduated')}>{t('Graduation was recorded on')} {formatDate(student.graduatedAt)}.</Alert>
          ) : (
            <p className="text-[13px] text-ink-3">
              {t('Recording graduation snapshots the student’s completed courses and grades. It is only possible once every installment is paid.')}
            </p>
          )}
          {!graduated && hasUnpaid && <Alert tone="warning">{t('This student has unpaid installments, so graduation can’t be recorded yet.')}</Alert>}
          <div className="flex flex-wrap gap-2">
            <Button
              icon={<GraduationCap className="size-4" />}
              disabled={graduated || hasUnpaid || schedules.isPending}
              loading={graduate.isPending}
              onClick={async () => {
                const ok = await confirm({
                  title: t('Record graduation?'),
                  message: t('This marks {{name}} {{surname}} as graduated and saves their final grades.', { name: student.name, surname: student.surname }),
                  confirmLabel: t('Record graduation'),
                })
                if (ok) graduate.mutate()
              }}
            >
              {t('Record graduation')}
            </Button>
            <Button icon={<Download className="size-4" />} disabled={!graduated} loading={transcript.isPending} onClick={() => transcript.mutate()}>
              {t('Download transcript')}
            </Button>
          </div>
        </div>
      </Section>

      <Section title={t('Teacher comments')} description={t('Notes teachers have left about this student.')} className="self-start">
        <QueryBoundary
          query={comments}
          loading={<ListSkeleton rows={3} />}
          isEmpty={(items) => items.length === 0}
          empty={<EmptyState icon={MessageSquareText} title={t('No comments yet')} description={t('Teachers can leave notes from the student’s page.')} className="py-6" />}
        >
          {(items) => (
            <ul className="space-y-4">
              {items.map((comment) => (
                <li key={comment.id} className="flex gap-3">
                  <Avatar name={comment.teacherFullName} size="sm" />
                  <div className="min-w-0 flex-1">
                    <p className="text-[13px]">
                      <span className="font-medium text-ink">{comment.teacherFullName}</span>
                      <span className="ml-2 text-xs text-ink-3">{formatDateTime(comment.createdAt)}</span>
                    </p>
                    <p className="mt-0.5 text-sm whitespace-pre-wrap text-ink-2">{comment.content}</p>
                  </div>
                </li>
              ))}
            </ul>
          )}
        </QueryBoundary>
      </Section>
    </div>
  )
}
