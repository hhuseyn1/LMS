import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { ClipboardCheck } from 'lucide-react'
import { attendanceApi } from '@/api/attendance'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { EmptyState } from '@/components/ui/EmptyState'
import { PageHeader } from '@/components/ui/PageHeader'
import { ProgressBar } from '@/components/ui/ProgressBar'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { Section } from '@/components/ui/Section'
import { SegmentedControl } from '@/components/ui/SegmentedControl'
import { TableSkeleton } from '@/components/ui/Skeleton'
import { useCurrentUser } from '@/features/auth/AuthProvider'
import { formatDate, formatTimeRange, formatWeekday } from '@/lib/dates'
import { percent } from '@/lib/format'
import { AttendanceStatus } from '@/types/enums'
import type { AttendanceHistoryItem } from '@/types/models'
import { AttendanceBadge, MarkBadge } from './status'
import { t } from '@/i18n'

type Filter = 'all' | 'present' | 'late' | 'absent'

const FILTERS: Record<Filter, (item: AttendanceHistoryItem) => boolean> = {
  all: () => true,
  present: (item) => item.status === AttendanceStatus.Present,
  late: (item) => item.status === AttendanceStatus.Late,
  absent: (item) => item.status === AttendanceStatus.Absent,
}

export default function StudentAttendancePage() {
  const user = useCurrentUser()
  const [filter, setFilter] = useState<Filter>('all')
  const query = useQuery({ queryKey: ['attendance', 'student', user.id], queryFn: () => attendanceApi.studentHistory(user.id) })

  const columns: Column<AttendanceHistoryItem>[] = [
    { key: 'date', header: t('Date'), cell: (item) => <span className="font-medium text-ink">{formatWeekday(item.date)}, {formatDate(item.date)}</span> },
    { key: 'time', header: t('Time'), cell: (item) => formatTimeRange(item.startTime, item.duration) },
    { key: 'topic', header: t('Topic'), hideBelow: 'lg', cell: (item) => item.topic ?? <span className="text-ink-4">—</span> },
    { key: 'teacher', header: t('Teacher'), hideBelow: 'md', cell: (item) => item.teacherFullName },
    { key: 'status', header: t('Status'), cell: (item) => <AttendanceBadge status={item.status} /> },
    { key: 'mark', header: t('Mark'), align: 'right', cell: (item) => <MarkBadge mark={item.mark} /> },
  ]

  return (
    <>
      <PageHeader title={t('Attendance')} description={t('Every lesson you have had, whether you attended, and the mark you received.')} />
      <QueryBoundary
        query={query}
        loading={<Section flush><TableSkeleton rows={6} columns={5} /></Section>}
        isEmpty={(items) => items.length === 0}
        empty={<Section><EmptyState icon={ClipboardCheck} title={t('No lessons yet')} description={t('Your attendance appears here after your first lesson.')} /></Section>}
      >
        {(items) => {
          const count = (status: AttendanceStatus) => items.filter((item) => item.status === status).length
          const attended = count(AttendanceStatus.Present) + count(AttendanceStatus.Late)
          const rate = percent(attended, items.length)
          const marks = items.filter((item) => item.mark !== null).map((item) => item.mark as number)
          const average = marks.length ? marks.reduce((sum, mark) => sum + mark, 0) / marks.length : null
          const rows = items.filter(FILTERS[filter])

          return (
            <div className="space-y-6">
              <dl className="grid grid-cols-2 gap-x-6 gap-y-5 rounded-lg border border-line bg-surface p-5 sm:grid-cols-4">
                <div className="col-span-2 sm:col-span-1">
                  <dt className="text-xs font-medium text-ink-3">{t('Attendance')}</dt>
                  <dd className="mt-1 text-2xl font-semibold tracking-tight text-ink tabular-nums">{rate}%</dd>
                  <ProgressBar className="mt-2" value={rate} tone={rate >= 85 ? 'success' : rate >= 70 ? 'warning' : 'danger'} label={t('Attendance rate')} />
                </div>
                <div>
                  <dt className="text-xs font-medium text-ink-3">{t('Present')}</dt>
                  <dd className="mt-1 text-2xl font-semibold tracking-tight text-ink tabular-nums">{count(AttendanceStatus.Present)}</dd>
                </div>
                <div>
                  <dt className="text-xs font-medium text-ink-3">{t('Late / absent')}</dt>
                  <dd className="mt-1 text-2xl font-semibold tracking-tight text-ink tabular-nums">
                    {count(AttendanceStatus.Late)} <span className="text-ink-4">/</span> {count(AttendanceStatus.Absent)}
                  </dd>
                </div>
                <div>
                  <dt className="text-xs font-medium text-ink-3">{t('Average mark')}</dt>
                  <dd className="mt-1 text-2xl font-semibold tracking-tight text-ink tabular-nums">{average === null ? '—' : average.toFixed(1)}</dd>
                </div>
              </dl>

              <Section
                flush
                title={t('Lessons ({{length}})', { length: rows.length })}
                actions={
                  <SegmentedControl
                    label={t('Filter by status')}
                    value={filter}
                    onChange={setFilter}
                    options={[
                      { value: 'all', label: t('All') },
                      { value: 'present', label: t('Present') },
                      { value: 'late', label: t('Late') },
                      { value: 'absent', label: t('Absent') },
                    ]}
                  />
                }
              >
                <DataTable
                  caption={t('Attendance history')}
                  columns={columns}
                  rows={rows}
                  getKey={(item) => item.lessonId}
                  empty={<EmptyState title={t('No lessons with this status')} />}
                />
              </Section>
            </div>
          )
        }}
      </QueryBoundary>
    </>
  )
}
