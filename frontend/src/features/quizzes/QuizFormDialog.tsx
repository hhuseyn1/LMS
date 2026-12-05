import { useEffect, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Plus, Trash2 } from 'lucide-react'
import { groupsApi } from '@/api/groups'
import { quizzesApi } from '@/api/quizzes'
import { Button, IconButton } from '@/components/ui/Button'
import { Dialog, DialogBody, DialogFooter, DialogForm } from '@/components/ui/Dialog'
import { Field } from '@/components/ui/Field'
import { Input, Select, Textarea } from '@/components/ui/controls'
import { useAppMutation } from '@/hooks/useAppMutation'
import { cn } from '@/lib/cn'
import type { QuizQuestion, SaveQuizBody } from '@/types/quiz'
import { t } from '@/i18n'
import { OPTION_LETTERS, OPTION_TONES } from './optionStyles'

const TIME_LIMITS = [10, 20, 30, 45, 60, 90, 120]
const MAX_OPTIONS = 4
const MIN_OPTIONS = 2

const blankQuestion = (): QuizQuestion => ({ text: '', options: ['', '', '', ''], correctOptionIndex: 0, timeLimitSeconds: 20 })

interface Props {
  open: boolean
  onClose: () => void
  /** Edit this quiz; omit to create a new one. */
  quizId?: string
  defaultGroupId?: string
}

function validate(body: SaveQuizBody): string | null {
  if (!body.title.trim()) return t('Give the quiz a title.')
  if (!body.topic.trim()) return t('Enter the quiz topic.')
  if (!body.groupId) return t('Choose a group.')
  if (body.questions.length === 0) return t('Add at least one question.')
  for (const [index, question] of body.questions.entries()) {
    const number = index + 1
    if (!question.text.trim()) return t('Question {{number}} needs text.', { number })
    if (question.options.length < MIN_OPTIONS) return t('Question {{number}} needs at least two answers.', { number })
    if (question.options.some((option) => !option.trim())) return t('Fill in every answer of question {{number}}, or remove the empty ones.', { number })
  }
  return null
}

export function QuizFormDialog({ open, onClose, quizId, defaultGroupId }: Props) {
  const editing = Boolean(quizId)
  const [title, setTitle] = useState('')
  const [topic, setTopic] = useState('')
  const [groupId, setGroupId] = useState(defaultGroupId ?? '')
  const [questions, setQuestions] = useState<QuizQuestion[]>([blankQuestion()])
  const [error, setError] = useState<string | null>(null)

  const groups = useQuery({
    queryKey: ['groups', 'teaching', 'all'],
    queryFn: () => groupsApi.teaching({ take: 30 }).then((page) => page.items),
    enabled: open,
  })

  const existing = useQuery({
    queryKey: ['quizzes', 'detail', quizId],
    queryFn: () => quizzesApi.get(quizId!),
    enabled: open && editing,
  })

  useEffect(() => {
    if (!open) return
    setError(null)
    if (!editing) {
      setTitle('')
      setTopic('')
      setGroupId(defaultGroupId ?? '')
      setQuestions([blankQuestion()])
    }
  }, [open, editing, defaultGroupId])

  useEffect(() => {
    const quiz = existing.data
    if (!quiz || !open) return
    setTitle(quiz.title)
    setTopic(quiz.topic)
    setGroupId(quiz.groupId)
    setQuestions(quiz.questions.map(({ text, options, correctOptionIndex, timeLimitSeconds }) => ({ text, options, correctOptionIndex, timeLimitSeconds })))
  }, [existing.data, open])

  const save = useAppMutation((body: SaveQuizBody) => (quizId ? quizzesApi.update(quizId, body) : quizzesApi.create(body).then(() => undefined)), {
    success: editing ? t('Quiz saved') : t('Quiz created'),
    invalidate: [['quizzes']],
    onSuccess: onClose,
  })

  function updateQuestion(index: number, patch: Partial<QuizQuestion>) {
    setQuestions((current) => current.map((question, i) => (i === index ? { ...question, ...patch } : question)))
  }

  function updateOption(questionIndex: number, optionIndex: number, value: string) {
    setQuestions((current) =>
      current.map((question, i) =>
        i === questionIndex ? { ...question, options: question.options.map((option, j) => (j === optionIndex ? value : option)) } : question,
      ),
    )
  }

  function removeOption(questionIndex: number, optionIndex: number) {
    setQuestions((current) =>
      current.map((question, i) => {
        if (i !== questionIndex) return question
        const options = question.options.filter((_, j) => j !== optionIndex)
        let correct = question.correctOptionIndex
        if (correct === optionIndex) correct = 0
        else if (correct > optionIndex) correct -= 1
        return { ...question, options, correctOptionIndex: correct }
      }),
    )
  }

  function submit() {
    const body: SaveQuizBody = { title: title.trim(), topic: topic.trim(), groupId, questions }
    const problem = validate(body)
    setError(problem)
    if (!problem) save.mutate(body)
  }

  return (
    <Dialog open={open} onClose={onClose} title={editing ? t('Edit quiz') : t('New quiz')} size="xl" dismissible={!save.isPending}>
      <DialogForm
        onSubmit={(event) => {
          event.preventDefault()
          submit()
        }}
      >
        <DialogBody className="space-y-5">
          <div className="grid gap-4 sm:grid-cols-2">
            <Field label={t('Title')} required>
              <Input value={title} maxLength={200} onChange={(event) => setTitle(event.target.value)} placeholder={t('e.g. Week 5 check-in')} />
            </Field>
            <Field label={t('Topic')} required>
              <Input value={topic} maxLength={200} onChange={(event) => setTopic(event.target.value)} placeholder={t('e.g. JavaScript arrays')} />
            </Field>
            <Field label={t('Group')} required>
              <Select value={groupId} onChange={(event) => setGroupId(event.target.value)}>
                <option value="">{groups.isPending ? t('Loading…') : t('Select a group')}</option>
                {groups.data?.map((group) => (
                  <option key={group.id} value={group.id}>{group.name}</option>
                ))}
              </Select>
            </Field>
          </div>

          <ol className="space-y-4">
            {questions.map((question, index) => (
              <li key={index} className="rounded-lg border border-line bg-canvas/40 p-4">
                <div className="mb-3 flex items-center justify-between gap-3">
                  <span className="text-sm font-semibold text-ink">{t('Question {{number}}', { number: index + 1 })}</span>
                  <div className="flex items-center gap-2">
                    <Select
                      aria-label={t('Time limit')}
                      className="w-32"
                      value={question.timeLimitSeconds}
                      onChange={(event) => updateQuestion(index, { timeLimitSeconds: Number(event.target.value) })}
                    >
                      {TIME_LIMITS.map((seconds) => (
                        <option key={seconds} value={seconds}>{t('{{seconds}} sec', { seconds })}</option>
                      ))}
                    </Select>
                    <IconButton
                      label={t('Remove question')}
                      disabled={questions.length === 1}
                      onClick={() => setQuestions((current) => current.filter((_, i) => i !== index))}
                    >
                      <Trash2 className="size-4" />
                    </IconButton>
                  </div>
                </div>
                <Textarea
                  aria-label={t('Question text')}
                  rows={2}
                  maxLength={1000}
                  value={question.text}
                  placeholder={t('Type the question')}
                  onChange={(event) => updateQuestion(index, { text: event.target.value })}
                />
                <p className="mt-3 mb-2 text-xs text-ink-3">{t('Pick the correct answer with the circle on the left.')}</p>
                <div className="grid gap-2 sm:grid-cols-2">
                  {question.options.map((option, optionIndex) => (
                    <div
                      key={optionIndex}
                      className={cn(
                        'flex items-center gap-2 rounded-md border bg-surface px-2 py-1.5',
                        question.correctOptionIndex === optionIndex ? 'border-success ring-1 ring-success' : 'border-line',
                      )}
                    >
                      <input
                        type="radio"
                        name={`correct-${index}`}
                        aria-label={t('Mark answer {{letter}} as correct', { letter: OPTION_LETTERS[optionIndex] })}
                        checked={question.correctOptionIndex === optionIndex}
                        onChange={() => updateQuestion(index, { correctOptionIndex: optionIndex })}
                        className="size-4 accent-[var(--color-success)]"
                      />
                      <span className={cn('flex size-6 shrink-0 items-center justify-center rounded text-xs font-bold text-white', OPTION_TONES[optionIndex])}>
                        {OPTION_LETTERS[optionIndex]}
                      </span>
                      <input
                        className="min-w-0 flex-1 bg-transparent py-1 text-sm text-ink outline-none placeholder:text-ink-4"
                        value={option}
                        maxLength={200}
                        placeholder={t('Answer {{letter}}', { letter: OPTION_LETTERS[optionIndex] })}
                        onChange={(event) => updateOption(index, optionIndex, event.target.value)}
                      />
                      {question.options.length > MIN_OPTIONS && (
                        <button
                          type="button"
                          className="rounded p-1 text-ink-3 hover:bg-sunken hover:text-ink"
                          aria-label={t('Remove answer {{letter}}', { letter: OPTION_LETTERS[optionIndex] })}
                          onClick={() => removeOption(index, optionIndex)}
                        >
                          <Trash2 className="size-3.5" />
                        </button>
                      )}
                    </div>
                  ))}
                </div>
                {question.options.length < MAX_OPTIONS && (
                  <Button size="sm" variant="ghost" className="mt-2" icon={<Plus className="size-4" />} onClick={() => updateQuestion(index, { options: [...question.options, ''] })}>
                    {t('Add answer')}
                  </Button>
                )}
              </li>
            ))}
          </ol>

          <Button icon={<Plus className="size-4" />} onClick={() => setQuestions((current) => [...current, blankQuestion()])} disabled={questions.length >= 50}>
            {t('Add question')}
          </Button>

          {error && <p role="alert" className="text-sm text-danger">{error}</p>}
        </DialogBody>
        <DialogFooter>
          <Button onClick={onClose} disabled={save.isPending}>{t('Cancel')}</Button>
          <Button type="submit" variant="primary" loading={save.isPending}>{editing ? t('Save quiz') : t('Create quiz')}</Button>
        </DialogFooter>
      </DialogForm>
    </Dialog>
  )
}
