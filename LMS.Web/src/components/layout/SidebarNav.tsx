import { NavLink } from 'react-router-dom'
import { navFor } from '@/app/navigation'
import { useRole } from '@/features/auth/AuthProvider'
import { cn } from '@/lib/cn'
import { t } from '@/i18n'

export function SidebarNav() {
  const groups = navFor(useRole())

  return (
    <nav aria-label={t('Main')} className="flex-1 overflow-y-auto px-3 py-2 scrollbar-thin">
      {groups.map((group, index) => (
        <div key={group.label ?? index} className={cn(index > 0 && 'mt-5')}>
          {group.label && (
            <p className="mb-1 px-2.5 text-[11px] font-semibold tracking-wider text-ink-3 uppercase">{group.label}</p>
          )}
          <ul className="space-y-0.5">
            {group.items.map((item) => (
              <li key={item.to}>
                <NavLink
                  to={item.to}
                  className={({ isActive }) =>
                    cn(
                      'group flex items-center gap-2.5 rounded-md px-2.5 py-2 text-[13px] font-medium transition-colors lg:py-1.5',
                      isActive ? 'bg-brand-600 text-white' : 'text-ink-2 hover:bg-sunken hover:text-ink',
                    )
                  }
                >
                  {({ isActive }) => (
                    <>
                      <item.icon className={cn('size-4 shrink-0', isActive ? 'text-white' : 'text-ink-3 group-hover:text-ink-2')} aria-hidden="true" />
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
