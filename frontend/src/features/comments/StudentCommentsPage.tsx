import { useQuery } from '@tanstack/react-query'
import { MessageSquareText } from 'lucide-react'
import { studentsApi } from '@/api/people'
import { Avatar } from '@/components/ui/Avatar'
import { EmptyState } from '@/components/ui/EmptyState'
import { PageHeader } from '@/components/ui/PageHeader'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { ListSkeleton } from '@/components/ui/Skeleton'
import { formatDateTime } from '@/lib/dates'
import { t } from '@/i18n'

export default function StudentCommentsPage() {
  const query = useQuery({ queryKey: ['comments', 'mine'], queryFn: studentsApi.myComments })

  return (
    <>
      <PageHeader title={t('Teacher comments')} description={t('Notes your teachers have left about you.')} />
      <QueryBoundary
        query={query}
        loading={<ListSkeleton rows={3} />}
        isEmpty={(items) => items.length === 0}
        empty={<EmptyState icon={MessageSquareText} title={t('No comments yet')} description={t('When a teacher leaves a note about you, it will show up here.')} className="py-20" />}
      >
        {(items) => (
          <ul className="max-w-3xl divide-y divide-line rounded-lg border border-line bg-surface">
            {items.map((comment) => (
              <li key={comment.id} className="flex gap-3.5 p-4 sm:p-5">
                <Avatar name={comment.teacherFullName} size="md" />
                <div className="min-w-0 flex-1">
                  <p className="flex flex-wrap items-baseline gap-x-3 text-sm">
                    <span className="font-semibold text-ink">{comment.teacherFullName}</span>
                    <time className="text-xs text-ink-3" dateTime={comment.createdAt}>{formatDateTime(comment.createdAt)}</time>
                  </p>
                  <p className="mt-1 text-sm leading-relaxed whitespace-pre-wrap text-ink-2">{comment.content}</p>
                </div>
              </li>
            ))}
          </ul>
        )}
      </QueryBoundary>
    </>
  )
}
