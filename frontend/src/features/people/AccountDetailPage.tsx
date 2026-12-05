import { useEffect, useState, type ReactNode } from 'react'
import { FormProvider, useForm } from 'react-hook-form'
import { useNavigate, useParams } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { KeyRound, Pencil, Trash2 } from 'lucide-react'
import type { PersonForm } from '@/api/people'
import { Avatar } from '@/components/ui/Avatar'
import { Button } from '@/components/ui/Button'
import { useConfirm } from '@/components/ui/ConfirmProvider'
import { DescriptionList } from '@/components/ui/DescriptionList'
import { PageHeader } from '@/components/ui/PageHeader'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { Section } from '@/components/ui/Section'
import { useAppMutation } from '@/hooks/useAppMutation'
import { formatDate } from '@/lib/dates'
import { fullName } from '@/lib/format'
import { PersonFields, toPersonBody, type PersonValues } from './personForms'
import { ResetPasswordDialog } from './ResetPasswordDialog'
import { t } from '@/i18n'
import { accountLabels, type AccountKind } from './labels'

interface Person {
  id: string
  name: string | null
  surname: string | null
  patronymic: string | null
  email: string | null
  phoneNumber: string | null
  created: string
}

interface AccountDetailPageProps<T extends Person> {
  /** Singular, lower-case: "teacher". */
  noun: AccountKind
  listTitle: string
  listPath: string
  queryKey: string
  get: (id: string) => Promise<T>
  update: (id: string, body: PersonForm) => Promise<unknown>
  remove: (id: string) => Promise<unknown>
  /** Extra sections rendered below the details (e.g. a teacher's groups). */
  children?: (person: T) => ReactNode
}

function toValues(person: Person): PersonValues {
  return {
    name: person.name ?? '',
    surname: person.surname ?? '',
    patronymic: person.patronymic ?? '',
    phoneNumber: person.phoneNumber,
  }
}

export function AccountDetailPage<T extends Person>({
  noun,
  listTitle,
  listPath,
  queryKey,
  get,
  update,
  remove,
  children,
}: AccountDetailPageProps<T>) {
  const { id = '' } = useParams()
  const navigate = useNavigate()
  const confirm = useConfirm()
  const [editing, setEditing] = useState(false)
  const [resetting, setResetting] = useState(false)
  const form = useForm<PersonValues>({ defaultValues: { name: '', surname: '', patronymic: '', phoneNumber: null } })

  const query = useQuery({ queryKey: [queryKey, 'detail', id], queryFn: () => get(id) })

  useEffect(() => {
    if (query.data && !editing) form.reset(toValues(query.data))
  }, [query.data, editing, form])

  const labels = accountLabels(noun)
  const save = useAppMutation((values: PersonValues) => update(id, toPersonBody(values)), {
    success: labels.updated,
    invalidate: [[queryKey]],
    onSuccess: () => setEditing(false),
  })
  const del = useAppMutation(() => remove(id), {
    success: labels.deleted,
    invalidate: [[queryKey]],
    onSuccess: () => navigate(listPath, { replace: true }),
  })

  return (
    <QueryBoundary query={query}>
      {(person) => {
        const name = fullName(person)
        return (
          <>
            <PageHeader
              breadcrumbs={[{ label: listTitle, to: listPath }, { label: name }]}
              title={name}
              description={person.email ?? undefined}
              actions={
                <Button icon={<KeyRound className="size-4" />} onClick={() => setResetting(true)}>
                  {t('Reset password')}
                </Button>
              }
            />

            <div className="space-y-6">
              <Section
                title={t('Details')}
                actions={
                  !editing && (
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
                  <div className="flex flex-col gap-5 sm:flex-row sm:items-start">
                    <Avatar name={name} size="lg" />
                    <DescriptionList
                      className="min-w-0 flex-1"
                      items={[
                        { label: t('First name'), value: person.name },
                        { label: t('Last name'), value: person.surname },
                        { label: t('Patronymic'), value: person.patronymic },
                        { label: t('Phone'), value: person.phoneNumber },
                        { label: t('Email'), value: person.email },
                        { label: t('Added'), value: formatDate(person.created) },
                      ]}
                    />
                  </div>
                )}
              </Section>

              {children?.(person)}

              <Section title={labels.deleteAction} description={t('Removes the account and ends all access.')}>
                <Button
                  variant="danger-outline"
                  icon={<Trash2 className="size-4" />}
                  loading={del.isPending}
                  onClick={async () => {
                    const ok = await confirm({
                      title: labels.deleteTitle,
                      message: (
                        <>
                          <strong>{name}</strong> {t('will lose access. This cannot be undone.')}
                        </>
                      ),
                      confirmLabel: labels.deleteAction,
                      tone: 'danger',
                    })
                    if (ok) del.mutate()
                  }}
                >
                  {labels.deleteAction}
                </Button>
              </Section>
            </div>

            <ResetPasswordDialog open={resetting} onClose={() => setResetting(false)} userId={person.id} userName={name} />
          </>
        )
      }}
    </QueryBoundary>
  )
}
