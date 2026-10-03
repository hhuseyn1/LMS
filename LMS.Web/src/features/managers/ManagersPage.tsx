import { UserCog } from 'lucide-react'
import { managersApi } from '@/api/people'
import { PeopleListPage } from '../people/PeopleListPage'
import { t } from '@/i18n'

export default function ManagersPage() {
  return (
    <PeopleListPage
      title={t('Managers')}
      description={t('Staff who run the academy day to day.')}
      noun="manager"
      icon={UserCog}
      queryKey="managers"
      list={managersApi.list}
      create={managersApi.create}
      basePath="/managers"
      searchFields={[
        { value: 'Name', label: t('First name') },
        { value: 'Surname', label: t('Last name') },
        { value: 'Email', label: t('Email') },
      ]}
    />
  )
}
