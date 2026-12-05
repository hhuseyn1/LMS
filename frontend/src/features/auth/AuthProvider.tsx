import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { authApi } from '@/api/auth'
import { ApiError } from '@/lib/http'
import { tokenStore } from '@/lib/tokenStore'
import type { Role } from '@/types/enums'
import type { SelfInfo, UserProfile } from '@/types/models'
import { t } from '@/i18n'

type Status = 'loading' | 'authenticated' | 'anonymous' | 'error'

interface AuthContextValue {
  status: Status
  user: SelfInfo | null
  login: (email: string, password: string) => Promise<SelfInfo>
  logout: () => Promise<void>
  retry: () => void
}

const AuthContext = createContext<AuthContextValue | null>(null)

export function AuthProvider({ children }: { children: ReactNode }) {
  const queryClient = useQueryClient()
  const [status, setStatus] = useState<Status>(() => (tokenStore.get() ? 'loading' : 'anonymous'))
  const [user, setUser] = useState<SelfInfo | null>(null)
  const [attempt, setAttempt] = useState(0)

  // Restore the session on first load (and when the user asks to retry).
  useEffect(() => {
    if (!tokenStore.get()) return
    let cancelled = false

    authApi
      .self()
      .then((self) => {
        if (cancelled) return
        setUser(self)
        setStatus('authenticated')
      })
      .catch((error: unknown) => {
        if (cancelled) return
        // A rejected session is final; anything else (offline, 5xx) is worth retrying.
        if (error instanceof ApiError && (error.status === 401 || error.status === 403)) {
          tokenStore.clear()
        } else {
          setStatus('error')
        }
      })

    return () => {
      cancelled = true
    }
  }, [attempt])

  // Tokens cleared elsewhere (refresh failed, another tab signed out).
  useEffect(
    () =>
      tokenStore.subscribe((tokens) => {
        if (tokens === null) {
          setUser(null)
          setStatus('anonymous')
          queryClient.clear()
        }
      }),
    [queryClient],
  )

  const login = useCallback(async (email: string, password: string) => {
    const tokens = await authApi.login(email, password)
    if (!tokens.accessToken) throw new ApiError(t('Sign-in failed. Please try again.'), 500)
    tokenStore.set(tokens)
    try {
      const self = await authApi.self()
      setUser(self)
      setStatus('authenticated')
      return self
    } catch (error) {
      tokenStore.clear()
      throw error
    }
  }, [])

  const logout = useCallback(async () => {
    try {
      await authApi.logout()
    } catch {
      /* the session is dropped locally either way */
    }
    tokenStore.clear()
  }, [])

  const retry = useCallback(() => {
    setStatus('loading')
    setAttempt((value) => value + 1)
  }, [])

  const value = useMemo(() => ({ status, user, login, logout, retry }), [status, user, login, logout, retry])
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth(): AuthContextValue {
  const ctx = useContext(AuthContext)
  if (!ctx) throw new Error(t('useAuth must be used inside <AuthProvider>'))
  return ctx
}

/** The signed-in user. Only call inside routes protected by <RequireAuth>. */
export function useCurrentUser(): SelfInfo {
  const { user } = useAuth()
  if (!user) throw new Error(t('useCurrentUser requires an authenticated user'))
  return user
}

export function useRole(): Role {
  return useCurrentUser().role
}

/** Full profile (photo, names, group) for the signed-in user. */
export function useProfile() {
  const { status } = useAuth()
  return useQuery<UserProfile>({
    queryKey: ['profile'],
    queryFn: authApi.profile,
    enabled: status === 'authenticated',
    staleTime: 5 * 60_000,
  })
}
