import { useCallback, useEffect, useRef, useState } from 'react'
import { HubConnection, HubConnectionBuilder, HubConnectionState, LogLevel } from '@microsoft/signalr'
import { API_BASE_URL } from '@/lib/config'
import { camelize, getAccessToken } from '@/lib/http'
import type { SupportMessage } from '@/types/models'
import { t } from '@/i18n'

type ConnectionStatus = 'connecting' | 'connected' | 'reconnecting' | 'offline'

/**
 * Live messages for one support ticket over the SignalR hub. Messages that
 * arrive while the page is open are returned in `live`; the caller merges them
 * with the history it loaded over REST.
 */
export function useSupportChat(ticketId: string) {
  const connection = useRef<HubConnection | null>(null)
  const [status, setStatus] = useState<ConnectionStatus>('connecting')
  const [live, setLive] = useState<SupportMessage[]>([])

  useEffect(() => {
    const hub = new HubConnectionBuilder()
      .withUrl(`${API_BASE_URL}/hubs/support`, { accessTokenFactory: async () => (await getAccessToken()) ?? '', withCredentials: false })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.None)
      .build()
    connection.current = hub
    let disposed = false

    hub.on('ReceiveMessage', (raw: unknown) => {
      const message = camelize(raw) as SupportMessage
      setLive((current) => (current.some((item) => item.id === message.id) ? current : [...current, message]))
    })
    hub.onreconnecting(() => setStatus('reconnecting'))
    hub.onreconnected(async () => {
      try {
        await hub.invoke('JoinTicket', ticketId)
        setStatus('connected')
      } catch {
        setStatus('offline')
      }
    })
    hub.onclose(() => {
      if (!disposed) setStatus('offline')
    })

    hub
      .start()
      .then(() => hub.invoke('JoinTicket', ticketId))
      .then(() => {
        if (!disposed) setStatus('connected')
      })
      .catch(() => {
        if (!disposed) setStatus('offline')
      })

    return () => {
      disposed = true
      void hub.stop()
    }
  }, [ticketId])

  const send = useCallback(
    async (content: string) => {
      const hub = connection.current
      if (!hub || hub.state !== HubConnectionState.Connected) throw new Error(t('Not connected to the chat. Please wait a moment and try again.'))
      await hub.invoke('SendMessage', ticketId, content)
    },
    [ticketId],
  )

  return { status, live, send }
}
