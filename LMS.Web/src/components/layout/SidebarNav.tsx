import { NavLink } from 'react-router-dom'
import { navFor } from '@/app/navigation'
import { useRole } from '@/features/auth/AuthProvider'
import { cn } from '@/lib/cn'
import { t } from '@/i18n'

export function SidebarNav() {
  const groups = navFor(useRole())

  return (
    <nav aria-label={t('Main')} className="scrollbar-nav flex-1 overflow-y-auto px-4 py-2">
      {groups.map((group, index) => (
        <div key={group.label ?? index} className={cn(index > 0 && 'mt-6')}>
          {group.label && (
            <p className="mb-1.5 px-3 text-[11px] font-semibold tracking-[0.06em] text-nav-ink-muted uppercase">{group.label}</p>
          )}
          <ul className="space-y-1">
            {group.items.map((item) => (
              <li key={item.to}>
                <NavLink
                  to={item.to}
                  className={({ isActive }) =>
                    cn(
                      'group flex h-11 items-center gap-3 rounded-md px-3 text-sm transition-colors lg:h-10',
                      isActive ? 'bg-nav-raised font-semibold text-white' : 'font-medium text-nav-ink hover:bg-nav-raised/60 hover:text-white',
                    )
                  }
                >
                  {({ isActive }) => (
                    <>
                      <item.icon className={cn('size-4 shrink-0', isActive ? 'text-brand-300' : 'text-nav-ink-muted group-hover:text-nav-ink')} aria-hidden="true" />
                      <span className="truncate">{item.label}</span>
                    </>
                  )}
                </NavLink>
              </li>
            ))}
          </ul>
        </div>
      ))}
    </nav>
  )
}
