import { useCallback, useEffect, useRef, useState } from 'react'
import { useNavigate, useParams } from 'react-router-dom'
import { AlertTriangle, Ban, ChevronRight, Flag, ShieldCheck, Square, Unlock, Users, Wifi, WifiOff, X } from 'lucide-react'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { useConfirm } from '@/components/ui/ConfirmProvider'
import { ErrorState } from '@/components/ui/ErrorState'
import { PageHeader } from '@/components/ui/PageHeader'
import { Section } from '@/components/ui/Section'
import { PageSkeleton } from '@/components/ui/Skeleton'
import { useToast } from '@/components/ui/Toast'
import { cn } from '@/lib/cn'
import type { QuizParticipant } from '@/types/quiz'
import { t } from '@/i18n'
import { Countdown, Leaderboard, OptionGrid } from './LiveParts'
import { playTeacherAlert } from './sounds'
import { useCountdown, useQuizHub } from './useQuizHub'

interface ExitAlert {
  key: number
  participant: QuizParticipant
}

function ordinal(count: number) {
  if (count === 2) return t('second')
  if (count === 3) return t('third')
  return t('{{count}}th', { count })
}

export default function HostSessionPage() {
  const { sessionId = '' } = useParams()
  const navigate = useNavigate()
  const confirm = useConfirm()
  const toast = useToast()
  const [alerts, setAlerts] = useState<ExitAlert[]>([])
  const [busy, setBusy] = useState(false)
  const alertKey = useRef(0)

  const upsertParticipant = useCallback((participant: QuizParticipant) => {
    setState((current) => {
      if (!current) return current
      const list = current.participants ?? []
      const exists = list.some((item) => item.id === participant.id)
      const participants = exists ? list.map((item) => (item.id === participant.id ? participant : item)) : [...list, participant]
      const active = participants.filter((item) => !item.isBlocked)
      return {
        ...current,
        participants,
        playerCount: active.length,
        answeredCount: active.filter((item) => item.hasAnswered).length,
      }
    })
  }, [])

  const { status, state, setState, error, invoke, clockOffset } = useQuizHub(sessionId, 'HostSession', {
    ParticipantChanged: (participant) => upsertParticipant(participant as QuizParticipant),
    StudentExited: (participant) => {
      const p = participant as QuizParticipant
      playTeacherAlert()
      setAlerts((current) => [{ key: ++alertKey.current, participant: p }, ...current.filter((item) => item.participant.id !== p.id)])
    },
  })

  const question = state?.question
  const isQuestion = state?.status === 'Question'
  const secondsLeft = useCountdown(question?.endsAt, clockOffset, isQuestion)

  const act = useCallback(
    async (method: string, ...args: unknown[]) => {
      setBusy(true)
      try {
        await invoke(method, sessionId, ...args)
      } catch (err) {
        toast.error(err)
      } finally {
        setBusy(false)
      }
    },
    [invoke, sessionId, toast],
  )

  // Close the question when the timer runs out.
  const revealedFor = useRef<string | null>(null)
  useEffect(() => {
    if (isQuestion && question && secondsLeft === 0 && revealedFor.current !== question.id) {
      revealedFor.current = question.id
      void act('RevealAnswer')
    }
  }, [isQuestion, question, secondsLeft, act])

  async function endSession() {
    const ok = await confirm({
      title: t('End this quiz?'),
      message: t('Students will see the final results and can no longer answer.'),
      confirmLabel: t('End quiz'),
      tone: 'danger',
    })
    if (ok) await act('EndSession')
  }

  async function setBlocked(participant: QuizParticipant, blocked: boolean) {
    await act('SetBlocked', participant.id, blocked)
    if (blocked) setAlerts((current) => current.filter((item) => item.participant.id !== participant.id))
  }

  if (!state) {
    if (error) return <ErrorState title={t('Could not open this session')} error={new Error(error)} onRetry={() => window.location.reload()} />
    return <PageSkeleton />
  }

  const participants = state.participants ?? []
  const last = state.questionIndex + 1 >= state.questionCount
  const statusBadge =
    state.status === 'Lobby' ? <Badge tone="info" dot>{t('Lobby')}</Badge>
    : state.status === 'Finished' ? <Badge>{t('Finished')}</Badge>
    : <Badge tone="danger" dot>{t('Live')}</Badge>

  return (
    <>
      <PageHeader
        title={state.quizTitle}
        description={`${t('Topic')}: ${state.topic}`}
        breadcrumbs={[{ label: t('Quizzes'), to: '/quizzes' }, { label: t('Live session') }]}
        meta={
          <>
            {statusBadge}
            {status === 'connected' ? (
              <span className="inline-flex items-center gap-1 text-xs text-success"><Wifi className="size-3.5" />{t('Connected')}</span>
            ) : (
              <span className="inline-flex items-center gap-1 text-xs text-warning"><WifiOff className="size-3.5" />{status === 'reconnecting' ? t('Reconnecting…') : t('Offline')}</span>
            )}
          </>
        }
        actions={
          state.status !== 'Finished' && (
            <Button variant="danger-outline" icon={<Square className="size-4" />} onClick={() => void endSession()} disabled={busy}>
              {t('End quiz')}
            </Button>
          )
        }
      />

      {alerts.length > 0 && (
        <div className="mb-5 space-y-2" aria-live="assertive">
          {alerts.map(({ key, participant }) => (
            <div key={key} role="alert" className="flex flex-wrap items-center gap-3 rounded-lg border border-danger bg-danger-soft px-4 py-3">
              <AlertTriangle className="size-5 shrink-0 text-danger" />
              <p className="min-w-0 flex-1 text-sm text-ink">
                <strong>{participant.name}</strong>{' '}
                {t('has left the quiz screen for the {{nth}} time.', { nth: ordinal(participant.violations) })}
              </p>
              {!participant.isBlocked && (
                <Button size="sm" variant="danger" icon={<Ban className="size-4" />} onClick={() => void setBlocked(participant, true)} disabled={busy}>
                  {t('Block session')}
                </Button>
              )}
              <Button size="sm" variant="ghost" icon={<X className="size-4" />} onClick={() => setAlerts((current) => current.filter((item) => item.key !== key))}>
                {t('Dismiss')}
              </Button>
            </div>
          ))}
        </div>
      )}

      <div className="grid items-start gap-6 lg:grid-cols-[minmax(0,1fr)_22rem]">
        <Section>
          {state.status === 'Lobby' && (
            <div className="py-6 text-center">
              <Users className="mx-auto size-10 text-ink-3" />
              <h2 className="mt-3 text-xl font-semibold text-ink">{t('Waiting for students to join')}</h2>
              <p className="mt-1 text-sm text-ink-2">
                {t('Students open Quizzes in the LMS and press Join. {{count}} joined so far.', { count: state.playerCount })}
              </p>
              <p className="mt-1 text-sm text-ink-3">{t('{{count}} questions', { count: state.questionCount })}</p>
              <Button className="mt-6" variant="primary" icon={<ChevronRight className="size-4" />} onClick={() => void act('NextQuestion')} loading={busy}>
                {t('Start the first question')}
              </Button>
            </div>
          )}

          {question && (state.status === 'Question' || state.status === 'Reveal') && (
            <div>
              <div className="mb-4 flex items-start justify-between gap-4">
                <div className="min-w-0">
                  <p className="text-xs font-semibold tracking-wide text-ink-3 uppercase">
                    {t('Question {{number}} of {{count}}', { number: state.questionIndex + 1, count: state.questionCount })}
                  </p>
                  <h2 className="mt-1 text-2xl font-semibold break-words text-ink">{question.text}</h2>
                </div>
                {isQuestion && <Countdown seconds={secondsLeft} total={question.timeLimitSeconds} />}
              </div>

              <OptionGrid question={question} />

              <div className="mt-5 flex flex-wrap items-center justify-between gap-3">
                <p className="text-sm text-ink-2">
                  {t('{{answered}} of {{players}} answered', { answered: state.answeredCount, players: state.playerCount })}
                </p>
                {isQuestion ? (
                  <Button variant="primary" onClick={() => void act('RevealAnswer')} loading={busy}>{t('Reveal answer')}</Button>
                ) : (
                  <Button variant="primary" icon={last ? <Flag className="size-4" /> : <ChevronRight className="size-4" />} onClick={() => void act('NextQuestion')} loading={busy}>
                    {last ? t('Show final results') : t('Next question')}
                  </Button>
                )}
              </div>

              {state.status === 'Reveal' && (
                <div className="mt-6 border-t border-line pt-5">
                  <h3 className="mb-3 text-sm font-semibold text-ink">{t('Leaderboard')}</h3>
                  <Leaderboard entries={state.leaderboard} />
                </div>
              )}
            </div>
          )}

          {state.status === 'Finished' && (
            <div>
              <h2 className="mb-1 text-xl font-semibold text-ink">{t('Final results')}</h2>
              <p className="mb-4 text-sm text-ink-2">{t('{{count}} students took part.', { count: participants.length })}</p>
              <Leaderboard entries={state.leaderboard} limit={100} />
              <Button className="mt-6" onClick={() => navigate('/quizzes')}>{t('Back to quizzes')}</Button>
            </div>
          )}
        </Section>

        <Section title={t('Students')} description={t('{{count}} joined', { count: participants.length })} flush>
          {participants.length === 0 ? (
            <p className="px-5 py-6 text-sm text-ink-3">{t('No one has joined yet.')}</p>
          ) : (
            <ul className="divide-y divide-line">
              {participants.map((participant) => (
                <li key={participant.id} className={cn('flex items-center gap-3 px-4 py-2.5', participant.isBlocked && 'opacity-60')}>
                  <div className="min-w-0 flex-1">
                    <p className="truncate text-sm font-medium text-ink">{participant.name}</p>
                    <p className="flex flex-wrap items-center gap-1.5 text-xs text-ink-3">
                      <span className="tabular-nums">{t('{{score}} pts', { score: participant.score })}</span>
                      {isQuestion && !participant.isBlocked && (
                        <span className={participant.hasAnswered ? 'text-success' : ''}>· {participant.hasAnswered ? t('answered') : t('thinking…')}</span>
                      )}
                    </p>
                  </div>
                  {participant.isBlocked ? (
                    <Badge tone="danger">{t('Blocked')}</Badge>
                  ) : participant.violations === 0 ? (
                    <ShieldCheck className="size-4 text-success" aria-label={t('No exits')} />
                  ) : (
                    <Badge tone={participant.violations >= state.exitLimit ? 'danger' : 'warning'}>
                      {t('{{count}} exits', { count: participant.violations })}
                    </Badge>
                  )}
                  {state.status !== 'Finished' &&
                    (participant.isBlocked ? (
                      <Button size="sm" variant="ghost" icon={<Unlock className="size-4" />} onClick={() => void setBlocked(participant, false)} disabled={busy}>
                        {t('Unblock')}
                      </Button>
                    ) : (
                      <Button size="sm" variant="ghost" icon={<Ban className="size-4" />} onClick={() => void setBlocked(participant, true)} disabled={busy}>
                        {t('Block')}
                      </Button>
                    ))}
                </li>
              ))}
            </ul>
          )}
        </Section>
      </div>
    </>
  )
}
