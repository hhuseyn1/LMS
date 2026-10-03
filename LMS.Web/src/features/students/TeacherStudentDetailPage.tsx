import { useState } from 'react'
import { useParams } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { MessageSquareText } from 'lucide-react'
import { studentsApi } from '@/api/people'
import { Avatar } from '@/components/ui/Avatar'
import { Button } from '@/components/ui/Button'
import { DescriptionList } from '@/components/ui/DescriptionList'
import { EmptyState } from '@/components/ui/EmptyState'
import { Field } from '@/components/ui/Field'
import { Textarea } from '@/components/ui/controls'
import { PageHeader } from '@/components/ui/PageHeader'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { Section } from '@/components/ui/Section'
import { ListSkeleton } from '@/components/ui/Skeleton'
import { useAppMutation } from '@/hooks/useAppMutation'
import { formatDate, formatDateTime } from '@/lib/dates'
import { fullName } from '@/lib/format'
import { StudentStatusBadge } from './status'
import { t } from '@/i18n'

export default function TeacherStudentDetailPage() {
  const { studentId = '' } = useParams()
  const student = useQuery({ queryKey: ['students', 'detail', studentId], queryFn: () => studentsApi.get(studentId) })

  return (
    <QueryBoundary query={student}>
      {(data) => {
        const name = fullName(data)
        return (
          <>
            <PageHeader
              breadcrumbs={[{ label: t('Students'), to: '/students' }, { label: name }]}
              title={name}
              meta={<StudentStatusBadge student={data} />}
              description={data.groupName ?? t('Not assigned to a group')}
            />
            <div className="grid items-start gap-6 lg:grid-cols-[22rem_minmax(0,1fr)]">
              <Section title={t('Details')}>
                <div className="mb-5 flex justify-center">
                  <Avatar name={name} src={data.photoUrl} size="xl" />
                </div>
                <DescriptionList
                  columns={1}
                  items={[
                    { label: t('Group'), value: data.groupName },
                    { label: t('Email'), value: data.email },
                    { label: t('Phone'), value: data.phoneNumber },
                    { label: t('Joined'), value: formatDate(data.created) },
                  ]}
                />
              </Section>
              <Comments studentId={studentId} />
            </div>
          </>
        )
      }}
    </QueryBoundary>
  )
}

function Comments({ studentId }: { studentId: string }) {
  const [draft, setDraft] = useState('')
  const query = useQuery({ queryKey: ['students', 'comments', studentId], queryFn: () => studentsApi.comments(studentId) })

  const add = useAppMutation((content: string) => studentsApi.addComment(studentId, content), {
    success: t('Comment added.'),
    invalidate: [['students', 'comments', studentId]],
    onSuccess: () => setDraft(''),
  })

  return (
    <Section title={t('Notes')} description={t('Comments are visible to the student and to the office.')}>
      <form
        noValidate
        className="space-y-3"
        onSubmit={(event) => {
          event.preventDefault()
          if (draft.trim()) add.mutate(draft.trim())
        }}
      >
        <Field label={t('Add a note')} hideLabel>
          <Textarea rows={3} maxLength={1000} placeholder={t('Write a note about this student…')} value={draft} onChange={(event) => setDraft(event.target.value)} />
        </Field>
        <div className="flex justify-end">
          <Button type="submit" variant="primary" disabled={!draft.trim()} loading={add.isPending}>
            {t('Add note')}
          </Button>
        </div>
      </form>

      <div className="mt-6 border-t border-line pt-5">
        <QueryBoundary
          query={query}
          loading={<ListSkeleton rows={3} />}
          isEmpty={(items) => items.length === 0}
          empty={<EmptyState icon={MessageSquareText} title={t('No notes yet')} className="py-6" />}
        >
          {(items) => (
            <ul className="space-y-5">
              {items.map((comment) => (
                <li key={comment.id} className="flex gap-3">
                  <Avatar name={comment.teacherFullName} size="sm" />
                  <div className="min-w-0 flex-1">
                    <p className="text-[13px]">
                      <span className="font-medium text-ink">{comment.teacherFullName}</span>
                      <span className="ml-2 text-xs text-ink-3">{formatDateTime(comment.createdAt)}</span>
                    </p>
                    <p className="mt-0.5 text-sm whitespace-pre-wrap text-ink-2">{comment.content}</p>
                  </div>
                </li>
              ))}
            </ul>
          )}
        </QueryBoundary>
      </div>
    </Section>
  )
}
