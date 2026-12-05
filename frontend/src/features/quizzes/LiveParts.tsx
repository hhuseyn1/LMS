import { Check, Trophy } from 'lucide-react'
import { cn } from '@/lib/cn'
import type { QuizLeaderboardEntry, QuizLiveQuestion } from '@/types/quiz'
import { t } from '@/i18n'
import { OPTION_LETTERS, OPTION_TONES } from './optionStyles'

export function Countdown({ seconds, total }: { seconds: number; total: number }) {
  const ratio = total > 0 ? seconds / total : 0
  const radius = 26
  const circumference = 2 * Math.PI * radius
  return (
    <div className="relative size-16 shrink-0" role="timer" aria-label={t('{{seconds}} seconds left', { seconds })}>
      <svg viewBox="0 0 64 64" className="size-16 -rotate-90">
        <circle cx="32" cy="32" r={radius} fill="none" strokeWidth="6" className="stroke-line" />
        <circle
          cx="32"
          cy="32"
          r={radius}
          fill="none"
          strokeWidth="6"
          strokeLinecap="round"
          strokeDasharray={circumference}
          strokeDashoffset={circumference * (1 - ratio)}
          className={cn('transition-[stroke-dashoffset] duration-300', seconds <= 5 ? 'stroke-danger' : 'stroke-brand-600')}
        />
      </svg>
      <span className={cn('absolute inset-0 flex items-center justify-center text-lg font-bold tabular-nums', seconds <= 5 ? 'text-danger' : 'text-ink')}>
        {seconds}
      </span>
    </div>
  )
}

interface OptionGridProps {
  question: QuizLiveQuestion
  /** Option the student picked, highlighted. */
  selected?: number | null
  onPick?: (index: number) => void
  disabled?: boolean
  large?: boolean
}

/** The answer tiles. After the reveal, wrong answers fade and the counts show. */
export function OptionGrid({ question, selected, onPick, disabled, large }: OptionGridProps) {
  const revealed = question.correctOptionIndex !== null
  const total = question.optionCounts?.reduce((sum, count) => sum + count, 0) ?? 0

  return (
    <div className={cn('grid gap-3 sm:grid-cols-2', large && 'gap-4')}>
      {question.options.map((option, index) => {
        const correct = revealed && index === question.correctOptionIndex
        const faded = (revealed && !correct) || (!revealed && selected != null && selected !== index)
        const count = question.optionCounts?.[index] ?? 0
        return (
          <button
            key={index}
            type="button"
            disabled={disabled || !onPick}
            onClick={() => onPick?.(index)}
            className={cn(
              'relative flex items-center gap-3 overflow-hidden rounded-lg px-4 text-left font-semibold text-white shadow-sm transition',
              large ? 'min-h-24 py-5 text-lg sm:min-h-32 sm:text-xl' : 'min-h-16 py-3 text-base',
              OPTION_TONES[index],
              onPick && !disabled && 'hover:brightness-110 active:scale-[0.99]',
              faded && 'opacity-35',
              selected === index && 'ring-4 ring-ink ring-offset-2 ring-offset-canvas',
              'disabled:cursor-default',
            )}
          >
            <span className="flex size-8 shrink-0 items-center justify-center rounded-md bg-white/20 text-sm font-bold">{OPTION_LETTERS[index]}</span>
            <span className="min-w-0 flex-1 break-words">{option}</span>
            {correct && <Check className="size-7 shrink-0" strokeWidth={3} aria-label={t('Correct answer')} />}
            {revealed && question.optionCounts && (
              <span className="shrink-0 rounded bg-black/25 px-2 py-0.5 text-sm tabular-nums" title={t('{{count}} answered this', { count })}>
                {count}
                {total > 0 && <span className="ml-1 text-xs opacity-80">({Math.round((count / total) * 100)}%)</span>}
              </span>
            )}
          </button>
        )
      })}
    </div>
  )
}

export function Leaderboard({ entries, highlight, limit = 5 }: { entries: QuizLeaderboardEntry[]; highlight?: string; limit?: number }) {
  const shown = entries.slice(0, limit)
  const mine = highlight ? entries.find((entry) => entry.participantId === highlight) : undefined
  const mineHidden = mine && !shown.includes(mine)

  if (entries.length === 0) return <p className="text-sm text-ink-3">{t('No players yet.')}</p>

  const row = (entry: QuizLeaderboardEntry) => (
    <li
      key={entry.participantId}
      className={cn('flex items-center gap-3 rounded-md px-3 py-2', entry.participantId === highlight ? 'bg-brand-50 text-brand-800' : 'bg-canvas')}
    >
      <span className={cn('flex size-7 shrink-0 items-center justify-center rounded-full text-xs font-bold', entry.rank === 1 ? 'bg-star text-white' : 'bg-sunken text-ink-2')}>
        {entry.rank === 1 ? <Trophy className="size-3.5" /> : entry.rank}
      </span>
      <span className="min-w-0 flex-1 truncate font-medium">{entry.name}</span>
      {entry.lastPoints > 0 && <span className="text-xs font-semibold text-success">+{entry.lastPoints}</span>}
      <span className="w-14 text-right font-semibold tabular-nums">{entry.score}</span>
    </li>
  )

  return (
    <ol className="space-y-1.5">
      {shown.map(row)}
      {mineHidden && (
        <>
          <li aria-hidden className="text-center text-xs text-ink-3">…</li>
          {row(mine)}
        </>
      )}
    </ol>
  )
}
