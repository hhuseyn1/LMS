import { Link } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { CalendarCheck, FileCheck2, TriangleAlert } from 'lucide-react'
import { attendanceApi } from '@/api/attendance'
import { homeworkApi } from '@/api/homework'
import { studentsApi } from '@/api/people'
import { Badge } from '@/components/ui/Badge'
import { EmptyState } from '@/components/ui/EmptyState'
import { PageHeader } from '@/components/ui/PageHeader'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { Section } from '@/components/ui/Section'
import { ListSkeleton } from '@/components/ui/Skeleton'
import { useCurrentUser, useProfile } from '@/features/auth/AuthProvider'
import { formatLongDate, formatTime, today } from '@/lib/dates'
import { riskReasons } from '../watchlist/WatchlistPage'
import { t } from '@/i18n'

export default function TeacherDashboardPage() {
  const profile = useProfile()

  return (
    <>
      <PageHeader title={profile.data?.name ? t('Hello, {{name}}', { name: profile.data.name }) : t('Today')} description={formatLongDate(today())} />
      <div className="grid items-start gap-6 lg:grid-cols-[minmax(0,1fr)_24rem]">
        <TodayLessons />
        <div className="space-y-6">
          <ToReview />
          <AtRisk />
        </div>
      </div>
    </>
  )
}

function TodayLessons() {
  const user = useCurrentUser()
  const date = today()
  const query = useQuery({ queryKey: ['attendance', 'teacher-lessons', user.id, date], queryFn: () => attendanceApi.lessonsOn(user.id, date) })

  return (
    <Section title={t('Today’s lessons')} flush actions={<Link to="/calendar" className="text-[13px] font-medium text-brand-700 hover:underline">{t('Full schedule')}</Link>}>
      <QueryBoundary
        query={query}
        loading={<div className="p-5"><ListSkeleton rows={3} /></div>}
        isEmpty={(items) => items.length === 0}
        empty={<EmptyState icon={CalendarCheck} title={t('No lessons today')} description={t('Enjoy the free day, or check the schedule for what’s next.')} />}
      >
        {(items) => (
          <ul className="divide-y divide-line">
            {items.map((lesson) => (
              <li key={lesson.lessonId} className="relative flex items-center gap-4 px-4 py-3.5 hover:bg-canvas/70 sm:px-5">
                <p className="w-24 shrink-0 text-sm font-semibold text-ink tabular-nums">
                  {formatTime(lesson.startTime)} – {formatTime(lesson.endTime)}
                </p>
                <div className="min-w-0 flex-1">
                  <Link to={`/attendance?date=${date}&lesson=${lesson.lessonId}`} className="block truncate text-sm font-medium text-ink after:absolute after:inset-0 hover:text-brand-700">
                    {lesson.groupName}
                  </Link>
                  <p className="truncate text-xs text-ink-3">{[lesson.roomName, lesson.topic].filter(Boolean).join(' · ') || t('No topic yet')}</p>
                </div>
                {lesson.substituteTeacherId && <Badge tone="warning">{t('Substitute')}</Badge>}
                {!lesson.topic && <Badge tone="info">{t('Take attendance')}</Badge>}
              </li>
            ))}
          </ul>
        )}
      </QueryBoundary>
    </Section>
  )
}

function ToReview() {
  const query = useQuery({
    queryKey: ['homework', 'teaching', 'to-review'],
    queryFn: async () => {
      const page = await homeworkApi.teaching({ take: 30, activeOnly: undefined })
      return page.items.filter((homework) => homework.pendingSubmissions > 0)
    },
  })

  return (
    <Section title={t('Homework to review')} flush actions={<Link to="/homework" className="text-[13px] font-medium text-brand-700 hover:underline">{t('All homework')}</Link>}>
      <QueryBoundary
        query={query}
        loading={<div className="p-5"><ListSkeleton rows={3} /></div>}
        isEmpty={(items) => items.length === 0}
        empty={<EmptyState icon={FileCheck2} title={t('Nothing waiting')} description={t('Submitted homework that needs your review appears here.')} className="py-8" />}
      >
        {(items) => (
          <ul className="divide-y divide-line">
            {items.slice(0, 6).map((homework) => (
              <li key={homework.id} className="relative flex items-center gap-3 px-4 py-2.5 hover:bg-canvas/70 sm:px-5">
                <div className="min-w-0 flex-1">
                  <Link to={`/homework/${homework.id}`} className="block truncate text-[13px] font-medium text-ink after:absolute after:inset-0 hover:text-brand-700">
                    {homework.title}
                  </Link>
                  <p className="truncate text-xs text-ink-3">{homework.groupName}</p>
                </div>
                <Badge tone="warning" dot>{homework.pendingSubmissions} {t('to review')}</Badge>
              </li>
            ))}
          </ul>
        )}
      </QueryBoundary>
    </Section>
  )
}

function AtRisk() {
  const query = useQuery({
    queryKey: ['watchlist', 'teacher-dashboard'],
    queryFn: async () => {
      const page = await studentsApi.teacherWatchlist({ take: 500 })
      return page.items.filter((item) => riskReasons(item).length > 0).sort((a, b) => riskReasons(b).length - riskReasons(a).length)
    },
  })

  return (
    <Section title={t('Students needing attention')} flush actions={<Link to="/watchlist" className="text-[13px] font-medium text-brand-700 hover:underline">{t('Watchlist')}</Link>}>
      <QueryBoundary
        query={query}
        loading={<div className="p-5"><ListSkeleton rows={3} /></div>}
        isEmpty={(items) => items.length === 0}
        empty={<EmptyState icon={TriangleAlert} title={t('No one is flagged')} description={t('Students with repeated absences, missing homework or low grades appear here.')} className="py-8" />}
      >
        {(items) => (
          <ul className="divide-y divide-line">
            {items.slice(0, 5).map((item) => (
              <li key={item.studentId} className="relative px-4 py-2.5 hover:bg-canvas/70 sm:px-5">
                <Link to={`/students/${item.studentId}`} className="block truncate text-[13px] font-medium text-ink after:absolute after:inset-0 hover:text-brand-700">
                  {item.fullName}
                </Link>
                <p className="truncate text-xs text-ink-3">{item.groupName} · {riskReasons(item).join(' · ')}</p>
              </li>
            ))}
          </ul>
        )}
      </QueryBoundary>
    </Section>
  )
}
