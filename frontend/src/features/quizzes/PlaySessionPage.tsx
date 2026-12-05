import { useCallback, useEffect, useRef, useState } from 'react'
import { useNavigate, useParams } from 'react-router-dom'
import { AlertTriangle, Ban, CheckCircle2, Hourglass, Maximize, Trophy, Volume2, WifiOff, XCircle } from 'lucide-react'
import { Button } from '@/components/ui/Button'
import { Spinner } from '@/components/ui/Spinner'
import { useAuth } from '@/features/auth/AuthProvider'
import { cn } from '@/lib/cn'
import type { QuizExitResult } from '@/types/quiz'
import { t } from '@/i18n'
import { Countdown, Leaderboard, OptionGrid } from './LiveParts'
import { playExitWarning, unlockAudio } from './sounds'
import { enterFullscreen, isFullscreen, useExitGuard } from './useExitGuard'
import { useCountdown, useQuizHub } from './useQuizHub'

interface Warning {
  violations: number
  exitLimit: number
  teacherNotified: boolean
}

/**
 * The student's quiz screen. It only shows questions while the page is fullscreen and
 * focused. Every exit is reported to the server, which counts it; the student hears a
 * spoken warning, and from the second exit on the teacher is alerted and can block them.
 */
export default function PlaySessionPage() {
  const { sessionId = '' } = useParams()
  const navigate = useNavigate()
  const { user } = useAuth()
  const [blocked, setBlocked] = useState(false)
  const [fullscreen, setFullscreen] = useState(isFullscreen())
  const [armed, setArmed] = useState(false)
  const [warning, setWarning] = useState<Warning | null>(null)
  const [picked, setPicked] = useState<{ questionId: string; index: number } | null>(null)
  const [answerError, setAnswerError] = useState<string | null>(null)
  const replayOnReturn = useRef(false)

  const { status, state, error, invoke, rejoin, clockOffset } = useQuizHub(sessionId, 'JoinSession', {
    BlockChanged: (value) => {
      const isBlocked = Boolean(value)
      setBlocked(isBlocked)
      if (!isBlocked) void rejoin()
    },
    AnswerCount: () => {},
  })

  const me = state?.me
  const question = state?.question
  const finished = state?.status === 'Finished'
  const isBlocked = blocked || Boolean(me?.isBlocked)

  useEffect(() => {
    if (me) setBlocked(me.isBlocked)
  }, [me])

  // Restore the picked answer after a reload or reconnect.
  useEffect(() => {
    if (question && me?.answerIndex != null && picked?.questionId !== question.id) setPicked({ questionId: question.id, index: me.answerIndex })
  }, [question, me, picked])

  useEffect(() => {
    const sync = () => setFullscreen(isFullscreen())
    document.addEventListener('fullscreenchange', sync)
    return () => document.removeEventListener('fullscreenchange', sync)
  }, [])

  // The quiz is over or the student was removed: stop watching and let them leave fullscreen.
  useEffect(() => {
    if ((finished || isBlocked) && armed) setArmed(false)
  }, [finished, isBlocked, armed])

  const onExit = useCallback(async () => {
    playExitWarning()
    if (document.visibilityState === 'hidden') replayOnReturn.current = true
    try {
      const result = await invoke<QuizExitResult>('ReportExit', sessionId)
      if (result.counted) setWarning({ violations: result.violations, exitLimit: result.exitLimit, teacherNotified: result.teacherNotified })
    } catch {
      setWarning((current) => current ?? { violations: 0, exitLimit: state?.exitLimit ?? 2, teacherNotified: false })
    }
  }, [invoke, sessionId, state?.exitLimit])

  useExitGuard(armed, () => void onExit())

  // If the warning fired while the tab was hidden, say it again when the student comes back.
  useEffect(() => {
    const onVisible = () => {
      if (document.visibilityState === 'visible' && replayOnReturn.current) {
        replayOnReturn.current = false
        playExitWarning()
      }
    }
    document.addEventListener('visibilitychange', onVisible)
    return () => document.removeEventListener('visibilitychange', onVisible)
  }, [])

  async function goFullscreen() {
    unlockAudio()
    const ok = await enterFullscreen()
    setFullscreen(ok)
    if (ok) {
      setArmed(true)
      setWarning(null)
    }
  }

  async function pick(index: number) {
    if (!question || picked?.questionId === question.id) return
    setPicked({ questionId: question.id, index })
    setAnswerError(null)
    try {
      await invoke('SubmitAnswer', sessionId, question.id, index)
    } catch (err) {
      setPicked(null)
      setAnswerError(err instanceof Error ? err.message : String(err))
    }
  }

  function leave() {
    if (isFullscreen()) void document.exitFullscreen().catch(() => {})
    navigate('/quizzes')
  }

  const isQuestion = state?.status === 'Question'
  const secondsLeft = useCountdown(question?.endsAt, clockOffset, isQuestion)
  const myAnswer = question && picked?.questionId === question.id ? picked.index : null
  const myEntry = state?.leaderboard.find((entry) => entry.participantId === me?.id)
  const name = user ? `${user.name ?? ''}`.trim() : ''

  let body: React.ReactNode

  if (!state) {
    body = error ? (
      <Panel icon={<XCircle className="size-10 text-danger" />} title={t('Could not join this quiz')} text={error}>
        <Button onClick={() => navigate('/quizzes')}>{t('Back to quizzes')}</Button>
      </Panel>
    ) : (
      <div className="flex flex-col items-center gap-3 text-ink-2"><Spinner className="size-6" />{t('Joining the quiz…')}</div>
    )
  } else if (isBlocked) {
    body = (
      <Panel icon={<Ban className="size-12 text-danger" />} title={t('Your quiz session was blocked')} text={t('Your teacher blocked this session after you left the quiz screen. Talk to your teacher if this was a mistake.')}>
        <Button onClick={leave}>{t('Leave')}</Button>
      </Panel>
    )
  } else if (finished) {
    body = (
      <Panel icon={<Trophy className="size-12 text-star" />} title={t('Quiz finished')} text={myEntry ? t('You finished #{{rank}} with {{score}} points.', { rank: myEntry.rank, score: myEntry.score }) : undefined}>
        <div className="w-full max-w-md text-left"><Leaderboard entries={state.leaderboard} highlight={me?.id} /></div>
        <Button onClick={leave}>{t('Leave')}</Button>
      </Panel>
    )
  } else if (!fullscreen || !armed) {
    body = (
      <Panel
        icon={<Maximize className="size-10 text-brand-600" />}
        title={armed || warning ? t('Return to fullscreen to continue') : t('Ready, {{name}}?', { name: name || t('student') })}
        text={t('The quiz only shows while this page is fullscreen. Do not switch tabs, press Alt+Tab or leave fullscreen.')}
      >
        <ul className="max-w-md space-y-2 text-left text-sm text-ink-2">
          <li className="flex gap-2"><Volume2 className="mt-0.5 size-4 shrink-0" />{t('Each exit sets off a spoken warning.')}</li>
          <li className="flex gap-2"><AlertTriangle className="mt-0.5 size-4 shrink-0" />{t('You have {{count}} chances: the first exit is a warning, the second alerts your teacher, who can block your session.', { count: state.exitLimit })}</li>
        </ul>
        <Button variant="primary" icon={<Maximize className="size-4" />} onClick={() => void goFullscreen()}>
          {armed || warning ? t('Back to fullscreen') : t('Enter fullscreen and join')}
        </Button>
      </Panel>
    )
  } else if (state.status === 'Lobby') {
    body = (
      <Panel icon={<Hourglass className="size-10 text-brand-600" />} title={t('You are in!')} text={t('Waiting for your teacher to start the first question. {{count}} students have joined.', { count: state.playerCount })} />
    )
  } else if (question) {
    const revealed = state.status === 'Reveal'
    const correct = revealed && myAnswer != null && myAnswer === question.correctOptionIndex
    body = (
      <div className="w-full max-w-5xl">
        <div className="mb-5 flex items-start justify-between gap-4">
          <div className="min-w-0">
            <p className="text-xs font-semibold tracking-wide text-ink-3 uppercase">
              {t('Question {{number}} of {{count}}', { number: state.questionIndex + 1, count: state.questionCount })}
            </p>
            <h1 className="mt-1 text-2xl font-semibold break-words text-ink sm:text-3xl">{question.text}</h1>
          </div>
          {isQuestion && <Countdown seconds={secondsLeft} total={question.timeLimitSeconds} />}
        </div>

        <OptionGrid question={question} selected={myAnswer} onPick={isQuestion && myAnswer == null && secondsLeft > 0 ? (index) => void pick(index) : undefined} large />

        <div className="mt-6 min-h-16 text-center" aria-live="polite">
          {answerError && <p className="text-sm text-danger">{answerError}</p>}
          {isQuestion && myAnswer != null && <p className="text-lg font-medium text-ink-2">{t('Answer locked in. Waiting for the others…')}</p>}
          {isQuestion && myAnswer == null && secondsLeft === 0 && <p className="text-lg font-medium text-ink-2">{t('Time is up!')}</p>}
          {revealed && (
            <div className="flex flex-col items-center gap-1">
              {myAnswer == null ? (
                <p className="text-xl font-semibold text-ink-2">{t('No answer this time')}</p>
              ) : correct ? (
                <p className="flex items-center gap-2 text-2xl font-bold text-success"><CheckCircle2 className="size-7" />{t('Correct! +{{points}}', { points: myEntry?.lastPoints ?? 0 })}</p>
              ) : (
                <p className="flex items-center gap-2 text-2xl font-bold text-danger"><XCircle className="size-7" />{t('Not quite')}</p>
              )}
              {myEntry && <p className="text-sm text-ink-2">{t('You are #{{rank}} with {{score}} points', { rank: myEntry.rank, score: myEntry.score })}</p>}
            </div>
          )}
        </div>
      </div>
    )
  }

  return (
    <div className="flex min-h-dvh flex-col bg-canvas select-none" onContextMenu={(event) => event.preventDefault()}>
      <header className="flex items-center justify-between gap-3 border-b border-line bg-surface px-4 py-2.5">
        <div className="min-w-0">
          <p className="truncate text-sm font-semibold text-ink">{state?.quizTitle ?? t('Quiz')}</p>
          {state && <p className="truncate text-xs text-ink-3">{t('Topic')}: {state.topic}</p>}
        </div>
        <div className="flex items-center gap-3 text-xs">
          {status !== 'connected' && state && (
            <span className="inline-flex items-center gap-1 text-warning"><WifiOff className="size-3.5" />{t('Reconnecting…')}</span>
          )}
          {warning && warning.violations > 0 && (
            <span className={cn('rounded px-2 py-0.5 font-semibold', warning.violations >= warning.exitLimit ? 'bg-danger-soft text-danger' : 'bg-warning-soft text-warning')}>
              {t('Exits: {{count}} / {{limit}}', { count: warning.violations, limit: warning.exitLimit })}
            </span>
          )}
          {myEntry && <span className="font-semibold text-ink tabular-nums">{t('{{score}} pts', { score: myEntry.score })}</span>}
        </div>
      </header>

      {warning && warning.violations > 0 && !isBlocked && !finished && (
        <div role="alert" className={cn('px-4 py-3 text-center text-sm font-medium', warning.teacherNotified || warning.violations >= warning.exitLimit ? 'bg-danger-solid text-white' : 'bg-warning-solid text-white')}>
          {warning.violations >= warning.exitLimit
            ? t('Do not switch tabs! You left the quiz {{count}} times and your teacher has been notified.', { count: warning.violations })
            : t('Do not switch tabs! This was warning {{count}} of {{limit}}. Next time your teacher will be notified.', { count: warning.violations, limit: warning.exitLimit })}
        </div>
      )}

      <main className="flex flex-1 items-center justify-center p-4 sm:p-8">{body}</main>
    </div>
  )
}

function Panel({ icon, title, text, children }: { icon: React.ReactNode; title: string; text?: string; children?: React.ReactNode }) {
  return (
    <div className="flex max-w-xl flex-col items-center gap-4 text-center">
      {icon}
      <h1 className="text-2xl font-semibold text-ink">{title}</h1>
      {text && <p className="text-ink-2">{text}</p>}
      {children}
    </div>
  )
}
