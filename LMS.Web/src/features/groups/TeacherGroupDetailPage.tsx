import { useState } from 'react'
import { useParams } from 'react-router-dom'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { GraduationCap } from 'lucide-react'
import { groupsApi } from '@/api/groups'
import { studentsApi } from '@/api/people'
import { Avatar } from '@/components/ui/Avatar'
import { ButtonLink } from '@/components/ui/Button'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorState } from '@/components/ui/ErrorState'
import { PageHeader } from '@/components/ui/PageHeader'
import { Pagination } from '@/components/ui/Pagination'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { SearchInput } from '@/components/ui/SearchInput'
import { Section } from '@/components/ui/Section'
import { Tabs } from '@/components/ui/Tabs'
import { Toolbar } from '@/components/ui/Toolbar'
import { useTabParam } from '@/hooks/useTabParam'
import { useTableState } from '@/hooks/useTableState'
import { fullName } from '@/lib/format'
import type { Student } from '@/types/models'
import { RankingTable } from '../scoreboard/RankingTable'
import { StudentStatusBadge } from '../students/status'
import { t } from '@/i18n'

const TABS = ['students', 'ranking'] as const
type TabId = (typeof TABS)[number]

export default function TeacherGroupDetailPage() {
  const { groupId = '' } = useParams()
  const [tab, setTab] = useTabParam<TabId>(TABS, 'students')
  const group = useQuery({ queryKey: ['groups', 'teaching-detail', groupId], queryFn: () => groupsApi.teachingGet(groupId) })

  return (
    <QueryBoundary query={group}>
      {(data) => (
        <>
          <PageHeader
            breadcrumbs={[{ label: t('Groups'), to: '/groups' }, { label: data.name ?? t('Group') }]}
            title={data.name ?? t('Group')}
            description={[data.facultyName, data.courseName].filter(Boolean).join(' · ') || undefined}
            actions={
              <>
                <ButtonLink to={`/exams?groupId=${data.id}`}>{t('Exams')}</ButtonLink>
                <ButtonLink to="/homework">{t('Homework')}</ButtonLink>
              </>
            }
          />
          <Tabs
            label={t('Group sections')}
            active={tab}
            onChange={(id) => setTab(id as TabId)}
            tabs={[
              { id: 'students', label: t('Students') },
              { id: 'ranking', label: t('Ranking') },
            ]}
          >
            {tab === 'students' ? <GroupStudents groupId={groupId} /> : <GroupRanking groupId={groupId} />}
          </Tabs>
        </>
      )}
    </QueryBoundary>
  )
}

function GroupStudents({ groupId }: { groupId: string }) {
  const table = useTableState({ sort: { key: 'Surname', desc: false } })
  const query = useQuery({
    queryKey: ['groups', 'students', groupId, table.params, table.debouncedSearch],
    queryFn: () => groupsApi.students(groupId, { ...table.params, search: table.debouncedSearch || undefined }),
    placeholderData: keepPreviousData,
  })

  const columns: Column<Student>[] = [
    {
      key: 'student',
      header: t('Student'),
      sortKey: 'Surname',
      cell: (student) => (
        <span className="flex items-center gap-3">
          <Avatar name={fullName(student)} src={student.photoUrl} size="sm" />
          <span className="min-w-0">
            <span className="block truncate">{fullName(student)}</span>
            <span className="block truncate text-xs font-normal text-ink-3">{student.email}</span>
          </span>
        </span>
      ),
    },
    { key: 'status', header: t('Status'), cell: (student) => <StudentStatusBadge student={student} /> },
    { key: 'phone', header: t('Phone'), hideBelow: 'lg', cell: (student) => student.phoneNumber ?? <span className="text-ink-4">—</span> },
  ]

  return (
    <Section flush>
      <Toolbar>
        <SearchInput className="sm:w-72" value={table.search} onChange={table.setSearch} label={t('Search students in this group')} placeholder={t('Search name or email')} />
      </Toolbar>
      {query.isError ? (
        <ErrorState error={query.error} onRetry={() => void query.refetch()} />
      ) : (
        <>
          <DataTable
            caption={t('Students in this group')}
            columns={columns}
            rows={query.data ? [...query.data.items] : []}
            getKey={(student) => student.id}
            loading={query.isPending}
            rowHref={(student) => `/students/${student.id}`}
            sort={table.sort}
            onSortChange={table.setSort}
            empty={<EmptyState icon={GraduationCap} title={table.debouncedSearch ? t('No students match your search') : t('No students in this group')} />}
          />
          <Pagination page={table.page} pageSize={table.pageSize} total={query.data?.count ?? 0} onPageChange={table.setPage} onPageSizeChange={table.setPageSize} />
        </>
      )}
    </Section>
  )
}

function GroupRanking({ groupId }: { groupId: string }) {
  const [search, setSearch] = useState('')
  const query = useQuery({ queryKey: ['scoreboard', 'group', groupId], queryFn: () => studentsApi.groupRanking(groupId) })

  return (
    <Section flush>
      <Toolbar>
        <SearchInput className="sm:w-72" value={search} onChange={setSearch} label={t('Search ranking')} placeholder={t('Search by name')} />
      </Toolbar>
      <QueryBoundary query={query} isEmpty={(rows) => rows.length === 0} empty={<EmptyState title={t('No ranking data yet')} description={t('Points appear once students are graded.')} />}>
        {(rows) => (
          <RankingTable
            caption={t('Group ranking')}
            rows={rows.filter((row) => !search.trim() || `${row.fullName} ${row.patronymic ?? ''}`.toLowerCase().includes(search.trim().toLowerCase()))}
          />
        )}
      </QueryBoundary>
    </Section>
  )
}
