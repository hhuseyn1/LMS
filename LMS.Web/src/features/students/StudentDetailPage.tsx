import { useState } from 'react'
import { useParams } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { KeyRound, Snowflake, Sun } from 'lucide-react'
import { paymentsApi } from '@/api/payments'
import { studentsApi } from '@/api/people'
import { Avatar } from '@/components/ui/Avatar'
import { Button } from '@/components/ui/Button'
import { useConfirm } from '@/components/ui/ConfirmProvider'
import { PageHeader } from '@/components/ui/PageHeader'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { Tabs } from '@/components/ui/Tabs'
import { useRole } from '@/features/auth/AuthProvider'
import { useAppMutation } from '@/hooks/useAppMutation'
import { useTabParam } from '@/hooks/useTabParam'
import { fullName } from '@/lib/format'
import { Role } from '@/types/enums'
import { ResetPasswordDialog } from '../people/ResetPasswordDialog'
import { StudentStatusBadge } from './status'
import { AdministrationTab } from './tabs/AdministrationTab'
import { ExamsTab } from './tabs/ExamsTab'
import { GroupTab } from './tabs/GroupTab'
import { PaymentsTab } from './tabs/PaymentsTab'
import { ProfileTab } from './tabs/ProfileTab'
import { RoadmapTab } from './tabs/RoadmapTab'
import { t } from '@/i18n'

const TABS = ['profile', 'group', 'payments', 'exams', 'roadmap', 'administration'] as const
type TabId = (typeof TABS)[number]

export default function StudentDetailPage() {
  const { studentId = '' } = useParams()
  const role = useRole()
  const confirm = useConfirm()
  const [tab, setTab] = useTabParam<TabId>(TABS, 'profile')
  const [resetting, setResetting] = useState(false)

  const query = useQuery({ queryKey: ['students', 'detail', studentId], queryFn: () => studentsApi.get(studentId) })

  const freeze = useAppMutation(() => paymentsApi.freeze(studentId), {
    success: t('Account frozen.'),
    invalidate: [['students']],
  })
  const unfreeze = useAppMutation(() => paymentsApi.unfreeze(studentId), {
    success: t('Account unfrozen.'),
    invalidate: [['students']],
  })

  return (
    <QueryBoundary query={query}>
      {(student) => {
        const name = fullName(student)
        return (
          <>
            <PageHeader
              breadcrumbs={[{ label: t('Students'), to: '/students' }, { label: name }]}
              title={name}
              meta={<StudentStatusBadge student={student} />}
              description={student.email ?? undefined}
              actions={
                <>
                  <Button icon={<KeyRound className="size-4" />} onClick={() => setResetting(true)}>
                    {t('Reset password')}
                  </Button>
                  {student.isFrozen ? (
                    <Button icon={<Sun className="size-4" />} loading={unfreeze.isPending} onClick={() => unfreeze.mutate()}>
                      {t('Unfreeze')}
                    </Button>
                  ) : (
                    <Button
                      variant="danger-outline"
                      icon={<Snowflake className="size-4" />}
                      loading={freeze.isPending}
                      onClick={async () => {
                        const ok = await confirm({
                          title: t('Freeze this account?'),
                          message: t('The student will be blocked from signing in until the account is unfrozen. This is only allowed when an installment is overdue by 10 days or more.'),
                          confirmLabel: t('Freeze account'),
                          tone: 'danger',
                        })
                        if (ok) freeze.mutate()
                      }}
                    >
                      {t('Freeze')}
                    </Button>
                  )}
                </>
              }
            />

            <div className="mb-6 flex items-center gap-4">
              <Avatar name={name} src={student.photoUrl} size="lg" />
              <p className="text-[13px] text-ink-3">
                {student.groupName ? <>{t('Group')} <span className="font-medium text-ink-2">{student.groupName}</span></> : t('Not assigned to a group')}
              </p>
            </div>

            <Tabs
              label={t('Student sections')}
              active={tab}
              onChange={(id) => setTab(id as TabId)}
              tabs={[
                { id: 'profile', label: t('Profile') },
                { id: 'group', label: t('Group & leave') },
                { id: 'payments', label: t('Payments') },
                { id: 'exams', label: t('Exams') },
                { id: 'roadmap', label: t('Roadmap') },
                { id: 'administration', label: t('Notes & graduation') },
              ]}
            >
              {tab === 'profile' && <ProfileTab student={student} />}
              {tab === 'group' && <GroupTab student={student} />}
              {tab === 'payments' && <PaymentsTab student={student} isAdmin={role === Role.Admin} />}
              {tab === 'exams' && <ExamsTab student={student} isAdmin={role === Role.Admin} />}
              {tab === 'roadmap' && <RoadmapTab student={student} isAdmin={role === Role.Admin} />}
              {tab === 'administration' && <AdministrationTab student={student} />}
            </Tabs>

            <ResetPasswordDialog open={resetting} onClose={() => setResetting(false)} userId={student.id} userName={name} />
          </>
        )
      }}
    </QueryBoundary>
  )
}
