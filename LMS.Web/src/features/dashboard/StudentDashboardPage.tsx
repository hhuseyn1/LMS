import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { CalendarClock, Coins, GraduationCap, Trophy } from 'lucide-react'
import { attendanceApi } from '@/api/attendance'
import { authApi } from '@/api/auth'
import { examsApi } from '@/api/exams'
import { lessonsApi } from '@/api/groups'
import { homeworkApi } from '@/api/homework'
import { marketplaceApi } from '@/api/marketplace'
import { paymentsApi } from '@/api/payments'
import { studentsApi } from '@/api/people'
import { Alert } from '@/components/ui/Alert'
import { Badge } from '@/components/ui/Badge'
import { ButtonLink } from '@/components/ui/Button'
import { EmptyState } from '@/components/ui/EmptyState'
import { PageHeader } from '@/components/ui/PageHeader'
import { ProgressBar } from '@/components/ui/ProgressBar'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { Section } from '@/components/ui/Section'
import { ListSkeleton } from '@/components/ui/Skeleton'
import { Tabs } from '@/components/ui/Tabs'
import { useCurrentUser, useProfile } from '@/features/auth/AuthProvider'
import { formatDate, formatDayMonth, formatTimeRange, formatWeekday, addDays, today, describeDeadline } from '@/lib/dates'
import { percent } from '@/lib/format'
import { AttendanceStatus } from '@/types/enums'
import { RankingTable } from '../scoreboard/RankingTable'
import { GradeCategoryBadge } from '../scoreboard/gradeCategory'
import { summarize } from '../payments/shared'
import { ReviewPrompt } from './ReviewPrompt'
import { t } from '@/i18n'

export default function StudentDashboardPage() {
  const user = useCurrentUser()
  const profile = useProfile()
  const firstName = profile.data?.name ?? user.name ?? ''
  const hasGroup = Boolean(profile.data?.groupId)

  const self = useQuery({ queryKey: ['payments', 'me-status'], queryFn: authApi.self })
  const schedules = useQuery({ queryKey: ['payments', 'mine', user.id], queryFn: () => paymentsApi.schedules(user.id) })
  const overdue = schedules.data?.some((schedule) => summarize(schedule).overdue) ?? false

  return (
    <>
      <PageHeader
        title={firstName ? t('Hello, {{firstName}}', { firstName }) : t('Dashboard')}
        description={profile.data ? (profile.data.groupName ? t('Group {{groupName}}', { groupName: profile.data.groupName }) : t('You are not assigned to a group yet.')) : undefined}
      />

      <div className="mb-6 space-y-3 empty:hidden">
        {self.data?.isFrozen && <Alert tone="danger" title={t('Your account is frozen')} action={<ButtonLink size="sm" to="/payments">{t('Go to payments')}</ButtonLink>}>{t('An installment is overdue. Pay it to restore access.')}</Alert>}
        {!self.data?.isFrozen && overdue && <Alert tone="warning" title={t('You have an overdue installment')} action={<ButtonLink size="sm" to="/payments">{t('Pay now')}</ButtonLink>}>{t('Settle it soon to avoid your account being frozen.')}</Alert>}
        {self.data?.isOnAcademicLeave && <Alert tone="info" title={t('You are on academic leave')}>{t('Lessons and payments are paused until your leave ends.')}</Alert>}
      </div>

      <GraduationBanner />

      <div className="grid items-start gap-6 lg:grid-cols-[minmax(0,1fr)_22rem]">
        <div className="space-y-6">
          <UpcomingLessons studentId={user.id} enabled={hasGroup} />
          <TodoList enabled={hasGroup} />
        </div>
        <div className="space-y-6">
          <Standing studentId={user.id} enabled={hasGroup} />
        </div>
      </div>

      <div className="mt-6 grid items-start gap-6 xl:grid-cols-2">
        <Scoreboards enabled={hasGroup} studentId={user.id} />
        <PointsHistory />
      </div>

      <ReviewPrompt />
    </>
  )
}

function GraduationBanner() {
  const query = useQuery({ queryKey: ['students', 'my-graduation'], queryFn: studentsApi.myGraduation })
  const snapshot = query.data
  if (!snapshot) return null

  return (
    <Section
      className="mb-6"
      flush
      title={t('Graduation certificate · {{value}}', { value: snapshot.trackName ?? t('Track') })}
      description={t('Graduated {{value}}', { value: formatDate(snapshot.graduatedAt) })}
    >
      <ul className="divide-y divide-line">
        {snapshot.courses.map((course) => (
          <li key={course.courseId} className="flex items-center justify-between gap-4 px-4 py-2.5 text-[13px] sm:px-5">
            <span className="min-w-0 flex-1 truncate text-ink">{course.courseName}</span>
            <span className="text-ink-3">{formatDate(course.gradedAt)}</span>
            <Badge tone="brand">{course.grade}</Badge>
          </li>
        ))}
      </ul>
    </Section>
  )
}

function UpcomingLessons({ studentId, enabled }: { studentId: string; enabled: boolean }) {
  const from = today()
  const query = useQuery({
    queryKey: ['lessons', 'student', studentId, 'upcoming', from],
    queryFn: () => lessonsApi.forStudent(studentId, from, addDays(from, 14)),
    enabled,
  })

  return (
    <Section title={t('Upcoming lessons')} description={t('Next two weeks')} flush actions={<Link to="/calendar" className="text-[13px] font-medium text-brand-700 hover:underline">{t('Full schedule')}</Link>}>
      {!enabled ? (
        <EmptyState icon={CalendarClock} title={t('No group yet')} description={t('Lessons appear once the office assigns you to a group.')} />
      ) : (
        <QueryBoundary
          query={query}
          loading={<div className="p-5"><ListSkeleton rows={3} /></div>}
          isEmpty={(lessons) => lessons.filter((lesson) => !lesson.isCancelled).length === 0}
          empty={<EmptyState icon={CalendarClock} title={t('No lessons in the next two weeks')} />}
        >
          {(lessons) => (
            <ul className="divide-y divide-line">
              {lessons
                .filter((lesson) => !lesson.isCancelled)
                .sort((a, b) => `${a.date}${a.startTime}`.localeCompare(`${b.date}${b.startTime}`))
                .slice(0, 5)
                .map((lesson) => (
                  <li key={lesson.id} className="flex items-center gap-4 px-4 py-3 sm:px-5">
                    <div className="w-16 shrink-0">
                      <p className="text-[13px] font-semibold text-ink">{lesson.date === today() ? t('Today') : formatWeekday(lesson.date)}</p>
                      <p className="text-xs text-ink-3">{formatDayMonth(lesson.date)}</p>
                    </div>
                    <div className="min-w-0 flex-1">
                      <p className="text-sm font-medium text-ink tabular-nums">{formatTimeRange(lesson.startTime, lesson.duration)}</p>
                      <p className="truncate text-xs text-ink-3">
                        {[lesson.substituteTeacherFullName ?? lesson.mainTeacherFullName, lesson.roomName ?? t('Room {{id}}', { id: lesson.roomId })].filter(Boolean).join(' · ')}
                      </p>
                    </div>
                    {lesson.substituteTeacherFullName && <Badge tone="warning">{t('Substitute')}</Badge>}
                  </li>
                ))}
            </ul>
          )}
        </QueryBoundary>
      )}
    </Section>
  )
}

interface TodoItem {
  key: string
  kind: 'Homework' | 'Exam'
  title: string
  deadline: string
  to: string
}

function TodoList({ enabled }: { enabled: boolean }) {
  const query = useQuery({
    queryKey: ['dashboard', 'student-todo'],
    enabled,
    queryFn: async (): Promise<TodoItem[]> => {
      const [homework, exams, submissions] = await Promise.all([
        homeworkApi.mine({ skip: 0, take: 30, pendingOnly: true }),
        examsApi.forStudent(),
        examsApi.mySubmissions(),
      ])
      const submitted = new Set(submissions.items.map((submission) => submission.examId))
      const items: TodoItem[] = [
        ...homework.items
          .filter((item) => !item.isExpired)
          .map((item) => ({ key: `h-${item.id}`, kind: 'Homework' as const, title: item.title, deadline: item.deadline, to: '/homework' })),
        ...exams.items
          .filter((exam) => !exam.isPastDeadline && !submitted.has(exam.id))
          .map((exam) => ({ key: `e-${exam.id}`, kind: 'Exam' as const, title: exam.title ?? t('Exam'), deadline: exam.deadline, to: '/exams' })),
      ]
      return items.sort((a, b) => a.deadline.localeCompare(b.deadline))
    },
  })

  return (
    <Section title={t('To do')} description={t('Homework and exams waiting for your work')} flush>
      {!enabled ? (
        <EmptyState title={t('Nothing to do yet')} description={t('Tasks appear once you are in a group.')} />
      ) : (
        <QueryBoundary
          query={query}
          loading={<div className="p-5"><ListSkeleton rows={3} /></div>}
          isEmpty={(items) => items.length === 0}
          empty={<EmptyState icon={GraduationCap} title={t('You’re all caught up')} description={t('No open homework or exams right now.')} />}
        >
          {(items) => (
            <ul className="divide-y divide-line">
              {items.slice(0, 6).map((item) => {
                const countdown = describeDeadline(item.deadline)
                return (
                  <li key={item.key} className="relative flex items-center gap-3 px-4 py-3 hover:bg-canvas/70 sm:px-5">
                    <Badge tone={item.kind === 'Exam' ? 'info' : 'neutral'}>{item.kind === 'Exam' ? t('Exam') : t('Homework')}</Badge>
                    <Link to={item.to} className="min-w-0 flex-1 truncate text-sm font-medium text-ink after:absolute after:inset-0 hover:text-brand-700">
                      {item.title}
                    </Link>
                    <span className={`text-xs ${countdown.tone === 'soon' ? 'font-medium text-warning' : 'text-ink-3'}`}>{countdown.label}</span>
                  </li>
                )
              })}
            </ul>
          )}
        </QueryBoundary>
      )}
    </Section>
  )
}

function Standing({ studentId, enabled }: { studentId: string; enabled: boolean }) {
  const ranking = useQuery({ queryKey: ['students', 'my-ranking'], queryFn: studentsApi.myRanking, enabled, retry: false })
  const coins = useQuery({ queryKey: ['marketplace', 'balance'], queryFn: marketplaceApi.balance, enabled })
  const history = useQuery({ queryKey: ['attendance', 'student', studentId], queryFn: () => attendanceApi.studentHistory(studentId) })

  const items = history.data ?? []
  const attended = items.filter((item) => item.status === AttendanceStatus.Present || item.status === AttendanceStatus.Late).length
  const rate = percent(attended, items.length)

  return (
    <Section title={t('Your standing')}>
      <dl className="space-y-5">
        <div>
          <dt className="flex items-baseline justify-between text-xs font-medium text-ink-3">
            {t('Attendance')}
            <Link to="/attendance" className="text-[13px] font-medium text-brand-700 hover:underline">{t('Details')}</Link>
          </dt>
          {history.isPending ? (
            <dd className="mt-1 text-2xl font-semibold text-ink-4">…</dd>
          ) : items.length === 0 ? (
            <dd className="mt-1 text-sm text-ink-3">{t('No lessons yet.')}</dd>
          ) : (
            <>
              <dd className="mt-1 text-2xl font-semibold tracking-tight text-ink tabular-nums">{rate}%</dd>
              <ProgressBar className="mt-2" value={rate} tone={rate >= 85 ? 'success' : rate >= 70 ? 'warning' : 'danger'} label={t('Attendance rate')} />
            </>
          )}
        </div>

        {enabled && ranking.data && (
          <>
            <div>
              <dt className="text-xs font-medium text-ink-3">{t('Points')}</dt>
              <dd className="mt-1 flex items-center gap-2.5">
                <span className="text-2xl font-semibold tracking-tight text-ink tabular-nums">{ranking.data.totalPoints}</span>
                <GradeCategoryBadge category={ranking.data.gradeCategory} />
              </dd>
            </div>
            <div>
              <dt className="flex items-baseline justify-between text-xs font-medium text-ink-3">
                {t('Coins')}
                <Link to="/marketplace" className="text-[13px] font-medium text-brand-700 hover:underline">{t('Marketplace')}</Link>
              </dt>
              <dd className="mt-1 flex items-center gap-2 text-2xl font-semibold tracking-tight text-ink tabular-nums">
                <Coins className="size-5 text-star" aria-hidden="true" />
                {coins.data ? coins.data.balance : '…'}
              </dd>
            </div>
            <div className="grid grid-cols-2 gap-4">
              <div>
                <dt className="text-xs font-medium text-ink-3">{t('Group rank')}</dt>
                <dd className="mt-1 text-lg font-semibold text-ink tabular-nums">
                  {t('#{{rank}} of {{size}}', { rank: ranking.data.groupRank, size: ranking.data.groupSize })}
                </dd>
              </div>
              {ranking.data.facultyRank !== null && (
                <div>
                  <dt className="text-xs font-medium text-ink-3">{t('{{faculty}} rank', { faculty: ranking.data.facultyName ?? t('Faculty') })}</dt>
                  <dd className="mt-1 text-lg font-semibold text-ink tabular-nums">
                    {t('#{{rank}} of {{size}}', { rank: ranking.data.facultyRank, size: ranking.data.facultySize })}
                  </dd>
                </div>
              )}
            </div>
          </>
        )}
      </dl>
    </Section>
  )
}

function Scoreboards({ enabled, studentId }: { enabled: boolean; studentId: string }) {
  const [tab, setTab] = useState<'group' | 'faculty'>('group')
  const group = useQuery({ queryKey: ['students', 'my-group-ranking'], queryFn: studentsApi.myGroupRanking, enabled })
  const faculty = useQuery({ queryKey: ['students', 'my-faculty-ranking'], queryFn: studentsApi.myFacultyRanking, enabled, retry: false })
  const hasFaculty = (faculty.data?.length ?? 0) > 0
  const active = tab === 'faculty' && hasFaculty ? faculty : group

  return (
    <Section title={t('Scoreboard')} flush>
      {!enabled ? (
        <EmptyState icon={Trophy} title={t('No scoreboard yet')} description={t('You will see the ranking once you are in a group.')} />
      ) : (
        <div className="px-4 pb-1 sm:px-5">
          <Tabs
            label={t('Scoreboard')}
            active={tab === 'faculty' && hasFaculty ? 'faculty' : 'group'}
            onChange={(id) => setTab(id as 'group' | 'faculty')}
            tabs={[{ id: 'group', label: t('My group') }, ...(hasFaculty ? [{ id: 'faculty', label: t('My faculty') }] : [])]}
          >
            <div className="-mx-4 sm:-mx-5">
              <QueryBoundary
                query={active}
                loading={<div className="px-5"><ListSkeleton rows={4} /></div>}
                isEmpty={(rows) => rows.length === 0}
                empty={<EmptyState icon={Trophy} title={t('No ranking yet')} />}
              >
                {(rows) => (
                  <div className="max-h-96 overflow-y-auto">
                    <RankingTable rows={rows} caption={t('Scoreboard')} highlightId={studentId} />
                  </div>
                )}
              </QueryBoundary>
            </div>
          </Tabs>
        </div>
      )}
    </Section>
  )
}

function PointsHistory() {
  const query = useQuery({ queryKey: ['students', 'my-points'], queryFn: studentsApi.myPoints })

  return (
    <Section title={t('Points history')} description={t('Where your points came from')} flush>
      <QueryBoundary
        query={query}
        loading={<div className="p-5"><ListSkeleton rows={4} /></div>}
        isEmpty={(items) => items.length === 0}
        empty={<EmptyState title={t('No points earned yet')} description={t('You earn points from lessons and exams.')} />}
      >
        {(items) => (
          <ul className="max-h-96 divide-y divide-line overflow-y-auto">
            {items.map((item, index) => (
              <li key={`${item.date}-${index}`} className="flex items-center gap-3 px-4 py-2.5 sm:px-5">
                <div className="min-w-0 flex-1">
                  <p className="truncate text-[13px] text-ink">{item.label}</p>
                  <p className="text-xs text-ink-3">
                    {formatDate(item.date)} · {item.source === 'Exam' ? t('Exam') : item.source === 'Lesson' ? t('Lesson') : item.source}
                  </p>
                </div>
                <span className="text-sm font-semibold text-success tabular-nums">+{item.points}</span>
              </li>
            ))}
          </ul>
        )}
      </QueryBoundary>
    </Section>
  )
}
