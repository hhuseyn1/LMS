import { useQuery } from '@tanstack/react-query'
import { marketplaceApi } from '@/api/marketplace'
import { PageHeader } from '@/components/ui/PageHeader'
import { Tabs } from '@/components/ui/Tabs'
import { useTabParam } from '@/hooks/useTabParam'
import { MarketOrderStatus } from '@/types/enums'
import { MarketItemsTab } from './MarketItemsTab'
import { MarketOrdersTab } from './MarketOrdersTab'
import { t } from '@/i18n'

const TABS = ['items', 'orders'] as const
type TabId = (typeof TABS)[number]

export default function ManageMarketplacePage() {
  const [tab, setTab] = useTabParam<TabId>(TABS, 'orders')
  const pending = useQuery({
    queryKey: ['marketplace', 'orders', 'pending-count'],
    queryFn: () => marketplaceApi.orders({ skip: 0, take: 1, status: MarketOrderStatus.Pending }),
  })

  return (
    <>
      <PageHeader title={t('Marketplace')} description={t('Manage the items students can buy with their coins, and handle their orders.')} />
      <Tabs
        label={t('Marketplace sections')}
        active={tab}
        onChange={(id) => setTab(id as TabId)}
        tabs={[
          { id: 'orders', label: t('Orders'), count: pending.data?.count || undefined },
          { id: 'items', label: t('Items') },
        ]}
      >
        {tab === 'items' ? <MarketItemsTab /> : <MarketOrdersTab />}
      </Tabs>
    </>
  )
}
