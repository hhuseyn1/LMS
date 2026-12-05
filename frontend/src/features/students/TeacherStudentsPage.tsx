import { useMemo, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { GraduationCap } from 'lucide-react'
import { studentsApi } from '@/api/people'
import { Avatar } from '@/components/ui/Avatar'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { EmptyState } from '@/components/ui/EmptyState'
import { PageHeader } from '@/components/ui/PageHeader'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { SearchInput } from '@/components/ui/SearchInput'
import { Section } from '@/components/ui/Section'
import { Select } from '@/components/ui/controls'
import { TableSkeleton } from '@/components/ui/Skeleton'
import { Toolbar } from '@/components/ui/Toolbar'
import { fullName } from '@/lib/format'
import type { Student } from '@/types/models'
import { StudentStatusBadge } from './status'
import { t } from '@/i18n'

export default function TeacherStudentsPage() {
  const [search, setSearch] = useState('')
  const [group, setGroup] = useState('')
  const query = useQuery({ queryKey: ['students', 'mine'], queryFn: studentsApi.mine })

  const groups = useMemo(() => [...new Set((query.data ?? []).map((student) => student.groupName).filter((name): name is string => Boolean(name)))].sort(), [query.data])
  const rows = useMemo(() => {
    const term = search.trim().toLowerCase()
    return (query.data ?? []).filter(
      (student) => (!group || student.groupName === group) && (!term || fullName(student).toLowerCase().includes(term)),
    )
  }, [query.data, search, group])

  const columns: Column<Student>[] = [
    {
      key: 'student',
      header: t('Student'),
      cell: (student) => (
        <span className="flex items-center gap-3">
          <Avatar name={fullName(student)} src={student.photoUrl} size="sm" />
          <span className="truncate">{fullName(student)}</span>
        </span>
      ),
    },
    { key: 'group', header: t('Group'), cell: (student) => student.groupName },
    { key: 'status', header: t('Status'), cell: (student) => <StudentStatusBadge student={student} /> },
  ]

  return (
    <>
      <PageHeader title={t('Students')} description={t('Students in the groups you teach.')} />
      <Section flush>
        <Toolbar>
          <SearchInput className="sm:w-72" value={search} onChange={setSearch} label={t('Search students')} placeholder={t('Search by name')} />
          <div className="sm:w-52">
            <Select aria-label={t('Group')} value={group} onChange={(event) => setGroup(event.target.value)}>
              <option value="">{t('All groups')}</option>
              {groups.map((name) => (
                <option key={name} value={name}>{name}</option>
              ))}
            </Select>
          </div>
        </Toolbar>
        <QueryBoundary query={query} loading={<TableSkeleton rows={6} columns={3} />}>
          {(all) => (
            <DataTable
              caption={t('Your students')}
              columns={columns}
              rows={rows}
              getKey={(student) => student.id}
              rowHref={(student) => `/students/${student.id}`}
              empty={
                <EmptyState
                  icon={GraduationCap}
                  title={all.length === 0 ? t('No students yet') : t('No students match your filters')}
                  description={all.length === 0 ? t('Students appear here once they join groups you teach.') : undefined}
                />
              }
            />
          )}
        </QueryBoundary>
      </Section>
    </>
  )
}
