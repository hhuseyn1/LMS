import { ChevronsUpDown, LogOut, UserRound } from 'lucide-react'
import { useNavigate } from 'react-router-dom'
import { ROLE_LABEL } from '@/app/navigation'
import { useAuth, useCurrentUser, useProfile } from '@/features/auth/AuthProvider'
import { Avatar } from '@/components/ui/Avatar'
import { Menu } from '@/components/ui/Menu'
import { shortName } from '@/lib/format'
import { t } from '@/i18n'

/** Account block at the bottom of the sidebar. */
export function UserMenu() {
  const user = useCurrentUser()
  const { logout } = useAuth()
  const profile = useProfile()
  const navigate = useNavigate()
  const name = shortName(profile.data) || user.name || t('Account')

  return (
    <Menu
      placement="top"
      align="start"
      className="block w-full"
      items={[
        { label: t('Profile'), icon: <UserRound className="size-4 text-ink-3" />, href: '/profile' },
        {
          label: t('Sign out'),
          icon: <LogOut className="size-4 text-ink-3" />,
          onSelect: () => {
            void logout().then(() => navigate('/login', { replace: true }))
          },
        },
      ]}
      trigger={(props) => (
        <button
          type="button"
          {...props}
          className="flex w-full items-center gap-3 rounded-[12px] bg-nav-raised px-3 py-2.5 text-left transition-colors hover:bg-nav-line"
        >
          <Avatar name={name} src={profile.data?.photoUrl} size="sm" />
          <span className="min-w-0 flex-1">
            <span className="block truncate text-sm font-semibold text-white">{name}</span>
            <span className="block truncate text-xs text-nav-ink-muted">{ROLE_LABEL[user.role]}</span>
          </span>
          <ChevronsUpDown className="size-4 shrink-0 text-nav-ink-muted" aria-hidden="true" />
        </button>
      )}
    />
  )
}
