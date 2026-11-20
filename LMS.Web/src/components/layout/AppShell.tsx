import { Suspense, useEffect, useRef } from 'react'
import { Outlet, useLocation } from 'react-router-dom'
import { Menu as MenuIcon, X } from 'lucide-react'
import { useState } from 'react'
import { Brand } from './Brand'
import { SidebarNav } from './SidebarNav'
import { PreferenceControls } from './PreferenceControls'
import { UserMenu } from './UserMenu'
import { IconButton } from '@/components/ui/Button'
import { Avatar } from '@/components/ui/Avatar'
import { PageSkeleton } from '@/components/ui/Skeleton'
import { useProfile } from '@/features/auth/AuthProvider'
import { shortName } from '@/lib/format'
import { t } from '@/i18n'

function SidebarContent({ showPreferences = false }: { showPreferences?: boolean }) {
  return (
    <>
      <div className="flex h-20 shrink-0 items-center px-6">
        <Brand tone="dark" />
      </div>
      <SidebarNav />
      <div className="shrink-0 space-y-2 p-4">
        {showPreferences && <PreferenceControls className="rounded-md bg-surface p-1.5" />}
        <UserMenu />
      </div>
    </>
  )
}

/** Navigation drawer for small screens, built on a native <dialog> for focus handling. */
function MobileDrawer({ open, onClose }: { open: boolean; onClose: () => void }) {
  const ref = useRef<HTMLDialogElement>(null)

  useEffect(() => {
    const dialog = ref.current
    if (!dialog || !open) return
    if (!dialog.open) dialog.showModal()
    document.documentElement.style.overflow = 'hidden'
    return () => {
      document.documentElement.style.overflow = ''
      if (dialog.open) dialog.close()
    }
  }, [open])

  return (
    <dialog
      ref={ref}
      aria-label={t('Navigation')}
      onClose={() => open && onClose()}
      onMouseDown={(event) => {
        if (event.target === event.currentTarget) event.currentTarget.close()
      }}
      className="m-0 h-dvh max-h-dvh w-[min(20rem,86vw)] bg-transparent backdrop:bg-black/50"
    >
      {open && (
        <div className="relative flex h-full animate-[slide-in_160ms_ease-out] flex-col bg-nav shadow-dialog">
          <IconButton label={t('Close navigation')} size="sm" onClick={() => ref.current?.close()} className="absolute top-5 right-3 text-nav-ink hover:bg-nav-raised hover:text-white">
            <X className="size-5" />
          </IconButton>
          <SidebarContent showPreferences />
        </div>
      )}
    </dialog>
  )
}

export function AppShell() {
  const [drawerOpen, setDrawerOpen] = useState(false)
  const location = useLocation()
  const profile = useProfile()
  const main = useRef<HTMLElement>(null)

  // Close the drawer and return to the top whenever the route changes.
  useEffect(() => {
    setDrawerOpen(false)
    window.scrollTo({ top: 0 })
    main.current?.focus({ preventScroll: true })
  }, [location.pathname])

  return (
    <div className="min-h-dvh lg:pl-64">
      <a
        href="#content"
        className="sr-only focus:not-sr-only focus:fixed focus:top-3 focus:left-3 focus:z-[70] focus:rounded-md focus:bg-surface focus:px-3 focus:py-2 focus:text-sm focus:shadow-pop"
      >
        {t('Skip to content')}
      </a>

      <aside className="fixed inset-y-0 left-0 z-30 hidden w-64 flex-col bg-nav lg:flex">
        <SidebarContent />
      </aside>

      <header className="sticky top-0 z-20 flex h-16 items-center justify-between bg-nav px-3 lg:hidden">
        <div className="flex items-center gap-1">
          <IconButton label={t('Open navigation')} onClick={() => setDrawerOpen(true)} className="text-nav-ink hover:bg-nav-raised hover:text-white">
            <MenuIcon className="size-5" />
          </IconButton>
          <Brand tone="dark" />
        </div>
        <Avatar name={shortName(profile.data)} src={profile.data?.photoUrl} size="sm" />
      </header>
      <MobileDrawer open={drawerOpen} onClose={() => setDrawerOpen(false)} />

      <div className="mx-auto hidden w-full max-w-7xl justify-end px-10 pt-6 lg:flex">
        <PreferenceControls />
      </div>

      <main id="content" ref={main} tabIndex={-1} className="outline-none">
        <div className="mx-auto w-full max-w-7xl px-4 py-6 sm:px-6 lg:px-10 lg:pt-4 lg:pb-12">
          <Suspense fallback={<PageSkeleton />}>
            <Outlet />
          </Suspense>
        </div>
      </main>
    </div>
  )
}
