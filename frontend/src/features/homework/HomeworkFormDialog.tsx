import { useEffect, useState } from 'react'
import { Controller, useForm } from 'react-hook-form'
import { useQuery } from '@tanstack/react-query'
import { groupsApi } from '@/api/groups'
import { homeworkApi } from '@/api/homework'
import { Button } from '@/components/ui/Button'
import { Dialog, DialogBody, DialogFooter, DialogForm } from '@/components/ui/Dialog'
import { Field } from '@/components/ui/Field'
import { FileInput } from '@/components/ui/FileInput'
import { Input, Select, Textarea } from '@/components/ui/controls'
import { useAppMutation } from '@/hooks/useAppMutation'
import { addDays, deadlineToInput, inputToDeadline, today } from '@/lib/dates'
import type { Homework } from '@/types/models'
import { t } from '@/i18n'
import { MAX_LENGTH } from '@/lib/validation'

interface Values {
  title: string
  groupId: string
  deadline: string
  comment: string
}

interface HomeworkFormDialogProps {
  /** A homework to edit, "new" to create, or null when closed. */
  target: Homework | 'new' | null
  onClose: () => void
}

export function HomeworkFormDialog({ target, onClose }: HomeworkFormDialogProps) {
  const homework = target !== null && target !== 'new' ? target : null
  const open = target !== null
  const [file, setFile] = useState<File | null>(null)
  const [fileMissing, setFileMissing] = useState(false)
  const groups = useQuery({ queryKey: ['groups', 'teaching', 'all'], queryFn: () => groupsApi.teaching({ take: 30 }).then((page) => page.items), enabled: open })
  const { register, control, handleSubmit, reset, formState } = useForm<Values>({
    defaultValues: { title: '', groupId: '', deadline: addDays(today(), 7), comment: '' },
  })
  const { errors } = formState

  useEffect(() => {
    if (!open) return
    reset({
      title: homework?.title ?? '',
      groupId: homework?.groupId ?? '',
      deadline: homework ? deadlineToInput(homework.deadline) : addDays(today(), 7),
      comment: homework?.comment ?? '',
    })
    setFile(null)
    setFileMissing(false)
  }, [open, homework, reset])

  const save = useAppMutation<Values, unknown>(
    (values: Values) => {
      const originalDeadline = homework ? deadlineToInput(homework.deadline) : null
      const common = {
        title: values.title.trim(),
        comment: values.comment.trim(),
        // Unchanged deadlines are left alone: the API rejects dates in the past.
        deadline: values.deadline === originalDeadline ? undefined : inputToDeadline(values.deadline),
        file,
      }
      return homework ? homeworkApi.update(homework.id, common) : homeworkApi.create({ ...common, groupId: values.groupId })
    },
    { success: homework ? t('Homework updated.') : t('Homework created.'), invalidate: [['homework']], onSuccess: onClose },
  )

  function submit(values: Values) {
    if (!homework && !file) {
      setFileMissing(true)
      return
    }
    save.mutate(values)
  }

  return (
    <Dialog open={open} onClose={onClose} dismissible={!save.isPending} title={homework ? t('Edit homework') : t('New homework')} size="lg">
      <DialogForm onSubmit={handleSubmit(submit)}>
        <DialogBody className="space-y-4">
          <Field label={t('Title')} required error={errors.title?.message}>
            <Input autoFocus autoComplete="off" maxLength={200} {...register('title', { validate: (value) => value.trim().length > 0 || t('Enter a title.') })} />
          </Field>

          <div className="grid gap-4 sm:grid-cols-2">
            <Field label={t('Group')} required error={errors.groupId?.message} hint={homework ? t('A homework’s group can’t be changed.') : undefined}>
              <Controller
                control={control}
                name="groupId"
                rules={{ required: t('Choose a group.') }}
                render={({ field }) => (
                  <Select {...field} disabled={Boolean(homework)}>
                    <option value="">{groups.isPending ? t('Loading…') : t('Select a group')}</option>
                    {groups.data?.map((group) => (
                      <option key={group.id} value={group.id}>
                        {group.name}
                      </option>
                    ))}
                  </Select>
                )}
              />
            </Field>
            <Field label={t('Deadline')} required error={errors.deadline?.message} hint={t('Students can submit until the end of this day.')}>
              <Input
                type="date"
                {...register('deadline', {
                  required: t('Choose a deadline.'),
                  validate: (value) => !homework && value < today() ? t('The deadline can’t be in the past.') : true,
                })}
              />
            </Field>
          </div>

          <Field label={t('Instructions')} hint={t('Optional. Shown to students with the task.')}>
            <Textarea rows={3} maxLength={MAX_LENGTH.description} {...register('comment')} />
          </Field>

          <Field label={homework ? t('Replace task file') : t('Task file')} required={!homework} error={fileMissing ? t('Attach the task file.') : undefined} hint={homework ? t('Leave empty to keep the current file.') : undefined}>
            <FileInput
              file={file}
              onChange={(next) => {
                setFile(next)
                setFileMissing(false)
              }}
              disabled={save.isPending}
              placeholder={homework?.fileName ? t('Current file: {{fileName}}', { fileName: homework.fileName }) : t('No file selected')}
            />
          </Field>
        </DialogBody>
        <DialogFooter>
          <Button onClick={onClose} disabled={save.isPending}>{t('Cancel')}</Button>
          <Button type="submit" variant="primary" loading={save.isPending}>{homework ? t('Save changes') : t('Create homework')}</Button>
        </DialogFooter>
      </DialogForm>
    </Dialog>
  )
}
