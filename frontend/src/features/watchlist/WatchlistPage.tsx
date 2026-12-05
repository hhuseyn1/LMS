import { useMemo, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { TriangleAlert } from 'lucide-react'
import { studentsApi } from '@/api/people'
import { Badge } from '@/components/ui/Badge'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { EmptyState } from '@/components/ui/EmptyState'
import { PageHeader } from '@/components/ui/PageHeader'
import { ProgressBar } from '@/components/ui/ProgressBar'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { SearchInput } from '@/components/ui/SearchInput'
import { Section } from '@/components/ui/Section'
import { Checkbox, Select } from '@/components/ui/controls'
import { TableSkeleton } from '@/components/ui/Skeleton'
import { Toolbar } from '@/components/ui/Toolbar'
import { useRole } from '@/features/auth/AuthProvider'
import { percent } from '@/lib/format'
import { Role } from '@/types/enums'
import type { WatchlistItem } from '@/types/models'
import { GradeCategoryBadge } from '../scoreboard/gradeCategory'
import { t } from '@/i18n'

/** Why a student needs attention, as short human-readable reasons. */
export function riskReasons(item: WatchlistItem): string[] {
  const reasons: string[] = []
  if (item.consecutiveAbsences >= 3) reasons.push(t('{{count}} absences in a row', { count: item.consecutiveAbsences }))
  if (item.missingHomeworkCount > 3) reasons.push(t('{{count}} homework missing', { count: item.missingHomeworkCount }))
  if (item.averageGrade < 7) reasons.push(t('Average grade {{grade}}', { grade: item.averageGrade.toFixed(1) }))
  return reasons
}

function attendance(item: WatchlistItem) {
  return item.totalLessons > 0 ? percent(item.totalLessons - item.absenceCount, item.totalLessons) : 100
}

export default function WatchlistPage() {
  const role = useRole()
  const isTeacher = role === Role.Teacher
  const [group, setGroup] = useState('')
  const [search, setSearch] = useState('')
  const [riskOnly, setRiskOnly] = useState(false)

  const query = useQuery({
    queryKey: ['watchlist', isTeacher ? 'teacher' : 'staff'],
    queryFn: () => (isTeacher ? studentsApi.teacherWatchlist({ take: 500 }) : studentsApi.watchlist({ take: 500 })),
  })

  const groups = useMemo(
    () => [...new Set((query.data?.items ?? []).map((item) => item.groupName).filter((name): name is string => Boolean(name)))].sort(),
    [query.data],
  )

  const rows = useMemo(() => {
    const term = search.trim().toLowerCase()
    return [...(query.data?.items ?? [])]
      .filter((item) => !group || item.groupName === group)
      .filter((item) => !term || `${item.fullName} ${item.patronymic ?? ''}`.toLowerCase().includes(term))
      .filter((item) => !riskOnly || riskReasons(item).length > 0)
      .sort((a, b) => riskReasons(b).length - riskReasons(a).length || a.fullName.localeCompare(b.fullName))
  }, [query.data, group, search, riskOnly])

  const columns: Column<WatchlistItem>[] = [
    {
      key: 'student',
      header: t('Student'),
      cell: (item) => (
        <span>
          {item.fullName}
          {item.patronymic ? ` ${item.patronymic}` : ''}
          {riskReasons(item).length > 0 && (
            <span className="mt-1 flex flex-wrap gap-1.5">
              {riskReasons(item).map((reason) => (
                <Badge key={reason} tone="danger">{reason}</Badge>
              ))}
            </span>
          )}
        </span>
      ),
    },
    { key: 'group', header: t('Group'), cell: (item) => item.groupName ?? <span className="text-ink-4">—</span> },
    {
      key: 'attendance',
      header: t('Attendance'),
      cell: (item) => {
        const value = attendance(item)
        return (
          <span className="flex items-center gap-2.5">
            <ProgressBar className="w-16 max-md:hidden" value={value} tone={value >= 85 ? 'success' : value >= 70 ? 'warning' : 'danger'} label={t('Attendance {{value}}%', { value })} />
            <span className="w-9 text-[13px] tabular-nums">{value}%</span>
          </span>
        )
      },
    },
    { key: 'homework', header: t('Missing homework'), hideBelow: 'lg', cell: (item) => (item.missingHomeworkCount > 0 ? <Badge tone={item.missingHomeworkCount > 3 ? 'danger' : 'warning'}>{item.missingHomeworkCount}</Badge> : <span className="text-ink-4">0</span>) },
    { key: 'grade', header: t('Avg. grade'), hideBelow: 'lg', cell: (item) => item.averageGrade.toFixed(1) },
    { key: 'points', header: t('Points'), align: 'right', cell: (item) => <span className="inline-flex items-center gap-2"><span className="font-medium text-ink tabular-nums">{item.totalPoints}</span><GradeCategoryBadge category={item.gradeCategory} /></span> },
  ]

  return (
    <>
      <PageHeader
        title={t('Watchlist')}
        description={isTeacher ? t('How the students in your groups are doing, with those who need attention first.') : t('Attendance, homework and grades across all groups, with those who need attention first.')}
      />
      <Section flush>
        <Toolbar>
          <SearchInput className="sm:w-64" value={search} onChange={setSearch} label={t('Search students')} placeholder={t('Search by name')} />
          <div className="sm:w-52">
            <Select aria-label={t('Group')} value={group} onChange={(event) => setGroup(event.target.value)}>
              <option value="">{t('All groups')}</option>
              {groups.map((name) => (
                <option key={name} value={name}>{name}</option>
              ))}
            </Select>
          </div>
          <Checkbox label={t('At risk only')} checked={riskOnly} onChange={(event) => setRiskOnly(event.target.checked)} className="sm:ml-1" />
        </Toolbar>
        <QueryBoundary query={query} loading={<TableSkeleton rows={6} columns={5} />}>
          {() => (
            <>
              <DataTable
                caption={t('Student watchlist')}
                columns={columns}
                rows={rows}
                getKey={(item) => item.studentId}
                rowHref={(item) => `/students/${item.studentId}`}
                rowClassName={(item) => (riskReasons(item).length > 0 ? 'bg-danger-soft/30' : undefined)}
                empty={<EmptyState icon={TriangleAlert} title={riskOnly || search || group ? t('No students match your filters') : t('No students to show')} description={riskOnly ? t('Nobody is currently flagged as at risk.') : undefined} />}
              />
              <p className="border-t border-line px-4 py-3 text-xs text-ink-3">
                {t('A student is flagged when they have 3 or more absences in a row, more than 3 missing homework tasks, or an average grade below 7.')}
              </p>
            </>
          )}
        </QueryBoundary>
      </Section>
    </>
  )
}
