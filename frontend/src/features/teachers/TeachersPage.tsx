import { Users } from 'lucide-react'
import { teachersApi } from '@/api/people'
import { PeopleListPage } from '../people/PeopleListPage'
import { t } from '@/i18n'

export default function TeachersPage() {
  return (
    <PeopleListPage
      title={t('Teachers')}
      description={t('Teaching staff and the groups they are assigned to.')}
      noun="teacher"
      icon={Users}
      queryKey="teachers"
      list={teachersApi.list}
      create={teachersApi.create}
      basePath="/teachers"
      searchFields={[
        { value: 'Name', label: t('Name') },
        { value: 'Email', label: t('Email') },
      ]}
    />
  )
}
