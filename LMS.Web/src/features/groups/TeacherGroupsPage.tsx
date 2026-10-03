import { useQuery } from '@tanstack/react-query'
import { UsersRound } from 'lucide-react'
import { groupsApi } from '@/api/groups'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { EmptyState } from '@/components/ui/EmptyState'
import { PageHeader } from '@/components/ui/PageHeader'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { Section } from '@/components/ui/Section'
import { TableSkeleton } from '@/components/ui/Skeleton'
import type { Group } from '@/types/models'
import { t } from '@/i18n'

export default function TeacherGroupsPage() {
  const query = useQuery({ queryKey: ['groups', 'teaching'], queryFn: () => groupsApi.teaching({ take: 30 }) })

  const columns: Column<Group>[] = [
    { key: 'name', header: t('Group'), cell: (group) => group.name },
    { key: 'faculty', header: t('Faculty'), hideBelow: 'md', cell: (group) => group.facultyName ?? <span className="text-ink-4">—</span> },
    { key: 'course', header: t('Course'), hideBelow: 'lg', cell: (group) => group.courseName ?? <span className="text-ink-4">—</span> },
    { key: 'students', header: t('Students'), align: 'right', cell: (group) => group.students.length },
  ]

  return (
    <>
      <PageHeader title={t('Groups')} description={t('The groups you teach.')} />
      <Section flush>
        <QueryBoundary query={query} loading={<TableSkeleton rows={4} columns={4} />}>
          {(page) => (
            <DataTable
              caption={t('Your groups')}
              columns={columns}
              rows={[...page.items]}
              getKey={(group) => group.id}
              rowHref={(group) => `/groups/${group.id}`}
              empty={<EmptyState icon={UsersRound} title={t('You aren’t teaching any group yet')} description={t('When the office assigns you to a group it will appear here.')} />}
            />
          )}
        </QueryBoundary>
      </Section>
    </>
  )
}
