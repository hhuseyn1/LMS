import { useQuery } from '@tanstack/react-query'
import { Coins, PackageOpen, ShoppingBag } from 'lucide-react'
import { marketplaceApi } from '@/api/marketplace'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { useConfirm } from '@/components/ui/ConfirmProvider'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { EmptyState } from '@/components/ui/EmptyState'
import { PageHeader } from '@/components/ui/PageHeader'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { Section } from '@/components/ui/Section'
import { ListSkeleton } from '@/components/ui/Skeleton'
import { Tabs } from '@/components/ui/Tabs'
import { useAppMutation } from '@/hooks/useAppMutation'
import { useTabParam } from '@/hooks/useTabParam'
import { formatDate } from '@/lib/dates'
import { MarketOrderStatus } from '@/types/enums'
import type { MarketItem, MarketOrder } from '@/types/models'
import { ItemImage } from './ItemImage'
import { OrderStatusBadge } from './OrderStatusBadge'
import { t } from '@/i18n'

const TABS = ['shop', 'orders'] as const
type TabId = (typeof TABS)[number]

export default function StudentMarketplacePage() {
  const [tab, setTab] = useTabParam<TabId>(TABS, 'shop')
  const balance = useQuery({ queryKey: ['marketplace', 'balance'], queryFn: marketplaceApi.balance })
  const items = useQuery({ queryKey: ['marketplace', 'items'], queryFn: marketplaceApi.items })
  const orders = useQuery({ queryKey: ['marketplace', 'orders', 'my'], queryFn: marketplaceApi.myOrders })
  const confirm = useConfirm()

  const buy = useAppMutation((item: MarketItem) => marketplaceApi.purchase(item.id), {
    success: (_, item) => t('You bought {{name}}.', { name: item.name }),
    invalidate: [['marketplace']],
  })

  async function onBuy(item: MarketItem) {
    const ok = await confirm({
      title: t('Buy this item?'),
      message: (
        <>
          <strong>{item.name}</strong> {t('will cost {{price}} coins.', { price: item.price })}
        </>
      ),
      confirmLabel: t('Buy'),
    })
    if (ok) buy.mutate(item)
  }

  const available = balance.data?.balance ?? 0
  const pending = orders.data?.filter((order) => order.status === MarketOrderStatus.Pending).length

  const orderColumns: Column<MarketOrder>[] = [
    { key: 'item', header: t('Item'), cell: (order) => <span className="font-medium text-ink">{order.itemName}</span> },
    { key: 'price', header: t('Price'), align: 'right', cell: (order) => <span className="tabular-nums">{order.price}</span> },
    { key: 'status', header: t('Status'), cell: (order) => <OrderStatusBadge status={order.status} /> },
    { key: 'created', header: t('Ordered'), cell: (order) => formatDate(order.created) },
  ]

  return (
    <>
      <PageHeader
        title={t('Marketplace')}
        description={t('Spend the coins you earn from lessons, homework and exams.')}
        actions={
          <div className="flex items-center gap-2 rounded-lg border border-line bg-surface px-3.5 py-2">
            <Coins className="size-5 text-star" aria-hidden="true" />
            <div className="leading-tight">
              <p className="text-[11px] font-medium text-ink-3">{t('Your coins')}</p>
              <p className="text-lg font-semibold text-ink tabular-nums">{balance.data ? balance.data.balance : '…'}</p>
            </div>
          </div>
        }
      />
      <Tabs
        label={t('Marketplace sections')}
        active={tab}
        onChange={(id) => setTab(id as TabId)}
        tabs={[
          { id: 'shop', label: t('Shop') },
          { id: 'orders', label: t('My orders'), count: pending || undefined },
        ]}
      >
        {tab === 'shop' ? (
          <QueryBoundary
            query={items}
            loading={<ListSkeleton rows={4} />}
            isEmpty={(list) => list.length === 0}
            empty={<Section><EmptyState icon={PackageOpen} title={t('The shop is empty')} description={t('Check back soon for new items.')} /></Section>}
          >
            {(list) => (
              <ul className="grid gap-4 sm:grid-cols-2 xl:grid-cols-3 2xl:grid-cols-4">
                {list.map((item) => {
                  const soldOut = item.stock !== null && item.stock <= 0
                  const missing = item.price - available
                  const locked = soldOut || (balance.data !== undefined && missing > 0)
                  return (
                    <li key={item.id} className="flex flex-col overflow-hidden rounded-lg border border-line bg-surface">
                      <ItemImage src={item.imageUrl} className="aspect-[4/3]" />
                      <div className="flex flex-1 flex-col gap-3 p-4">
                        <div className="min-w-0 flex-1">
                          <h3 className="font-semibold text-ink">{item.name}</h3>
                          {item.description && <p className="mt-1 line-clamp-3 text-[13px] text-ink-3">{item.description}</p>}
                        </div>
                        <div className="flex items-center justify-between gap-2">
                          <span className="inline-flex items-center gap-1.5 text-base font-semibold text-ink tabular-nums">
                            <Coins className="size-4 text-star" aria-hidden="true" />
                            {item.price}
                          </span>
                          {soldOut ? (
                            <Badge tone="danger">{t('Sold out')}</Badge>
                          ) : item.stock !== null && item.stock <= 5 ? (
                            <Badge tone="warning">{t('{{count}} left', { count: item.stock })}</Badge>
                          ) : null}
                        </div>
                        <Button
                          variant="primary"
                          icon={<ShoppingBag className="size-4" />}
                          disabled={locked}
                          loading={buy.isPending && buy.variables?.id === item.id}
                          onClick={() => void onBuy(item)}
                        >
                          {soldOut ? t('Sold out') : missing > 0 && balance.data ? t('Need {{count}} more', { count: missing }) : t('Buy')}
                        </Button>
                      </div>
                    </li>
                  )
                })}
              </ul>
            )}
          </QueryBoundary>
        ) : (
          <Section flush>
            <QueryBoundary query={orders}>
              {(list) => (
                <DataTable
                  caption={t('My orders')}
                  columns={orderColumns}
                  rows={[...list]}
                  getKey={(order) => order.id}
                  empty={<EmptyState icon={ShoppingBag} title={t('No orders yet')} description={t('Items you buy will show up here.')} />}
                />
              )}
            </QueryBoundary>
          </Section>
        )}
      </Tabs>
    </>
  )
}
