import { useEffect, useRef } from 'react'

export type ExitReason = 'fullscreen' | 'hidden' | 'blur'

export function isFullscreen() {
  return Boolean(document.fullscreenElement)
}

export async function enterFullscreen() {
  if (isFullscreen()) return true
  try {
    await document.documentElement.requestFullscreen({ navigationUI: 'hide' })
    return true
  } catch {
    return false
  }
}

/**
 * Watches for the student leaving the quiz screen: leaving fullscreen, switching
 * tabs or windows (the page is hidden) and Alt+Tab or clicking another app (the
 * window loses focus). One physical exit fires several of these at once, so they
 * are folded into a single call.
 */
export function useExitGuard(armed: boolean, onExit: (reason: ExitReason) => void) {
  const onExitRef = useRef(onExit)
  onExitRef.current = onExit
  const lastExit = useRef(0)

  useEffect(() => {
    if (!armed) return

    const fire = (reason: ExitReason) => {
      const now = Date.now()
      if (now - lastExit.current < 1500) return
      lastExit.current = now
      onExitRef.current(reason)
    }

    const onFullscreen = () => {
      if (!isFullscreen()) fire('fullscreen')
    }
    const onVisibility = () => {
      if (document.visibilityState === 'hidden') fire('hidden')
    }
    const onBlur = () => fire('blur')

    document.addEventListener('fullscreenchange', onFullscreen)
    document.addEventListener('visibilitychange', onVisibility)
    window.addEventListener('blur', onBlur)
    return () => {
      document.removeEventListener('fullscreenchange', onFullscreen)
      document.removeEventListener('visibilitychange', onVisibility)
      window.removeEventListener('blur', onBlur)
    }
  }, [armed])
}
