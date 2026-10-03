import { useParams } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { groupsApi } from '@/api/groups'
import { Badge } from '@/components/ui/Badge'
import { ButtonLink } from '@/components/ui/Button'
import { PageHeader } from '@/components/ui/PageHeader'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { Tabs } from '@/components/ui/Tabs'
import { useTabParam } from '@/hooks/useTabParam'
import { GeneralTab } from './tabs/GeneralTab'
import { LessonsTab } from './tabs/LessonsTab'
import { ScheduleTab } from './tabs/ScheduleTab'
import { StudentsTab } from './tabs/StudentsTab'
import { TeachersTab } from './tabs/TeachersTab'
import { t } from '@/i18n'

const TABS = ['general', 'students', 'teachers', 'lessons', 'schedule'] as const
type TabId = (typeof TABS)[number]

export default function GroupDetailPage() {
  const { groupId = '' } = useParams()
  const [tab, setTab] = useTabParam<TabId>(TABS, 'general')
  const query = useQuery({ queryKey: ['groups', 'detail', groupId], queryFn: () => groupsApi.get(groupId) })

  return (
    <QueryBoundary query={query}>
      {(group) => (
        <>
          <PageHeader
            breadcrumbs={[{ label: t('Groups'), to: '/groups' }, { label: group.name ?? t('Group') }]}
            title={group.name ?? t('Group')}
            meta={group.isDefault ? <Badge tone="brand">{t('Default group')}</Badge> : undefined}
            description={[group.facultyName, group.courseName].filter(Boolean).join(' · ') || t('No faculty or course set')}
            actions={<ButtonLink to={`/exams?groupId=${group.id}`}>{t('Exams')}</ButtonLink>}
          />
          <Tabs
            label={t('Group sections')}
            active={tab}
            onChange={(id) => setTab(id as TabId)}
            tabs={[
              { id: 'general', label: t('General') },
              { id: 'students', label: t('Students'), count: group.students.length },
              { id: 'teachers', label: t('Teachers'), count: group.teachers.length },
              { id: 'lessons', label: t('Lessons') },
              { id: 'schedule', label: t('Weekly schedule') },
            ]}
          >
            {tab === 'general' && <GeneralTab group={group} />}
            {tab === 'students' && <StudentsTab group={group} />}
            {tab === 'teachers' && <TeachersTab group={group} />}
            {tab === 'lessons' && <LessonsTab groupId={group.id} />}
            {tab === 'schedule' && <ScheduleTab groupId={group.id} />}
          </Tabs>
        </>
      )}
    </QueryBoundary>
  )
}
