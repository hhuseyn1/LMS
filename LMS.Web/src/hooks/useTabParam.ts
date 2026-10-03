import { useCallback } from 'react'
import { useSearchParams } from 'react-router-dom'

/** Keeps the active tab in the URL (`?tab=`) so it survives reloads and can be linked to. */
export function useTabParam<T extends string>(valid: readonly T[], fallback: T): [T, (tab: T) => void] {
  const [params, setParams] = useSearchParams()
  const raw = params.get('tab')
  const active = (valid as readonly string[]).includes(raw ?? '') ? (raw as T) : fallback

  const setActive = useCallback(
    (tab: T) => {
      setParams(
        (previous) => {
          const next = new URLSearchParams(previous)
          if (tab === fallback) next.delete('tab')
          else next.set('tab', tab)
          return next
        },
        { replace: true },
      )
    },
    [setParams, fallback],
  )

  return [active, setActive]
}
