import type { Tokens } from '@/types/models'

const STORAGE_KEY = 'lms.tokens'

type Listener = (tokens: Tokens | null) => void

let cache: Tokens | null | undefined
const listeners = new Set<Listener>()

function read(): Tokens | null {
  try {
    const raw = localStorage.getItem(STORAGE_KEY)
    return raw ? (JSON.parse(raw) as Tokens) : null
  } catch {
    return null
  }
}

export const tokenStore = {
  get(): Tokens | null {
    if (cache === undefined) cache = read()
    return cache
  },

  set(tokens: Tokens) {
    cache = tokens
    try {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(tokens))
    } catch {
      /* storage unavailable: keep the session in memory only */
    }
    listeners.forEach((listener) => listener(tokens))
  },

  clear() {
    cache = null
    try {
      localStorage.removeItem(STORAGE_KEY)
    } catch {
      /* ignore */
    }
    listeners.forEach((listener) => listener(null))
  },

  subscribe(listener: Listener) {
    listeners.add(listener)
    return () => {
      listeners.delete(listener)
    }
  },
}

// Keep tabs in sync: signing out in one tab signs out all of them.
window.addEventListener('storage', (event) => {
  if (event.key !== STORAGE_KEY) return
  cache = read()
  listeners.forEach((listener) => listener(cache ?? null))
})
