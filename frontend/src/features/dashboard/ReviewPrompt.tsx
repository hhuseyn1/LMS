import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { reviewsApi } from '@/api/content'
import { Button } from '@/components/ui/Button'
import { Dialog, DialogBody, DialogFooter, DialogForm } from '@/components/ui/Dialog'
import { Field } from '@/components/ui/Field'
import { Textarea } from '@/components/ui/controls'
import { StarInput } from '@/components/ui/StarRating'
import { useAppMutation } from '@/hooks/useAppMutation'
import { formatDate, formatTimeRange } from '@/lib/dates'
import { t } from '@/i18n'

/** Asks the student to rate lessons they haven't reviewed yet, one at a time. */
export function ReviewPrompt() {
  const [skipped, setSkipped] = useState<Set<string>>(new Set())
  const [stars, setStars] = useState(0)
  const [comment, setComment] = useState('')

  const pending = useQuery({ queryKey: ['reviews', 'pending'], queryFn: reviewsApi.pending, retry: false })
  const current = pending.data?.find((item) => !skipped.has(item.lessonId))

  function next(lessonId: string) {
    setSkipped((previous) => new Set(previous).add(lessonId))
    setStars(0)
    setComment('')
  }

  const submit = useAppMutation(
    () => reviewsApi.submit({ lessonId: current!.lessonId, teacherId: current!.teacherId, stars, comment: comment.trim() || null }),
    {
      success: t('Thanks for your feedback.'),
      onSuccess: () => current && next(current.lessonId),
    },
  )

  return (
    <Dialog
      open={current !== undefined}
      onClose={() => current && next(current.lessonId)}
      dismissible={!submit.isPending}
      title={t('How was your lesson?')}
      description={current ? `${current.teacherName} · ${formatDate(current.date)}, ${formatTimeRange(current.startTime, current.duration)}` : undefined}
      size="sm"
    >
      <DialogForm
        onSubmit={(event) => {
          event.preventDefault()
          if (stars > 0) submit.mutate()
        }}
      >
        <DialogBody className="space-y-4">
          <Field label={t('Your rating')} required>
            <StarInput value={stars} onChange={setStars} />
          </Field>
          <Field label={t('Comment')} hint={t('Optional.')}>
            <Textarea rows={3} maxLength={500} value={comment} onChange={(event) => setComment(event.target.value)} placeholder={t('What went well, or what could be better?')} />
          </Field>
        </DialogBody>
        <DialogFooter>
          <Button onClick={() => current && next(current.lessonId)} disabled={submit.isPending}>
            {t('Skip')}
          </Button>
          <Button type="submit" variant="primary" disabled={stars === 0} loading={submit.isPending}>
            {t('Send review')}
          </Button>
        </DialogFooter>
      </DialogForm>
    </Dialog>
  )
}
