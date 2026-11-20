import { useEffect, useState } from 'react'
import { useForm } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { BarChart3, LifeBuoy, Plus } from 'lucide-react'
import { supportApi } from '@/api/content'
import { Button, ButtonLink } from '@/components/ui/Button'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { Dialog, DialogBody, DialogFooter, DialogForm } from '@/components/ui/Dialog'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorState } from '@/components/ui/ErrorState'
import { Field } from '@/components/ui/Field'
import { Input, Select, Textarea } from '@/components/ui/controls'
import { PageHeader } from '@/components/ui/PageHeader'
import { Pagination } from '@/components/ui/Pagination'
import { Section } from '@/components/ui/Section'
import { Toolbar } from '@/components/ui/Toolbar'
import { useRole } from '@/features/auth/AuthProvider'
import { STAFF } from '@/features/auth/guards'
import { useAppMutation } from '@/hooks/useAppMutation'
import { useTableState } from '@/hooks/useTableState'
import { formatDateTime } from '@/lib/dates'
import type { SupportTicketStatus as Status } from '@/types/enums'
import type { SupportTicket } from '@/types/models'
import { CATEGORY_LABEL, STATUS_LABEL, STATUS_ORDER, TicketStatusBadge } from './labels'
import { t } from '@/i18n'
import { MAX_LENGTH } from '@/lib/validation'

export default function SupportPage() {
  const role = useRole()
  const isStaff = STAFF.includes(role)
  const table = useTableState({ pageSize: 20 })
  const [status, setStatus] = useState('')
  const [creating, setCreating] = useState(false)

  const query = useQuery({
    queryKey: ['support', 'tickets', table.params.skip, table.params.take, status],
    queryFn: () =>
      supportApi.tickets({ skip: table.params.skip, take: table.params.take, status: status === '' ? undefined : (Number(status) as Status) }),
    placeholderData: keepPreviousData,
  })

  const columns: Column<SupportTicket>[] = [
    ...(isStaff
      ? [{ key: 'creator', header: t('From'), cell: (ticket: SupportTicket) => ticket.creatorName } satisfies Column<SupportTicket>]
      : []),
    { key: 'title', header: t('Subject'), cell: (ticket) => <span className={isStaff ? 'text-ink' : undefined}>{ticket.title}</span> },
    { key: 'category', header: t('Category'), hideBelow: 'lg', cell: (ticket) => CATEGORY_LABEL[ticket.category] },
    { key: 'status', header: t('Status'), cell: (ticket) => <TicketStatusBadge status={ticket.status} /> },
    { key: 'messages', header: t('Messages'), hideBelow: 'md', cell: (ticket) => ticket.messageCount },
    { key: 'created', header: t('Opened'), cell: (ticket) => formatDateTime(ticket.createdAt) },
  ]

  return (
    <>
      <PageHeader
        title={t('Support')}
        description={isStaff ? t('Questions and problems raised by students and teachers.') : t('Ask for help and follow up on your requests.')}
        actions={
          isStaff ? (
            <ButtonLink to="/support/analytics" icon={<BarChart3 className="size-4" />}>
              {t('Analytics')}
            </ButtonLink>
          ) : (
            <Button variant="primary" icon={<Plus className="size-4" />} onClick={() => setCreating(true)}>
              {t('New request')}
            </Button>
          )
        }
      />
      <Section flush>
        <Toolbar>
          <div className="sm:w-52">
            <Select
              aria-label={t('Status')}
              value={status}
              onChange={(event) => {
                setStatus(event.target.value)
                table.resetPage()
              }}
            >
              <option value="">{t('All statuses')}</option>
              {STATUS_ORDER.map((value) => (
                <option key={value} value={value}>
                  {STATUS_LABEL[value]}
                </option>
              ))}
            </Select>
          </div>
        </Toolbar>
        {query.isError ? (
          <ErrorState error={query.error} onRetry={() => void query.refetch()} />
        ) : (
          <>
            <DataTable
              caption={t('Support tickets')}
              columns={columns}
              rows={query.data ? [...query.data.items] : []}
              getKey={(ticket) => ticket.id}
              loading={query.isPending}
              rowHref={(ticket) => `/support/${ticket.id}`}
              empty={
                <EmptyState
                  icon={LifeBuoy}
                  title={status ? t('No tickets with this status') : isStaff ? t('No support tickets yet') : t('You haven’t sent any requests')}
                  description={status || isStaff ? undefined : t('If something isn’t working or you have a question, send a request and the office will reply here.')}
                  action={!isStaff && !status && <Button variant="primary" icon={<Plus className="size-4" />} onClick={() => setCreating(true)}>{t('New request')}</Button>}
                />
              }
            />
            <Pagination page={table.page} pageSize={table.pageSize} total={query.data?.count ?? 0} onPageChange={table.setPage} onPageSizeChange={table.setPageSize} pageSizes={[10, 20, 30]} />
          </>
        )}
      </Section>
      <NewTicketDialog open={creating} onClose={() => setCreating(false)} />
    </>
  )
}

function NewTicketDialog({ open, onClose }: { open: boolean; onClose: () => void }) {
  const navigate = useNavigate()
  const { register, handleSubmit, reset, formState } = useForm<{ title: string; message: string }>({ defaultValues: { title: '', message: '' } })

  useEffect(() => {
    if (open) reset({ title: '', message: '' })
  }, [open, reset])

  const create = useAppMutation((values: { title: string; message: string }) => supportApi.create({ title: values.title.trim(), initialMessage: values.message.trim() }), {
    success: t('Request sent.'),
    invalidate: [['support']],
    onSuccess: (id) => {
      onClose()
      navigate(`/support/${String(id).replace(/"/g, '')}`)
    },
  })

  return (
    <Dialog open={open} onClose={onClose} dismissible={!create.isPending} title={t('New support request')} description={t('Describe the problem and the office will reply in the conversation.')} size="md">
      <DialogForm onSubmit={handleSubmit((values) => create.mutate(values))}>
        <DialogBody className="space-y-4">
          <Field label={t('Subject')} required error={formState.errors.title?.message}>
            <Input autoFocus autoComplete="off" maxLength={200} placeholder={t('A short summary')} {...register('title', { validate: (value) => value.trim().length > 0 || t('Enter a subject.') })} />
          </Field>
          <Field label={t('Details')} required error={formState.errors.message?.message}>
            <Textarea rows={5} maxLength={MAX_LENGTH.supportMessage} placeholder={t('What happened? Include dates, names or screens if they help.')} {...register('message', { validate: (value) => value.trim().length > 0 || t('Describe the problem.') })} />
          </Field>
        </DialogBody>
        <DialogFooter>
          <Button onClick={onClose} disabled={create.isPending}>{t('Cancel')}</Button>
          <Button type="submit" variant="primary" loading={create.isPending}>{t('Send request')}</Button>
        </DialogFooter>
      </DialogForm>
    </Dialog>
  )
}

