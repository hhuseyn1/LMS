import { useEffect, useMemo, useRef, useState } from 'react'
import { useParams } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { Send, WifiOff } from 'lucide-react'
import { supportApi } from '@/api/content'
import { Alert } from '@/components/ui/Alert'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { useConfirm } from '@/components/ui/ConfirmProvider'
import { DescriptionList } from '@/components/ui/DescriptionList'
import { PageHeader } from '@/components/ui/PageHeader'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { Section } from '@/components/ui/Section'
import { useToast } from '@/components/ui/Toast'
import { useCurrentUser } from '@/features/auth/AuthProvider'
import { STAFF } from '@/features/auth/guards'
import { useAppMutation } from '@/hooks/useAppMutation'
import { cn } from '@/lib/cn'
import { formatDateTime } from '@/lib/dates'
import { Role, SupportTicketStatus } from '@/types/enums'
import type { SupportMessage, SupportTicketDetail } from '@/types/models'
import { CATEGORY_LABEL, STATUS_LABEL, STATUS_ORDER, TicketStatusBadge } from './labels'
import { useSupportChat } from './useSupportChat'
import { t } from '@/i18n'

export default function TicketPage() {
  const { ticketId = '' } = useParams()
  const query = useQuery({ queryKey: ['support', 'ticket', ticketId], queryFn: () => supportApi.ticket(ticketId) })

  return (
    <QueryBoundary query={query}>
      {(ticket) => (
        <>
          <PageHeader
            breadcrumbs={[{ label: t('Support'), to: '/support' }, { label: ticket.title }]}
            title={ticket.title}
            meta={<TicketStatusBadge status={ticket.status} />}
          />
          <Conversation ticket={ticket} />
        </>
      )}
    </QueryBoundary>
  )
}

function Conversation({ ticket }: { ticket: SupportTicketDetail }) {
  const user = useCurrentUser()
  const toast = useToast()
  const confirm = useConfirm()
  const isStaff = STAFF.includes(user.role)
  const chat = useSupportChat(ticket.id)
  const [draft, setDraft] = useState('')
  const [sending, setSending] = useState(false)
  const bottom = useRef<HTMLDivElement>(null)
  const closed = ticket.status === SupportTicketStatus.Closed

  // The ticket's opening message is the first entry of the conversation.
  const messages = useMemo<SupportMessage[]>(() => {
    const opening: SupportMessage = {
      id: `opening-${ticket.id}`,
      ticketId: ticket.id,
      senderId: ticket.creatorId,
      senderName: ticket.creatorName,
      content: ticket.initialMessage,
      sentAt: ticket.createdAt,
      isFromStaff: false,
    }
    const seen = new Set(ticket.messages.map((message) => message.id))
    const fresh = chat.live.filter((message) => !seen.has(message.id))
    return [opening, ...ticket.messages, ...fresh]
  }, [ticket, chat.live])

  useEffect(() => {
    bottom.current?.scrollIntoView({ block: 'end' })
  }, [messages.length])

  const setStatus = useAppMutation((status: SupportTicketStatus) => supportApi.setStatus(ticket.id, status), {
    success: t('Status updated.'),
    invalidate: [['support']],
  })
  const close = useAppMutation(() => supportApi.close(ticket.id), {
    success: t('Request closed.'),
    invalidate: [['support']],
  })

  async function submit() {
    const content = draft.trim()
    if (!content || sending) return
    setSending(true)
    try {
      await chat.send(content)
      setDraft('')
    } catch (error) {
      toast.error(error, t('The message could not be sent.'))
    } finally {
      setSending(false)
    }
  }

  return (
    <div className="grid gap-6 lg:grid-cols-[minmax(0,1fr)_20rem]">
      <section aria-label={t('Conversation')} className="flex min-h-[28rem] flex-col overflow-hidden rounded-lg border border-line bg-surface lg:h-[calc(100dvh-13rem)]">
        <div className="flex-1 space-y-4 overflow-y-auto px-4 py-5 sm:px-5" role="log" aria-live="polite" aria-relevant="additions">
          {messages.map((message) => {
            const mine = message.senderId === user.id
            return (
              <div key={message.id} className={cn('flex flex-col', mine ? 'items-end' : 'items-start')}>
                <p className="mb-1 flex items-center gap-2 text-xs text-ink-3">
                  <span className="font-medium text-ink-2">{mine ? t('You') : message.senderName}</span>
                  {message.isFromStaff && !mine && <Badge tone="brand">{t('Staff')}</Badge>}
                  <time dateTime={message.sentAt}>{formatDateTime(message.sentAt)}</time>
                </p>
                <p
                  className={cn(
                    'max-w-[85%] rounded-lg px-3.5 py-2 text-sm leading-relaxed whitespace-pre-wrap sm:max-w-[75%]',
                    mine ? 'rounded-tr-sm bg-brand-600 text-white' : 'rounded-tl-sm bg-sunken text-ink',
                  )}
                >
                  {message.content}
                </p>
              </div>
            )
          })}
          <div ref={bottom} />
        </div>

        <div className="border-t border-line p-3 sm:p-4">
          {chat.status !== 'connected' && !closed && (
            <p className="mb-2 flex items-center gap-1.5 text-xs text-ink-3" role="status">
              <WifiOff className="size-3.5" aria-hidden="true" />
              {chat.status === 'offline' ? t('Disconnected from live chat. Reload the page to reconnect.') : t('Connecting to live chat…')}
            </p>
          )}
          {closed ? (
            <p className="text-[13px] text-ink-3">{t('This request is closed, so new messages can’t be added.')}</p>
          ) : (
            <form
              className="flex items-end gap-2"
              onSubmit={(event) => {
                event.preventDefault()
                void submit()
              }}
            >
              <label className="sr-only" htmlFor="chat-message">
                {t('Message')}
              </label>
              <textarea
                id="chat-message"
                rows={1}
                value={draft}
                maxLength={2000}
                placeholder={t('Write a message…')}
                onChange={(event) => setDraft(event.target.value)}
                onKeyDown={(event) => {
                  if (event.key === 'Enter' && !event.shiftKey) {
                    event.preventDefault()
                    void submit()
                  }
                }}
                className="max-h-32 min-h-11 flex-1 resize-none rounded-md border border-line-strong bg-surface px-3 py-2.5 text-base text-ink placeholder:text-ink-4 focus:border-brand-500 focus:outline-2 focus:outline-brand-500/30 sm:min-h-9 sm:py-1.5 sm:text-sm"
              />
              <Button type="submit" variant="primary" icon={<Send className="size-4" />} loading={sending} disabled={!draft.trim() || chat.status !== 'connected'}>
                {t('Send')}
              </Button>
            </form>
          )}
        </div>
      </section>

      <aside className="space-y-4 self-start">
        <Section title={t('Details')}>
          <DescriptionList
            columns={1}
            items={[
              ...(isStaff
                ? [{ label: t('From'), value: <span>{ticket.creatorName} <Badge>{ticket.creatorRole === Role.Teacher ? t('Teacher') : t('Student')}</Badge></span> }]
                : []),
              { label: t('Category'), value: CATEGORY_LABEL[ticket.category] },
              { label: t('Status'), value: <TicketStatusBadge status={ticket.status} /> },
              { label: t('Opened'), value: formatDateTime(ticket.createdAt) },
              ...(ticket.resolvedAt ? [{ label: t('Closed'), value: formatDateTime(ticket.resolvedAt) }] : []),
            ]}
          />
        </Section>

        {isStaff ? (
          <Section title={t('Change status')}>
            <div className="grid grid-cols-2 gap-2">
              {STATUS_ORDER.map((status) => (
                <Button
                  key={status}
                  size="sm"
                  variant={ticket.status === status ? 'primary' : 'secondary'}
                  disabled={ticket.status === status}
                  loading={setStatus.isPending && setStatus.variables === status}
                  onClick={() => setStatus.mutate(status)}
                >
                  {STATUS_LABEL[status]}
                </Button>
              ))}
            </div>
          </Section>
        ) : (
          !closed && (
            <Section title={t('Resolved?')} description={t('Close the request if you don’t need any more help.')}>
              <Button
                variant="danger-outline"
                loading={close.isPending}
                onClick={async () => {
                  const ok = await confirm({
                    title: t('Close this request?'),
                    message: t('You won’t be able to add messages afterwards.'),
                    confirmLabel: t('Close request'),
                  })
                  if (ok) close.mutate()
                }}
              >
                {t('Close request')}
              </Button>
            </Section>
          )
        )}
        {closed && !isStaff && <Alert tone="info">{t('This request is closed.')}</Alert>}
      </aside>
    </div>
  )
}
