import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { Pencil, Play, Plus, Radio, Trash2, Zap } from 'lucide-react'
import { groupsApi } from '@/api/groups'
import { quizzesApi } from '@/api/quizzes'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { useConfirm } from '@/components/ui/ConfirmProvider'
import { EmptyState } from '@/components/ui/EmptyState'
import { Field } from '@/components/ui/Field'
import { Select } from '@/components/ui/controls'
import { PageHeader } from '@/components/ui/PageHeader'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { Section } from '@/components/ui/Section'
import { ListSkeleton } from '@/components/ui/Skeleton'
import { useAppMutation } from '@/hooks/useAppMutation'
import { formatDate } from '@/lib/dates'
import type { Quiz } from '@/types/quiz'
import { t } from '@/i18n'
import { QuizFormDialog } from './QuizFormDialog'

export function TeacherQuizzesPage() {
  const navigate = useNavigate()
  const confirm = useConfirm()
  const [groupId, setGroupId] = useState('')
  const [editor, setEditor] = useState<{ open: boolean; quizId?: string }>({ open: false })

  const groups = useQuery({
    queryKey: ['groups', 'teaching', 'all'],
    queryFn: () => groupsApi.teaching({ take: 30 }).then((page) => page.items),
  })

  const quizzes = useQuery({
    queryKey: ['quizzes', 'mine', groupId],
    queryFn: () => quizzesApi.mine(groupId || undefined),
  })

  const start = useAppMutation((quizId: string) => quizzesApi.startSession(quizId), {
    invalidate: [['quizzes']],
    onSuccess: (sessionId) => navigate(`/quizzes/host/${sessionId}`),
  })

  const remove = useAppMutation((quizId: string) => quizzesApi.remove(quizId), {
    success: t('Quiz deleted'),
    invalidate: [['quizzes']],
  })

  async function confirmDelete(quiz: Quiz) {
    const ok = await confirm({
      title: t('Delete quiz?'),
      message: t('“{{title}}” and the results of its past sessions will be deleted.', { title: quiz.title }),
      confirmLabel: t('Delete'),
      tone: 'danger',
    })
    if (ok) remove.mutate(quiz.id)
  }

  return (
    <>
      <PageHeader
        title={t('Quizzes')}
        description={t('Write questions ahead of time, then run the quiz live in class. Students answer on their own screens.')}
        actions={
          <Button variant="primary" icon={<Plus className="size-4" />} onClick={() => setEditor({ open: true })}>
            {t('New quiz')}
          </Button>
        }
      />

      <div className="mb-5 max-w-xs">
        <Field label={t('Group')}>
          <Select value={groupId} onChange={(event) => setGroupId(event.target.value)}>
            <option value="">{t('All my groups')}</option>
            {groups.data?.map((group) => (
              <option key={group.id} value={group.id}>{group.name}</option>
            ))}
          </Select>
        </Field>
      </div>

      <Section flush>
        <QueryBoundary
          query={quizzes}
          loading={<div className="p-5"><ListSkeleton rows={3} /></div>}
          isEmpty={(items) => items.length === 0}
          empty={
            <EmptyState
              icon={Zap}
              title={t('No quizzes yet')}
              description={t('Create a quiz, pick its topic and add questions. On the day, start a live session from here.')}
              action={<Button variant="primary" icon={<Plus className="size-4" />} onClick={() => setEditor({ open: true })}>{t('New quiz')}</Button>}
            />
          }
        >
          {(items) => (
            <ul className="divide-y divide-line">
              {items.map((quiz) => (
                <li key={quiz.id} className="flex flex-wrap items-center gap-4 px-4 py-4 sm:px-5">
                  <div className="min-w-0 flex-1">
                    <div className="flex flex-wrap items-center gap-2">
                      <span className="font-medium text-ink">{quiz.title}</span>
                      {quiz.activeSessionId && <Badge tone="danger" dot>{t('Live')}</Badge>}
                    </div>
                    <p className="mt-0.5 text-sm text-ink-2">
                      {t('Topic')}: {quiz.topic}
                    </p>
                    <p className="mt-0.5 text-xs text-ink-3">
                      {quiz.groupName} · {t('{{count}} questions', { count: quiz.questionCount })}
                      {quiz.lastRunAt ? ` · ${t('Last run {{date}}', { date: formatDate(quiz.lastRunAt) })}` : ''}
                    </p>
                  </div>
                  <div className="flex flex-wrap items-center gap-2">
                    {quiz.activeSessionId ? (
                      <Button variant="primary" icon={<Radio className="size-4" />} onClick={() => navigate(`/quizzes/host/${quiz.activeSessionId}`)}>
                        {t('Return to live session')}
                      </Button>
                    ) : (
                      <Button
                        variant="primary"
                        icon={<Play className="size-4" />}
                        loading={start.isPending && start.variables === quiz.id}
                        disabled={quiz.questionCount === 0}
                        onClick={() => start.mutate(quiz.id)}
                      >
                        {t('Start session')}
                      </Button>
                    )}
                    <Button icon={<Pencil className="size-4" />} disabled={Boolean(quiz.activeSessionId)} onClick={() => setEditor({ open: true, quizId: quiz.id })}>
                      {t('Edit')}
                    </Button>
                    <Button variant="danger-outline" icon={<Trash2 className="size-4" />} disabled={Boolean(quiz.activeSessionId)} onClick={() => void confirmDelete(quiz)}>
                      {t('Delete')}
                    </Button>
                  </div>
                </li>
              ))}
            </ul>
          )}
        </QueryBoundary>
      </Section>

      <QuizFormDialog open={editor.open} quizId={editor.quizId} defaultGroupId={groupId} onClose={() => setEditor({ open: false })} />
    </>
  )
}
