import { Badge } from '@/components/ui/Badge'
import type { Exam, ExamSubmission } from '@/types/models'
import { t } from '@/i18n'

export type ExamState = 'graded' | 'submitted' | 'missed' | 'open'

export function examState(exam: Exam, latest: ExamSubmission | undefined): ExamState {
  if (latest?.grade !== null && latest?.grade !== undefined) return 'graded'
  if (latest) return 'submitted'
  return exam.isPastDeadline ? 'missed' : 'open'
}

export function ExamStateBadge({ state }: { state: ExamState }) {
  switch (state) {
    case 'graded':
      return <Badge tone="success" dot>{t('Graded')}</Badge>
    case 'submitted':
      return <Badge tone="info" dot>{t('Awaiting grade')}</Badge>
    case 'missed':
      return <Badge tone="danger" dot>{t('Missed')}</Badge>
    default:
      return <Badge dot>{t('Open')}</Badge>
  }
}

/** Groups submissions by exam, keeping every attempt in order. */
export function attemptsByExam(submissions: ExamSubmission[]): Map<string, ExamSubmission[]> {
  const map = new Map<string, ExamSubmission[]>()
  for (const submission of submissions) {
    const list = map.get(submission.examId) ?? []
    list.push(submission)
    map.set(submission.examId, list)
  }
  for (const list of map.values()) list.sort((a, b) => a.attemptNumber - b.attemptNumber)
  return map
}
