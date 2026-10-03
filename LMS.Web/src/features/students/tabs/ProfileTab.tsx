import { useEffect, useState } from 'react'
import { FormProvider, useForm } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { Pencil, Trash2 } from 'lucide-react'
import { studentsApi } from '@/api/people'
import { Alert } from '@/components/ui/Alert'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { useConfirm } from '@/components/ui/ConfirmProvider'
import { DescriptionList } from '@/components/ui/DescriptionList'
import { Dialog, DialogBody, DialogFooter, DialogForm } from '@/components/ui/Dialog'
import { Field } from '@/components/ui/Field'
import { Textarea } from '@/components/ui/controls'
import { Section } from '@/components/ui/Section'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { ListSkeleton } from '@/components/ui/Skeleton'
import { useToast } from '@/components/ui/Toast'
import { useAppMutation } from '@/hooks/useAppMutation'
import { ApiError } from '@/lib/http'
import { formatDate } from '@/lib/dates'
import { fullName } from '@/lib/format'
import type { Student } from '@/types/models'
import { PersonFields, toPersonBody, type PersonValues } from '../../people/personForms'
import { t } from '@/i18n'

function toValues(student: Student): PersonValues {
  return {
    name: student.name ?? '',
    surname: student.surname ?? '',
    patronymic: student.patronymic ?? '',
    phoneNumber: student.phoneNumber,
  }
}

export function ProfileTab({ student }: { student: Student }) {
  const [editing, setEditing] = useState(false)
  const form = useForm<PersonValues>({ defaultValues: toValues(student) })

  useEffect(() => {
    if (!editing) form.reset(toValues(student))
  }, [editing, student, form])

  const save = useAppMutation((values: PersonValues) => studentsApi.update(student.id, toPersonBody(values)), {
    success: t('Student details updated.'),
    invalidate: [['students']],
    onSuccess: () => setEditing(false),
  })

  return (
    <div className="grid gap-6 lg:grid-cols-[minmax(0,1fr)_22rem]">
      <div className="space-y-6">
        <Section
          title={t('Personal details')}
          actions={
            editing ? null : (
              <Button size="sm" icon={<Pencil className="size-3.5" />} onClick={() => setEditing(true)}>
                {t('Edit')}
              </Button>
            )
          }
        >
          {editing ? (
            <FormProvider {...form}>
              <form noValidate onSubmit={form.handleSubmit((values) => save.mutate(values))} className="space-y-5">
                <PersonFields />
                <div className="flex flex-col-reverse gap-2 sm:flex-row sm:justify-end">
                  <Button onClick={() => setEditing(false)} disabled={save.isPending}>
                    {t('Cancel')}
                  </Button>
                  <Button type="submit" variant="primary" loading={save.isPending}>
                    {t('Save changes')}
                  </Button>
                </div>
              </form>
            </FormProvider>
          ) : (
            <DescriptionList
              items={[
                { label: t('First name'), value: student.name },
                { label: t('Last name'), value: student.surname },
                { label: t('Patronymic'), value: student.patronymic },
                { label: t('Phone'), value: student.phoneNumber },
                { label: t('Email'), value: student.email },
                { label: t('Joined'), value: formatDate(student.created) },
              ]}
            />
          )}
        </Section>

        <GraduationSection student={student} />
        <DangerZone student={student} />
      </div>

      <GroupHistorySection studentId={student.id} />
    </div>
  )
}

function GroupHistorySection({ studentId }: { studentId: string }) {
  const query = useQuery({ queryKey: ['students', 'group-history', studentId], queryFn: () => studentsApi.groupHistory(studentId) })

  return (
    <Section title={t('Group history')} className="self-start">
      <QueryBoundary
        query={query}
        loading={<ListSkeleton rows={3} />}
        isEmpty={(items) => items.length === 0}
        empty={<p className="text-[13px] text-ink-3">{t('This student has not been in a group yet.')}</p>}
      >
        {(items) => (
          <ol className="relative space-y-4 border-l border-line pl-4">
            {items.map((item) => (
              <li key={`${item.groupId}-${item.joinedAt}`} className="relative">
                <span className="absolute top-1.5 -left-[1.3125rem] size-2.5 rounded-full border-2 border-surface bg-brand-500" aria-hidden="true" />
                <p className="text-sm font-medium text-ink">{item.groupName ?? t('Deleted group')}</p>
                <p className="text-xs text-ink-3">
                  {formatDate(item.joinedAt)} – {item.leftAt ? formatDate(item.leftAt) : t('present')}
                </p>
              </li>
            ))}
          </ol>
        )}
      </QueryBoundary>
    </Section>
  )
}

function GraduationSection({ student }: { student: Student }) {
  const query = useQuery({
    queryKey: ['students', 'graduation', student.id],
    queryFn: () => studentsApi.graduation(student.id),
    enabled: Boolean(student.graduatedAt),
  })
  if (!student.graduatedAt) return null

  return (
    <Section title={t('Graduation certificate')} description={t('Graduated {{value}}', { value: formatDate(student.graduatedAt) })} flush>
      <QueryBoundary query={query} loading={<div className="p-5"><ListSkeleton rows={3} /></div>}>
        {(snapshot) =>
          snapshot ? (
            <div className="overflow-x-auto">
              <table className="w-full text-left text-[13px]">
                <caption className="sr-only">{t('Graduation grades for {{track}}', { track: snapshot.trackName ?? '' })}</caption>
                <thead>
                  <tr className="border-b border-line bg-canvas/70 text-xs font-semibold tracking-wide text-ink-3 uppercase">
                    <th scope="col" className="px-5 py-2.5">{t('Course')}</th>
                    <th scope="col" className="px-5 py-2.5 text-center">{t('Grade')}</th>
                    <th scope="col" className="px-5 py-2.5 text-right">{t('Completed')}</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-line">
                  {snapshot.courses.map((course) => (
                    <tr key={course.courseId}>
                      <td className="px-5 py-2.5 text-ink">{course.courseName}</td>
                      <td className="px-5 py-2.5 text-center"><Badge tone="brand">{course.grade}</Badge></td>
                      <td className="px-5 py-2.5 text-right text-ink-3">{formatDate(course.gradedAt)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          ) : (
            <p className="p-5 text-[13px] text-ink-3">{t('No certificate details were recorded.')}</p>
          )
        }
      </QueryBoundary>
    </Section>
  )
}

function DangerZone({ student }: { student: Student }) {
  const navigate = useNavigate()
  const confirm = useConfirm()
  const toast = useToast()
  const [reasonOpen, setReasonOpen] = useState(false)
  const [reason, setReason] = useState('')
  const name = fullName(student)

  const remove = useAppMutation(
    (options?: { cancelPendingPayments: boolean; reason: string }) => studentsApi.remove(student.id, options),
    {
      success: t('Student deleted.'),
      invalidate: [['students'], ['groups']],
      silentError: true,
      onSuccess: () => navigate('/students', { replace: true }),
      onError: (error) => {
        // 409: unpaid installments exist, so the caller must say why they're cancelled.
        if (error instanceof ApiError && error.status === 409) setReasonOpen(true)
        else toast.error(error)
      },
    },
  )

  async function onDelete() {
    const ok = await confirm({
      title: t('Delete student?'),
      message: (
        <>
          <strong>{name}</strong> {t('will be removed from their group and lose access. This cannot be undone.')}
        </>
      ),
      confirmLabel: t('Delete student'),
      tone: 'danger',
    })
    if (ok) remove.mutate(undefined)
  }

  return (
    <Section title={t('Delete student')} description={t('Removes the account and ends all access.')}>
      <Button variant="danger-outline" icon={<Trash2 className="size-4" />} loading={remove.isPending && !reasonOpen} onClick={onDelete}>
        {t('Delete student')}
      </Button>

      <Dialog
        open={reasonOpen}
        onClose={() => setReasonOpen(false)}
        dismissible={!remove.isPending}
        title={t('This student has unpaid installments')}
        size="sm"
      >
        <DialogForm
          onSubmit={(event) => {
            event.preventDefault()
            if (reason.trim()) remove.mutate({ cancelPendingPayments: true, reason: reason.trim() })
          }}
        >
          <DialogBody className="space-y-4">
            <Alert tone="warning">{t('Deleting will cancel every pending installment. Give a reason so the cancellation is on record.')}</Alert>
            <Field label={t('Reason for cancelling payments')} required>
              <Textarea value={reason} onChange={(event) => setReason(event.target.value)} rows={3} maxLength={500} />
            </Field>
          </DialogBody>
          <DialogFooter>
            <Button onClick={() => setReasonOpen(false)} disabled={remove.isPending}>
              {t('Cancel')}
            </Button>
            <Button type="submit" variant="danger" loading={remove.isPending} disabled={!reason.trim()}>
              {t('Cancel payments and delete')}
            </Button>
          </DialogFooter>
        </DialogForm>
      </Dialog>
    </Section>
  )
}
