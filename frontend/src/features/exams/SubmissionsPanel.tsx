import { useState } from 'react'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { Download, FileCheck2 } from 'lucide-react'
import { examsApi } from '@/api/exams'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { EmptyState } from '@/components/ui/EmptyState'
import { Input } from '@/components/ui/controls'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { Section } from '@/components/ui/Section'
import { ListSkeleton } from '@/components/ui/Skeleton'
import { useAppMutation } from '@/hooks/useAppMutation'
import { LIMITS } from '@/lib/config'
import { formatDateTime } from '@/lib/dates'
import type { Exam, ExamSubmission } from '@/types/models'
import { t } from '@/i18n'
import { NumberInput } from '@/components/ui/NumberInput'
import { MAX_LENGTH, parseNumber } from '@/lib/validation'

interface SubmissionsPanelProps {
  exam: Exam
  /** Teachers grade; administrators and managers only read. */
  canGrade: boolean
}

export function SubmissionsPanel({ exam, canGrade }: SubmissionsPanelProps) {
  const query = useQuery({ queryKey: ['exams', 'submissions', exam.id], queryFn: () => examsApi.submissions(exam.id) })

  return (
    <Section title={t('Submissions')} description={t('The latest attempt from each student.')} flush>
      <QueryBoundary
        query={query}
        loading={<div className="p-5"><ListSkeleton rows={3} /></div>}
        isEmpty={(page) => page.items.length === 0}
        empty={<EmptyState icon={FileCheck2} title={t('No submissions yet')} description={t('Student submissions appear here as they are uploaded.')} />}
      >
        {(page) => (
          <ul className="divide-y divide-line">
            {page.items.map((submission) => (
              <SubmissionRow key={`${submission.id}-${submission.grade}-${submission.teacherNote}`} exam={exam} submission={submission} canGrade={canGrade} />
            ))}
          </ul>
        )}
      </QueryBoundary>
    </Section>
  )
}

function SubmissionRow({ exam, submission, canGrade }: { exam: Exam; submission: ExamSubmission; canGrade: boolean }) {
  const queryClient = useQueryClient()
  const [grade, setGrade] = useState(submission.grade === null ? '' : String(submission.grade))
  const [note, setNote] = useState(submission.teacherNote ?? '')
  const [touched, setTouched] = useState(false)
  // The version this teacher last saw. It deliberately does not follow list refreshes: if the student
  // replaces the file, the server refuses the grade until the teacher downloads the new one.
  const [seenVersion, setSeenVersion] = useState(submission.fileVersion)

  const download = useAppMutation(async () => {
    const version = submission.fileVersion
    await examsApi.downloadSubmission(submission.id, `${submission.studentFullName ?? 'submission'}-${exam.title ?? 'exam'}`)
    setSeenVersion(version)
  })
  const save = useAppMutation(() => examsApi.grade(submission.id, { grade: value as number, teacherNote: note.trim() || null, fileVersion: seenVersion }), {
    success: t('Grade saved.'),
    invalidate: [['exams'], ['watchlist'], ['scoreboard']],
    // A refused grade usually means the student replaced the file, so fetch the current version.
    onError: () => void queryClient.invalidateQueries({ queryKey: ['exams', 'submissions', exam.id] }),
  })

  const value = parseNumber(grade)
  const invalid = value === null || Number.isNaN(value) || value < LIMITS.minMark || value > LIMITS.maxMark
  const unchanged = String(submission.grade ?? '') === grade && (submission.teacherNote ?? '') === note.trim()

  return (
    <li className="px-4 py-4 sm:px-5">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="min-w-0">
          <p className="text-sm font-medium text-ink">{submission.studentFullName}</p>
          <p className="text-xs text-ink-3">
            {t('Attempt')} {submission.attemptNumber} {t('· submitted')} {formatDateTime(submission.submittedAt)}
          </p>
        </div>
        <div className="flex items-center gap-2">
          {submission.grade !== null && !canGrade && <Badge tone="brand">{submission.grade} / {LIMITS.maxMark}</Badge>}
          <Button size="sm" icon={<Download className="size-3.5" />} loading={download.isPending} onClick={() => download.mutate()}>
            {t('File')}
          </Button>
        </div>
      </div>

      {canGrade ? (
        <form
          noValidate
          className="mt-3 grid gap-2 sm:grid-cols-[6rem_minmax(0,1fr)_auto]"
          onSubmit={(event) => {
            event.preventDefault()
            setTouched(true)
            if (!invalid) save.mutate()
          }}
        >
          <div>
            <label className="sr-only" htmlFor={`grade-${submission.id}`}>{t('Grade for')} {submission.studentFullName}</label>
            <NumberInput
              id={`grade-${submission.id}`}
              maxLength={2}
              placeholder={t('Grade ({{minMark}}–{{maxMark}})', { minMark: LIMITS.minMark, maxMark: LIMITS.maxMark })}
              value={grade}
              aria-invalid={touched && invalid}
              onChange={(event) => setGrade(event.target.value)}
            />
          </div>
          <div>
            <label className="sr-only" htmlFor={`note-${submission.id}`}>{t('Note for')} {submission.studentFullName}</label>
            <Input id={`note-${submission.id}`} placeholder={t('Note to the student (optional)')} maxLength={MAX_LENGTH.teacherNote} value={note} onChange={(event) => setNote(event.target.value)} />
          </div>
          <Button type="submit" variant="primary" disabled={unchanged && !touched} loading={save.isPending}>
            {t('Save grade')}
          </Button>
          {touched && invalid && (
            <p role="alert" className="text-xs font-medium text-danger sm:col-span-3">
              {t('Enter a grade from {{min}} to {{max}}.', { min: LIMITS.minMark, max: LIMITS.maxMark })}
            </p>
          )}
        </form>
      ) : (
        submission.teacherNote && <p className="mt-2 text-[13px] text-ink-2">{submission.teacherNote}</p>
      )}
    </li>
  )
}
