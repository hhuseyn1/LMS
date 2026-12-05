import type { Tokens } from '@/types/models'
import { API_BASE_URL, API_PREFIX, LIMITS } from './config'
import { parseInstant } from './dates'
import { tokenStore } from './tokenStore'
import { t } from '@/i18n'

export class ApiError extends Error {
  readonly status: number

  constructor(message: string, status: number) {
    super(message)
    this.name = 'ApiError'
    this.status = status
  }
}

type QueryValue = string | number | boolean | null | undefined
export type Query = Record<string, QueryValue>

interface RequestOptions {
  query?: Query
  /** JSON body. */
  body?: unknown
  /** Multipart body. */
  form?: FormData
  signal?: AbortSignal
  /** Set to false for endpoints that must not carry a bearer token (login). */
  auth?: boolean
}

/** The API serialises PascalCase; the app works with camelCase. */
export function camelize(value: unknown): unknown {
  if (Array.isArray(value)) return value.map(camelize)
  if (value && typeof value === 'object') {
    const out: Record<string, unknown> = {}
    for (const [key, inner] of Object.entries(value)) {
      out[key.charAt(0).toLowerCase() + key.slice(1)] = camelize(inner)
    }
    return out
  }
  return value
}

function buildUrl(path: string, query?: Query): string {
  const url = new URL(`${API_BASE_URL}${API_PREFIX}${path}`)
  if (query) {
    for (const [key, value] of Object.entries(query)) {
      if (value === null || value === undefined || value === '') continue
      url.searchParams.set(key, String(value))
    }
  }
  return url.toString()
}

// ---------------------------------------------------------------- token refresh

let inflightRefresh: Promise<boolean> | null = null

function normalizeTokens(raw: unknown): Tokens {
  const t = camelize(raw) as Partial<Tokens>
  return {
    accessToken: t.accessToken ?? '',
    refreshToken: t.refreshToken ?? '',
    accessTokenExpires: t.accessTokenExpires ?? null,
    refreshTokenExpires: t.refreshTokenExpires ?? null,
  }
}

/** Exchanges the refresh token for a new pair. Concurrent callers share one request. */
export function refreshTokens(): Promise<boolean> {
  if (inflightRefresh) return inflightRefresh

  inflightRefresh = (async () => {
    const current = tokenStore.get()
    if (!current?.refreshToken) {
      tokenStore.clear()
      return false
    }
    if (current.refreshTokenExpires && parseInstant(current.refreshTokenExpires).getTime() <= Date.now()) {
      tokenStore.clear()
      return false
    }

    try {
      const response = await fetch(`${API_BASE_URL}${API_PREFIX}/Refresh`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ accessToken: current.accessToken, refreshToken: current.refreshToken }),
      })
      if (!response.ok) {
        tokenStore.clear()
        return false
      }
      tokenStore.set(normalizeTokens(await response.json()))
      return true
    } catch {
      // Offline or server unreachable: keep the session, the caller will see the network error.
      return false
    }
  })().finally(() => {
    inflightRefresh = null
  })

  return inflightRefresh
}

/** Returns a usable access token, refreshing it first when it is about to expire. */
export async function getAccessToken(): Promise<string | undefined> {
  const tokens = tokenStore.get()
  if (!tokens) return undefined

  const expiresSoon =
    tokens.accessTokenExpires !== null &&
    parseInstant(tokens.accessTokenExpires).getTime() <= Date.now() + LIMITS.refreshWindowMinutes * 60_000

  if (expiresSoon) {
    const ok = await refreshTokens()
    if (!ok) return undefined
  }
  return tokenStore.get()?.accessToken
}

// ---------------------------------------------------------------- requests

async function toApiError(response: Response): Promise<ApiError> {
  let message = `Request failed (${response.status}).`
  try {
    const payload = (await response.json()) as Record<string, unknown>
    const candidate = payload.Message ?? payload.message ?? payload.title
    if (typeof candidate === 'string' && candidate.trim()) message = candidate
  } catch {
    if (response.status === 403) message = 'You do not have permission to do this.'
    else if (response.status === 404) message = 'The requested item was not found.'
    else if (response.status === 429) message = 'Too many requests. Please wait a moment and try again.'
  }
  return new ApiError(message, response.status)
}

async function send(method: string, path: string, options: RequestOptions): Promise<Response> {
  const useAuth = options.auth !== false

  const dispatch = async (token: string | undefined) => {
    const headers: Record<string, string> = {}
    if (token) headers.Authorization = `Bearer ${token}`

    let body: BodyInit | undefined
    if (options.form) {
      body = options.form
    } else if (options.body !== undefined) {
      headers['Content-Type'] = 'application/json'
      body = JSON.stringify(options.body)
    }

    try {
      return await fetch(buildUrl(path, options.query), { method, headers, body, signal: options.signal })
    } catch (error) {
      if (error instanceof DOMException && error.name === 'AbortError') throw error
      throw new ApiError(t('Could not reach the server. Check your connection and try again.'), 0)
    }
  }

  let response = await dispatch(useAuth ? await getAccessToken() : undefined)

  if (response.status === 401 && useAuth && tokenStore.get()) {
    if (await refreshTokens()) {
      response = await dispatch(tokenStore.get()?.accessToken)
    }
  }

  if (!response.ok) throw await toApiError(response)
  return response
}

async function parse<T>(response: Response): Promise<T> {
  const text = await response.text()
  if (!text) return undefined as T
  try {
    return camelize(JSON.parse(text)) as T
  } catch {
    // Some endpoints answer with a bare string (checkout URL, banner path).
    return text as T
  }
}

export const http = {
  async get<T>(path: string, options: RequestOptions = {}): Promise<T> {
    return parse<T>(await send('GET', path, options))
  },
  async post<T = void>(path: string, options: RequestOptions = {}): Promise<T> {
    return parse<T>(await send('POST', path, options))
  },
  async put<T = void>(path: string, options: RequestOptions = {}): Promise<T> {
    return parse<T>(await send('PUT', path, options))
  },
  async patch<T = void>(path: string, options: RequestOptions = {}): Promise<T> {
    return parse<T>(await send('PATCH', path, options))
  },
  async delete<T = void>(path: string, options: RequestOptions = {}): Promise<T> {
    return parse<T>(await send('DELETE', path, options))
  },

  /** GET that tolerates 404 by returning null (resources that may legitimately not exist). */
  async getOrNull<T>(path: string, options: RequestOptions = {}): Promise<T | null> {
    try {
      return await http.get<T>(path, options)
    } catch (error) {
      if (error instanceof ApiError && error.status === 404) return null
      throw error
    }
  },

  /** Downloads a binary response and hands it to the browser as a file. */
  async download(path: string, fallbackName: string, options: RequestOptions = {}): Promise<void> {
    const response = await send('GET', path, options)
    const blob = await response.blob()
    const disposition = response.headers.get('Content-Disposition') ?? ''
    const encoded = /filename\*=UTF-8''([^;]+)/i.exec(disposition)?.[1]
    const plain = /filename="?([^";]+)"?/i.exec(disposition)?.[1]
    const name = encoded ? decodeURIComponent(encoded) : (plain ?? fallbackName)
    saveBlob(blob, name)
  },
}

export function saveBlob(blob: Blob, filename: string) {
  const url = URL.createObjectURL(blob)
  const link = document.createElement('a')
  link.href = url
  link.download = filename
  document.body.appendChild(link)
  link.click()
  link.remove()
  setTimeout(() => URL.revokeObjectURL(url), 10_000)
}

export function errorMessage(error: unknown, fallback = 'Something went wrong. Please try again.'): string {
  if (error instanceof ApiError) return error.message
  if (error instanceof Error && error.message) return error.message
  return fallback
}
