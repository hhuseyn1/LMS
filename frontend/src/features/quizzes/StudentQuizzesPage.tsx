import { useNavigate } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { Ban, Maximize, Volume2, Zap } from 'lucide-react'
import { quizzesApi } from '@/api/quizzes'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { EmptyState } from '@/components/ui/EmptyState'
import { PageHeader } from '@/components/ui/PageHeader'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { Section } from '@/components/ui/Section'
import { ListSkeleton } from '@/components/ui/Skeleton'
import { t } from '@/i18n'

export function StudentQuizzesPage() {
  const navigate = useNavigate()
  const live = useQuery({
    queryKey: ['quizzes', 'live'],
    queryFn: quizzesApi.live,
    refetchInterval: 8000,
  })

  return (
    <>
      <PageHeader title={t('Quizzes')} description={t('When your teacher starts a quiz, it appears here. Join it and answer on this device.')} />

      <Section flush className="mb-6">
        <QueryBoundary
          query={live}
          loading={<div className="p-5"><ListSkeleton rows={2} /></div>}
          isEmpty={(items) => items.length === 0}
          empty={<EmptyState icon={Zap} title={t('No quiz is running right now')} description={t('This page checks again every few seconds.')} />}
        >
          {(items) => (
            <ul className="divide-y divide-line">
              {items.map((session) => (
                <li key={session.sessionId} className="flex flex-wrap items-center gap-4 px-4 py-4 sm:px-5">
                  <div className="min-w-0 flex-1">
                    <div className="flex flex-wrap items-center gap-2">
                      <span className="font-medium text-ink">{session.quizTitle}</span>
                      <Badge tone={session.status === 'Lobby' ? 'info' : 'danger'} dot>
                        {session.status === 'Lobby' ? t('Waiting to start') : t('In progress')}
                      </Badge>
                    </div>
                    <p className="mt-0.5 text-sm text-ink-2">{t('Topic')}: {session.topic}</p>
                    <p className="mt-0.5 text-xs text-ink-3">{session.teacherName}</p>
                  </div>
                  {session.isBlocked ? (
                    <Badge tone="danger"><Ban className="mr-1 inline size-3.5" />{t('Blocked by your teacher')}</Badge>
                  ) : (
                    <Button variant="primary" onClick={() => navigate(`/quizzes/play/${session.sessionId}`)}>{t('Join quiz')}</Button>
                  )}
                </li>
              ))}
            </ul>
          )}
        </QueryBoundary>
      </Section>

      <Section title={t('Before you join')}>
        <ul className="space-y-3 text-sm text-ink-2">
          <li className="flex gap-3"><Maximize className="mt-0.5 size-4 shrink-0 text-ink-3" />{t('The quiz runs in fullscreen. Questions are hidden whenever you are not in fullscreen.')}</li>
          <li className="flex gap-3"><Volume2 className="mt-0.5 size-4 shrink-0 text-ink-3" />{t('Switching tabs, pressing Alt+Tab or leaving fullscreen sets off a spoken warning. Turn your sound on.')}</li>
          <li className="flex gap-3"><Ban className="mt-0.5 size-4 shrink-0 text-ink-3" />{t('The first exit is a warning. On the second, your teacher is notified and can block your session.')}</li>
        </ul>
      </Section>
    </>
  )
}
