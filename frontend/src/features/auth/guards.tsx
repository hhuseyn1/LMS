import type { ReactNode } from 'react'
import { Navigate, useLocation } from 'react-router-dom'
import { Role } from '@/types/enums'
import { PageSkeleton } from '@/components/ui/Skeleton'
import { ErrorState } from '@/components/ui/ErrorState'
import { useAuth, useRole } from './AuthProvider'
import { ForbiddenPage } from '@/app/pages/ForbiddenPage'
import { t } from '@/i18n'

export const STAFF: Role[] = [Role.Admin, Role.Manager]

export function RequireAuth({ children }: { children: ReactNode }) {
  const { status, retry } = useAuth()
  const location = useLocation()

  if (status === 'loading') {
    return (
      <div className="mx-auto max-w-5xl p-8">
        <PageSkeleton />
      </div>
    )
  }
  if (status === 'error') {
    return (
      <div className="mx-auto max-w-md p-8">
        <ErrorState title={t('Could not restore your session')} error={new Error(t('The server could not be reached.'))} onRetry={retry} />
      </div>
    )
  }
  if (status === 'anonymous') {
    return <Navigate to="/login" replace state={{ from: location.pathname + location.search }} />
  }
  return <>{children}</>
}

export function RequireRole({ roles, children }: { roles: Role[]; children: ReactNode }) {
  const role = useRole()
  if (!roles.includes(role)) return <ForbiddenPage />
  return <>{children}</>
}

interface RoleSwitchProps {
  staff?: ReactNode
  teacher?: ReactNode
  student?: ReactNode
  /** Admin-only variant, falls back to `staff`. */
  admin?: ReactNode
}

/** Renders the variant of a screen that belongs to the signed-in role. */
export function RoleSwitch({ staff, teacher, student, admin }: RoleSwitchProps) {
  const role = useRole()
  let content: ReactNode
  if (role === Role.Admin) content = admin ?? staff
  else if (role === Role.Manager) content = staff
  else if (role === Role.Teacher) content = teacher
  else if (role === Role.Student) content = student
  return content ? <>{content}</> : <ForbiddenPage />
}
