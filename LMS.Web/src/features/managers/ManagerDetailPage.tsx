import { t } from '@/i18n'
import { managersApi } from '@/api/people'
import { AccountDetailPage } from '../people/AccountDetailPage'

export default function ManagerDetailPage() {
  return (
    <AccountDetailPage
      noun="manager"
      listTitle={t('Managers')}
      listPath="/managers"
      queryKey="managers"
      get={managersApi.get}
      update={managersApi.update}
      remove={managersApi.remove}
    />
  )
}
