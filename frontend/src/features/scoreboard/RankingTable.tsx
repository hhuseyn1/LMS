import { Avatar } from '@/components/ui/Avatar'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { EmptyState } from '@/components/ui/EmptyState'
import { cn } from '@/lib/cn'
import type { StudentRanking } from '@/types/models'
import { GradeCategoryBadge } from './gradeCategory'
import { useRole } from '@/features/auth/AuthProvider'
import { Role } from '@/types/enums'
import { t } from '@/i18n'

interface RankingTableProps {
  rows: StudentRanking[]
  caption: string
  /** Highlights the signed-in student's row. */
  highlightId?: string
}

export function RankingTable({ rows, caption, highlightId }: RankingTableProps) {
  // Students only see their peers' points, never their level.
  const showLevel = useRole() !== Role.Student
  const columns: Column<StudentRanking>[] = [
    {
      key: 'student',
      header: t('Student'),
      cell: (entry) => (
        <span className="flex items-center gap-3">
          <span className={cn('w-7 text-center text-sm font-semibold tabular-nums', entry.rank <= 3 ? 'text-brand-700' : 'text-ink-3')}>{entry.rank}</span>
          <Avatar name={entry.fullName} src={entry.photoUrl} size="sm" />
          <span className="min-w-0 truncate font-medium text-ink">
            {entry.fullName}
            {entry.patronymic ? ` ${entry.patronymic}` : ''}
            {entry.studentId === highlightId && <span className="ml-2 rounded-sm bg-brand-100 px-1.5 py-0.5 text-[11px] font-semibold text-brand-800">{t('You')}</span>}
          </span>
        </span>
      ),
    },
    ...(showLevel ? [{ key: 'category', header: t('Level'), cell: (entry: StudentRanking) => <GradeCategoryBadge category={entry.gradeCategory} /> }] : []),
    { key: 'points', header: t('Points'), align: 'right', cell: (entry) => <span className="font-semibold text-ink tabular-nums">{entry.totalPoints}</span> },
  ]

  return (
    <DataTable
      caption={caption}
      columns={columns}
      rows={rows}
      getKey={(entry) => entry.studentId}
      rowClassName={(entry) => (entry.studentId === highlightId ? 'bg-brand-50/70' : undefined)}
      empty={<EmptyState title={t('No students match your search')} />}
    />
  )
}
