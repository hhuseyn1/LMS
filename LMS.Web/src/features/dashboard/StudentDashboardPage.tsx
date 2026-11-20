import { useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { CalendarClock, Coins, GraduationCap, Trophy, Wallet } from 'lucide-react'
import { attendanceApi } from '@/api/attendance'
import { authApi } from '@/api/auth'
import { examsApi } from '@/api/exams'
import { lessonsApi } from '@/api/groups'
import { homeworkApi } from '@/api/homework'
import { marketplaceApi } from '@/api/marketplace'
import { paymentsApi } from '@/api/payments'
import { studentsApi } from '@/api/people'
import { Alert } from '@/components/ui/Alert'
import { Badge, type Tone } from '@/components/ui/Badge'
import { ButtonLink } from '@/components/ui/Button'
import { EmptyState } from '@/components/ui/EmptyState'
import { PageHeader } from '@/components/ui/PageHeader'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { Section } from '@/components/ui/Section'
import { SegmentedControl } from '@/components/ui/SegmentedControl'
import { ListSkeleton } from '@/components/ui/Skeleton'
import { StatCard, StatGrid } from '@/components/ui/StatCard'
import { Tabs } from '@/components/ui/Tabs'
import { useCurrentUser, useProfile } from '@/features/auth/AuthProvider'
import { APP_TIME_ZONE, addDays, addSpan, describeDeadline, formatDate, formatDateTime, formatDayMonth, formatLongDate, formatTime, formatWeekday, today } from '@/lib/dates'
import { cn } from '@/lib/cn'
import { formatMoney, percent } from '@/lib/format'
import { AttendanceStatus } from '@/types/enums'
import type { PaymentSchedule } from '@/types/models'
import { RankingTable } from '../scoreboard/RankingTable'
import { GradeCategoryBadge } from '../scoreboard/gradeCategory'
import { orderedInstallments, summarize } from '../payments/shared'
import { ReviewPrompt } from './ReviewPrompt'
import { t } from '@/i18n'

const hourFormat = new Intl.DateTimeFormat('en-GB', { hour: 'numeric', hourCycle: 'h23', timeZone: APP_TIME_ZONE })

function greeting(firstName: string) {
  if (!firstName) return t('Dashboard')
  const hour = Number(hourFormat.format(new Date()))
  if (hour < 12) return t('Good morning, {{firstName}}', { firstName })
  if (hour < 18) return t('Good afternoon, {{firstName}}', { firstName })
  return t('Good evening, {{firstName}}', { firstName })
}

const linkClass = 'text-sm font-semibold text-brand-600 hover:text-brand-700 hover:underline'

export default function StudentDashboardPage() {
  const user = useCurrentUser()
  const profile = useProfile()
  const firstName = profile.data?.name ?? user.name ?? ''
  const hasGroup = Boolean(profile.data?.groupId)

  const self = useQuery({ queryKey: ['payments', 'me-status'], queryFn: authApi.self })
  const schedules = useQuery({ queryKey: ['payments', 'mine', user.id], queryFn: () => paymentsApi.schedules(user.id) })
  const overdue = schedules.data?.some((schedule) => summarize(schedule).overdue) ?? false
  const todo = useTodo(hasGroup)

  return (
    <>
      <PageHeader
        eyebrow={`${formatLongDate(today())} · ${t('Baku time')}`}
        title={greeting(firstName)}
        description={profile.data ? (profile.data.groupName ? t('Group {{groupName}}', { groupName: profile.data.groupName }) : t('You are not assigned to a group yet.')) : undefined}
      />

      <div className="mb-6 space-y-3 empty:hidden">
        {self.data?.isFrozen && <Alert tone="danger" title={t('Your account is frozen')} action={<ButtonLink size="sm" to="/payments">{t('Go to payments')}</ButtonLink>}>{t('An installment is overdue. Pay it to restore access.')}</Alert>}
        {!self.data?.isFrozen && overdue && <Alert tone="warning" title={t('You have an overdue installment')} action={<ButtonLink size="sm" to="/payments">{t('Pay now')}</ButtonLink>}>{t('Settle it soon to avoid your account being frozen.')}</Alert>}
        {self.data?.isOnAcademicLeave && <Alert tone="info" title={t('You are on academic leave')}>{t('Lessons and payments are paused until your leave ends.')}</Alert>}
      </div>

      <Summary studentId={user.id} enabled={hasGroup} todo={todo.data} />

      <GraduationBanner />

      <div className="mt-6 grid items-start gap-4 xl:grid-cols-2">
        <UpcomingLessons studentId={user.id} enabled={hasGroup} />
        <TodoList enabled={hasGroup} query={todo} />
      </div>

      <div className="mt-4 grid items-start gap-4 xl:grid-cols-2">
        <PointsHistory />
        <PaymentsCard schedules={schedules.data} loading={schedules.isPending} />
      </div>

      <div className="mt-4">
        <Scoreboards enabled={hasGroup} studentId={user.id} />
      </div>

      <ReviewPrompt />
    </>
  )
}

function Summary({ studentId, enabled, todo }: { studentId: string; enabled: boolean; todo: TodoItem[] | undefined }) {
  const ranking = useQuery({ queryKey: ['students', 'my-ranking'], queryFn: studentsApi.myRanking, enabled, retry: false })
  const coins = useQuery({ queryKey: ['marketplace', 'balance'], queryFn: marketplaceApi.balance, enabled })
  const history = useQuery({ queryKey: ['attendance', 'student', studentId], queryFn: () => attendanceApi.studentHistory(studentId) })

  const items = history.data ?? []
  const attended = items.filter((item) => item.status === AttendanceStatus.Present || item.status === AttendanceStatus.Late).length
  const absences = items.filter((item) => item.status === AttendanceStatus.Absent).length
  const rate = percent(attended, items.length)
  const next = todo?.[0]
  const nextCountdown = next ? describeDeadline(next.deadline) : null

  return (
    <StatGrid label={t('Summary')}>
      <StatCard
        label={t('Total points')}
        value={ranking.data ? ranking.data.totalPoints : '—'}
        note={ranking.data ? <span className="inline-flex flex-wrap items-center gap-2">{t('#{{rank}} of {{size}}', { rank: ranking.data.groupRank, size: ranking.data.groupSize })}<GradeCategoryBadge category={ranking.data.gradeCategory} /></span> : undefined}
      />
      <StatCard
        label={t('Attendance')}
        value={history.isPending ? '…' : items.length ? `${rate}%` : '—'}
        note={items.length ? <Link to="/attendance" className="hover:underline">{t('{{count}} absences', { count: absences })}</Link> : t('No lessons yet.')}
        noteTone={items.length && rate < 70 ? 'danger' : 'neutral'}
      />
      <StatCard
        label={t('Coins')}
        value={
          <span className="inline-flex items-center gap-2">
            <Coins className="size-6 text-star" aria-hidden="true" />
            {coins.data ? coins.data.balance : '—'}
          </span>
        }
        note={<Link to="/marketplace" className="hover:underline">{t('Spend in the marketplace')}</Link>}
      />
      <StatCard
        label={t('Open tasks')}
        value={todo ? todo.length : '—'}
        note={nextCountdown ? nextCountdown.label : enabled ? t('Nothing due') : undefined}
        noteTone={nextCountdown?.tone === 'soon' ? 'warning' : nextCountdown?.tone === 'overdue' ? 'danger' : 'neutral'}
      />
    </StatGrid>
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
    <Section title={t('Upcoming lessons')} flush actions={<Link to="/calendar" className={linkClass}>{t('Full schedule')}</Link>}>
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
            <ul className="divide-y divide-sunken px-4 sm:px-5">
              {lessons
                .filter((lesson) => !lesson.isCancelled)
                .sort((a, b) => `${a.date}${a.startTime}`.localeCompare(`${b.date}${b.startTime}`))
                .slice(0, 5)
                .map((lesson, index) => {
                  const isToday = lesson.date === today()
                  return (
                    <li key={lesson.id} className="flex items-center gap-4 py-3.5">
                      <div className="flex w-16 shrink-0 flex-col">
                        <span className="font-display text-[17px] font-bold text-ink tabular-nums">{formatTime(lesson.startTime)}</span>
                        <span className="text-xs text-ink-3 tabular-nums">{addSpan(lesson.startTime, lesson.duration)}</span>
                      </div>
                      <span className={cn('w-1 self-stretch rounded-full', index === 0 ? 'bg-accent' : 'bg-ink-4')} aria-hidden="true" />
                      <div className="min-w-0 flex-1">
                        <p className="truncate text-[15px] font-semibold text-ink">{lesson.topic || lesson.groupName || t('Lesson')}</p>
                        <p className="truncate text-[13px] text-ink-3">
                          {[lesson.groupName, lesson.roomName ?? t('Room {{id}}', { id: lesson.roomId }), lesson.substituteTeacherFullName ?? lesson.mainTeacherFullName].filter(Boolean).join(' · ')}
                        </p>
                      </div>
                      <div className="flex shrink-0 flex-col items-end gap-1">
                        <Badge tone={isToday ? 'brand' : 'neutral'}>{isToday ? t('Today') : `${formatWeekday(lesson.date)} ${formatDayMonth(lesson.date)}`}</Badge>
                        {lesson.substituteTeacherFullName && <Badge tone="warning">{t('Substitute')}</Badge>}
                      </div>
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

interface TodoItem {
  key: string
  kind: 'Homework' | 'Exam'
  title: string
  deadline: string
  to: string
}

function useTodo(enabled: boolean) {
  return useQuery({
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
}

const countdownTone: Record<'overdue' | 'soon' | 'later', Tone> = { overdue: 'danger', soon: 'warning', later: 'neutral' }

function TodoList({ enabled, query }: { enabled: boolean; query: ReturnType<typeof useTodo> }) {
  return (
    <Section title={t('To do')} flush actions={<Link to="/homework" className={linkClass}>{t('All homework')}</Link>}>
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
            <ul className="divide-y divide-sunken px-4 sm:px-5">
              {items.slice(0, 5).map((item) => {
                const countdown = describeDeadline(item.deadline)
                return (
                  <li key={item.key} className="relative flex items-center gap-3.5 py-3.5">
                    <div className="min-w-0 flex-1">
                      <Link to={item.to} className="block truncate text-[15px] font-semibold text-ink after:absolute after:inset-0 hover:text-brand-700">
                        {item.title}
                      </Link>
                      <p className="truncate text-[13px] text-ink-3">
                        {item.kind === 'Exam' ? t('Exam') : t('Homework')} · {t('Due {{date}}', { date: formatDateTime(item.deadline) })}
                      </p>
                    </div>
                    <Badge tone={countdownTone[countdown.tone]}>{countdown.label}</Badge>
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

type PointsFilter = 'all' | 'Homework' | 'Exam' | 'Lesson'

const sourceTone: Record<string, Tone> = { Exam: 'info', Homework: 'brand', Lesson: 'neutral' }

function sourceLabel(source: string) {
  if (source === 'Exam') return t('Exam')
  if (source === 'Lesson') return t('Lesson')
  if (source === 'Homework') return t('Homework')
  return source
}

function PointsHistory() {
  const query = useQuery({ queryKey: ['students', 'my-points'], queryFn: studentsApi.myPoints })
  const [filter, setFilter] = useState<PointsFilter>('all')
  const sources = useMemo(() => new Set(query.data?.map((item) => item.source)), [query.data])
  const options = [
    { value: 'all' as const, label: t('All') },
    ...(['Homework', 'Exam', 'Lesson'] as const).filter((source) => sources.has(source)).map((source) => ({ value: source, label: sourceLabel(source) })),
  ]

  return (
    <Section
      title={t('Points history')}
      flush
      actions={options.length > 2 && <SegmentedControl label={t('Filter by source')} options={options} value={filter} onChange={setFilter} />}
    >
      <QueryBoundary
        query={query}
        loading={<div className="p-5"><ListSkeleton rows={4} /></div>}
        isEmpty={(items) => items.length === 0}
        empty={<EmptyState title={t('No points earned yet')} description={t('You earn points from lessons and exams.')} />}
      >
        {(items) => (
          <div className="max-h-[26rem] overflow-auto px-4 sm:px-5">
            <table className="w-full min-w-[26rem] border-collapse text-left text-sm">
              <caption className="sr-only">{t('Points history')}</caption>
              <thead>
                <tr className="text-xs tracking-[0.05em] text-ink-3 uppercase">
                  <th scope="col" className="py-2 font-semibold">{t('Source')}</th>
                  <th scope="col" className="py-2 font-semibold">{t('Item')}</th>
                  <th scope="col" className="py-2 font-semibold">{t('Date')}</th>
                  <th scope="col" className="py-2 text-right font-semibold">{t('Points')}</th>
                </tr>
              </thead>
              <tbody>
                {items
                  .filter((item) => filter === 'all' || item.source === filter)
                  .map((item, index) => (
                    <tr key={`${item.date}-${index}`} className="border-t border-sunken">
                      <td className="py-3 pr-3"><Badge tone={sourceTone[item.source] ?? 'neutral'}>{sourceLabel(item.source)}</Badge></td>
                      <td className="py-3 pr-3 font-medium text-ink">{item.label}</td>
                      <td className="py-3 pr-3 whitespace-nowrap text-ink-3">{formatDate(item.date)}</td>
                      <td className="py-3 text-right font-display font-bold text-success tabular-nums">+{item.points}</td>
                    </tr>
                  ))}
              </tbody>
            </table>
          </div>
        )}
      </QueryBoundary>
    </Section>
  )
}

/** The schedule with the nearest unpaid installment, or the first one if everything is paid. */
function currentSchedule(schedules: PaymentSchedule[]) {
  const withNext = schedules
    .map((schedule) => ({ schedule, next: orderedInstallments(schedule).find((item) => !item.isPaid) }))
    .filter((entry) => entry.next)
    .sort((a, b) => a.next!.dueDate.localeCompare(b.next!.dueDate))
  return withNext[0] ?? { schedule: schedules[0], next: undefined }
}

function PaymentsCard({ schedules, loading }: { schedules: PaymentSchedule[] | undefined; loading: boolean }) {
  if (loading) {
    return (
      <Section title={t('Payments')}>
        <ListSkeleton rows={2} />
      </Section>
    )
  }
  if (!schedules || schedules.length === 0) {
    return (
      <Section title={t('Payments')}>
        <EmptyState icon={Wallet} title={t('No payment plan yet')} description={t('Your plan appears here once the office sets it up.')} />
      </Section>
    )
  }

  const { schedule, next } = currentSchedule(schedules)
  const installments = orderedInstallments(schedule)
  const summary = summarize(schedule)
  const nextIndex = next ? installments.indexOf(next) : -1

  return (
    <Section
      title={t('Payments')}
      actions={<span className="text-[13px] text-ink-3">{t('{{count}} installment', { count: summary.count })}</span>}
    >
      <div className="space-y-4">
        {next ? (
          <div className={cn('flex flex-wrap items-center justify-between gap-4 rounded-[12px] border p-[18px]', next.daysOverdue > 0 ? 'border-danger/25 bg-danger-soft' : 'border-brand-200 bg-brand-50')}>
            <div className="flex flex-col gap-1">
              <span className={cn('text-[13px] font-semibold', next.daysOverdue > 0 ? 'text-danger' : 'text-brand-700')}>
                {t('Next installment · #{{number}}', { number: nextIndex + 1 })}
              </span>
              <span className="font-display text-[28px] leading-tight font-bold text-ink tabular-nums">{formatMoney(next.amount)}</span>
              <span className="text-[13px] text-ink-2">
                {next.daysOverdue > 0 ? t('Overdue {{days}} d', { days: next.daysOverdue }) : t('Due {{date}}', { date: formatDate(next.dueDate) })}
              </span>
            </div>
            <ButtonLink to="/payments" variant="primary" className="px-[22px] text-[15px]">
              {t('Pay next')}
            </ButtonLink>
          </div>
        ) : (
          <div className="rounded-[12px] border border-success/20 bg-success-soft p-[18px] text-sm font-semibold text-success">{t('All installments are paid.')}</div>
        )}

        <div className="flex gap-1.5" role="img" aria-label={t('{{paid}} of {{total}} paid', { paid: summary.paidCount, total: summary.count })}>
          {installments.map((item, index) => (
            <span
              key={item.id}
              className={cn('h-2 flex-1 rounded-full', item.isPaid ? 'bg-accent' : index === nextIndex ? (item.daysOverdue > 0 ? 'bg-danger/40' : 'bg-brand-200') : 'bg-line')}
            />
          ))}
        </div>
        <div className="flex justify-between gap-3 text-[13px] text-ink-3">
          <span>{t('{{paid}} of {{total}} paid', { paid: summary.paidCount, total: summary.count })}</span>
          <Link to="/payments" className="font-semibold text-brand-600 hover:text-brand-700 hover:underline">
            {t('All payments')}
          </Link>
        </div>
      </div>
    </Section>
  )
}
