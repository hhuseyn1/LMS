import { useCallback, useEffect, useRef, useState } from 'react'
import { HubConnection, HubConnectionBuilder, HubConnectionState, LogLevel } from '@microsoft/signalr'
import { API_BASE_URL } from '@/lib/config'
import { camelize, getAccessToken } from '@/lib/http'
import type { QuizSessionState } from '@/types/quiz'
import { t } from '@/i18n'

export type HubStatus = 'connecting' | 'connected' | 'reconnecting' | 'offline'

type Handlers = Record<string, (...args: unknown[]) => void>

/** The server's "message (parameter 'x')" suffix and SignalR's wrapper text are noise for users. */
export function hubErrorMessage(error: unknown): string {
  const raw = error instanceof Error ? error.message : String(error)
  const match = /HubException: (.*)$/.exec(raw)
  return match ? match[1] : t('Something went wrong. Please try again.')
}

/**
 * One SignalR connection to the quiz hub for a session. `enter` is the hub method that
 * registers this client (HostSession or JoinSession); it runs on connect and after every
 * reconnect, and its returned snapshot replaces the local state.
 */
export function useQuizHub(sessionId: string, enter: 'HostSession' | 'JoinSession', handlers: Handlers) {
  const connection = useRef<HubConnection | null>(null)
  const handlersRef = useRef(handlers)
  handlersRef.current = handlers
  const [status, setStatus] = useState<HubStatus>('connecting')
  const [state, setState] = useState<QuizSessionState | null>(null)
  const [error, setError] = useState<string | null>(null)
  /** Server clock minus local clock, so countdowns agree across devices. */
  const [clockOffset, setClockOffset] = useState(0)

  const accept = useCallback((raw: unknown) => {
    const next = camelize(raw) as QuizSessionState
    setClockOffset(new Date(next.serverTime).getTime() - Date.now())
    setState((previous) => ({ ...next, me: next.me ?? previous?.me ?? null }))
    return next
  }, [])

  useEffect(() => {
    const hub = new HubConnectionBuilder()
      // Auth is a bearer token, not a cookie. Without credentials the hub also works with the
      // development CORS policy, which allows any origin and so cannot allow credentials.
      .withUrl(`${API_BASE_URL}/hubs/quiz`, { accessTokenFactory: async () => (await getAccessToken()) ?? '', withCredentials: false })
      .withAutomaticReconnect([0, 1000, 2000, 5000, 5000, 10000, 10000, 30000])
      .configureLogging(LogLevel.None)
      .build()
    connection.current = hub
    let disposed = false

    const register = async () => {
      try {
        const snapshot = await hub.invoke(enter, sessionId)
        if (disposed) return
        accept(snapshot)
        setError(null)
        setStatus('connected')
      } catch (err) {
        if (disposed) return
        setError(hubErrorMessage(err))
        setStatus('offline')
      }
    }

    hub.on('StateChanged', (raw: unknown) => accept(raw))
    for (const name of ['ParticipantChanged', 'StudentExited', 'BlockChanged', 'AnswerCount']) {
      hub.on(name, (...args: unknown[]) => handlersRef.current[name]?.(...args.map((arg) => camelize(arg))))
    }
    hub.onreconnecting(() => setStatus('reconnecting'))
    hub.onreconnected(() => void register())
    hub.onclose(() => {
      if (!disposed) setStatus('offline')
    })

    hub
      .start()
      .then(register)
      .catch(() => {
        if (!disposed) setStatus('offline')
      })

    return () => {
      disposed = true
      void hub.stop()
    }
  }, [sessionId, enter, accept])

  const invoke = useCallback(async <T = void,>(method: string, ...args: unknown[]): Promise<T> => {
    const hub = connection.current
    if (!hub || hub.state !== HubConnectionState.Connected) throw new Error(t('Not connected. Please wait a moment and try again.'))
    try {
      return camelize(await hub.invoke(method, ...args)) as T
    } catch (err) {
      throw new Error(hubErrorMessage(err))
    }
  }, [])

  /** Re-runs the enter call, e.g. after the teacher unblocks this student. */
  const rejoin = useCallback(async () => {
    const hub = connection.current
    if (!hub || hub.state !== HubConnectionState.Connected) return
    accept(await hub.invoke(enter, sessionId))
  }, [accept, enter, sessionId])

  return { status, state, setState, error, invoke, rejoin, clockOffset }
}

/**
 * Seconds left on the current question, ticking down. Computed on every render (the
 * interval only forces re-renders) so it is never stale when a new question arrives.
 */
export function useCountdown(endsAt: string | undefined, clockOffset: number, running: boolean) {
  const [, setTick] = useState(0)

  useEffect(() => {
    if (!running || !endsAt) return
    const timer = window.setInterval(() => setTick((tick) => tick + 1), 250)
    return () => window.clearInterval(timer)
  }, [endsAt, running])

  if (!endsAt) return 0
  return Math.max(0, Math.ceil((new Date(endsAt).getTime() - (Date.now() + clockOffset)) / 1000))
}
