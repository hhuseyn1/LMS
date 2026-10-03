import { useQuery } from '@tanstack/react-query'
import { Route } from 'lucide-react'
import { tracksApi } from '@/api/content'
import { EmptyState } from '@/components/ui/EmptyState'
import { PageHeader } from '@/components/ui/PageHeader'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { ListSkeleton } from '@/components/ui/Skeleton'
import { EnrollmentList } from './EnrollmentList'
import { t } from '@/i18n'

export default function StudentRoadmapPage() {
  const query = useQuery({ queryKey: ['tracks', 'mine'], queryFn: tracksApi.myTracks })

  return (
    <>
      <PageHeader title={t('Roadmap')} description={t('The tracks you are enrolled in and your progress through each course.')} />
      <QueryBoundary
        query={query}
        loading={<ListSkeleton rows={4} />}
        isEmpty={(items) => items.length === 0}
        empty={<EmptyState icon={Route} title={t('No tracks assigned yet')} description={t('Your manager enrolls you in a track. Once they do, your courses will appear here.')} className="py-20" />}
      >
        {(items) => <EnrollmentList enrollments={items} />}
      </QueryBoundary>
    </>
  )
}
