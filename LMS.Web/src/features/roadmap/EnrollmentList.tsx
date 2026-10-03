import type { ReactNode } from 'react'
import { Check, Lock, LockOpen } from 'lucide-react'
import { Badge } from '@/components/ui/Badge'
import { ProgressBar } from '@/components/ui/ProgressBar'
import { cn } from '@/lib/cn'
import { formatDate } from '@/lib/dates'
import { CourseProgressStatus } from '@/types/enums'
import type { StudentTrackEnrollment, TrackCourseProgress } from '@/types/models'
import { t } from '@/i18n'

const STATUS: Record<CourseProgressStatus, { label: string; tone: 'success' | 'danger' | 'info' | 'neutral' }> = {
  [CourseProgressStatus.Completed]: { label: t('Completed'), tone: 'success' },
  [CourseProgressStatus.Failed]: { label: t('Failed'), tone: 'danger' },
  [CourseProgressStatus.InProgress]: { label: t('In progress'), tone: 'info' },
  [CourseProgressStatus.NotStarted]: { label: t('Not started'), tone: 'neutral' },
}

function CourseRow({ course }: { course: TrackCourseProgress }) {
  const status = STATUS[course.status]
  const done = course.status === CourseProgressStatus.Completed
  return (
    <li className="flex items-center gap-3.5 px-4 py-3 sm:px-5">
      <span
        className={cn(
          'flex size-7 shrink-0 items-center justify-center rounded-full text-xs font-semibold',
          done ? 'bg-success-solid text-white' : 'bg-sunken text-ink-2',
        )}
        aria-hidden="true"
      >
        {done ? <Check className="size-4" /> : course.order}
      </span>
      <div className="min-w-0 flex-1">
        <p className="truncate text-sm font-medium text-ink">{course.courseName}</p>
        <p className="mt-0.5 flex items-center gap-1.5 text-xs text-ink-3">
          {course.isUnlocked ? <LockOpen className="size-3.5" aria-hidden="true" /> : <Lock className="size-3.5" aria-hidden="true" />}
          {course.isUnlocked ? t('Unlocked') : t('Locked until earlier courses are completed')}
        </p>
      </div>
      {course.latestGrade !== null && (
        <span className="text-right text-xs text-ink-3">
          {t('Grade')} <span className="text-sm font-semibold text-ink">{course.latestGrade}</span>
        </span>
      )}
      <Badge tone={status.tone} dot>{status.label}</Badge>
    </li>
  )
}

interface EnrollmentListProps {
  enrollments: StudentTrackEnrollment[]
  /** Extra controls in each track header (e.g. unenroll). */
  actions?: (enrollment: StudentTrackEnrollment) => ReactNode
}

/** Each enrolled track with its courses in sequence and how far the student has got. */
export function EnrollmentList({ enrollments, actions }: EnrollmentListProps) {
  return (
    <div className="space-y-6">
      {enrollments.map((enrollment) => {
        const completed = enrollment.courses.filter((course) => course.status === CourseProgressStatus.Completed).length
        const courses = [...enrollment.courses].sort((a, b) => a.order - b.order)
        return (
          <section key={enrollment.enrollmentId} className="overflow-hidden rounded-lg border border-line bg-surface">
            <header className="border-b border-line px-4 py-3.5 sm:px-5">
              <div className="flex flex-wrap items-start justify-between gap-3">
                <div className="min-w-0">
                  <div className="flex flex-wrap items-center gap-2">
                    <h2 className="text-sm font-semibold text-ink">{enrollment.trackName}</h2>
                    {enrollment.completedAt ? (
                      <Badge tone="success" dot>{t('Track completed')}</Badge>
                    ) : enrollment.allCoursesCompleted ? (
                      <Badge tone="success" dot>{t('All courses complete')}</Badge>
                    ) : null}
                  </div>
                  <p className="mt-0.5 text-xs text-ink-3">{t('Enrolled')} {formatDate(enrollment.enrolledAt)}</p>
                </div>
                {actions?.(enrollment)}
              </div>
              {courses.length > 0 && (
                <div className="mt-3 flex items-center gap-3">
                  <ProgressBar value={completed} max={courses.length} tone="success" label={t('{{trackName}} progress', { trackName: enrollment.trackName })} className="max-w-xs" />
                  <span className="text-xs text-ink-3">
                    {t('{{done}} of {{total}} courses', { done: completed, total: courses.length })}
                  </span>
                </div>
              )}
            </header>
            {courses.length === 0 ? (
              <p className="px-5 py-4 text-[13px] text-ink-3">{t('This track has no courses configured.')}</p>
            ) : (
              <ol className="divide-y divide-line">
                {courses.map((course) => (
                  <CourseRow key={course.courseId} course={course} />
                ))}
              </ol>
            )}
          </section>
        )
      })}
    </div>
  )
}
