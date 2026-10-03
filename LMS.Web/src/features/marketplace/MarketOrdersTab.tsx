import { useState } from 'react'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { Check, ShoppingBag, X } from 'lucide-react'
import { marketplaceApi } from '@/api/marketplace'
import { Button } from '@/components/ui/Button'
import { useConfirm } from '@/components/ui/ConfirmProvider'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorState } from '@/components/ui/ErrorState'
import { Pagination } from '@/components/ui/Pagination'
import { Section } from '@/components/ui/Section'
import { Select } from '@/components/ui/controls'
import { Toolbar } from '@/components/ui/Toolbar'
import { useAppMutation } from '@/hooks/useAppMutation'
import { useTableState } from '@/hooks/useTableState'
import { formatDate } from '@/lib/dates'
import { MarketOrderStatus } from '@/types/enums'
import type { MarketOrder } from '@/types/models'
import { OrderStatusBadge } from './OrderStatusBadge'
import { t } from '@/i18n'

export function MarketOrdersTab() {
  const confirm = useConfirm()
  const table = useTableState()
  const [status, setStatus] = useState(String(MarketOrderStatus.Pending))

  const query = useQuery({
    queryKey: ['marketplace', 'orders', 'list', table.params.skip, table.params.take, status],
    queryFn: () =>
      marketplaceApi.orders({
        skip: table.params.skip,
        take: table.params.take,
        status: status === '' ? undefined : (Number(status) as MarketOrderStatus),
      }),
    placeholderData: keepPreviousData,
  })

  const update = useAppMutation(
    ({ order, next }: { order: MarketOrder; next: MarketOrderStatus }) => marketplaceApi.setOrderStatus(order.id, next),
    {
      success: (_, { order, next }) =>
        next === MarketOrderStatus.Fulfilled
          ? t('Order for {{name}} marked as fulfilled.', { name: order.studentName })
          : t('Order cancelled and coins refunded to {{name}}.', { name: order.studentName }),
      invalidate: [['marketplace']],
    },
  )

  async function cancel(order: MarketOrder) {
    const ok = await confirm({
      title: t('Cancel this order?'),
      message: (
        <>
          <strong>{order.studentName}</strong> {t('will get {{price}} coins back for {{item}}.', { price: order.price, item: order.itemName })}
        </>
      ),
      confirmLabel: t('Cancel order'),
      cancelLabel: t('Keep order'),
      tone: 'danger',
    })
    if (ok) update.mutate({ order, next: MarketOrderStatus.Cancelled })
  }

  const columns: Column<MarketOrder>[] = [
    {
      key: 'student',
      header: t('Student'),
      cell: (order) => (
        <span className="block min-w-0">
          <span className="block truncate font-medium text-ink">{order.studentName}</span>
          {order.groupName && <span className="block truncate text-xs text-ink-3">{order.groupName}</span>}
        </span>
      ),
    },
    { key: 'item', header: t('Item'), cell: (order) => order.itemName },
    { key: 'price', header: t('Price'), align: 'right', cell: (order) => <span className="font-semibold tabular-nums">{order.price}</span> },
    { key: 'status', header: t('Status'), cell: (order) => <OrderStatusBadge status={order.status} /> },
    { key: 'created', header: t('Ordered'), cell: (order) => formatDate(order.created) },
    {
      key: 'actions',
      header: t('Actions'),
      srOnlyHeader: true,
      align: 'right',
      mobile: 'footer',
      cell: (order) =>
        order.status === MarketOrderStatus.Pending ? (
          <span className="inline-flex gap-2">
            <Button
              size="sm"
              variant="primary"
              icon={<Check className="size-3.5" />}
              loading={update.isPending && update.variables?.order.id === order.id && update.variables.next === MarketOrderStatus.Fulfilled}
              disabled={update.isPending}
              onClick={() => update.mutate({ order, next: MarketOrderStatus.Fulfilled })}
            >
              {t('Fulfil')}
            </Button>
            <Button size="sm" variant="danger-outline" icon={<X className="size-3.5" />} disabled={update.isPending} onClick={() => void cancel(order)}>
              {t('Cancel')}
            </Button>
          </span>
        ) : null,
    },
  ]

  return (
    <Section flush>
      <Toolbar>
        <div className="sm:w-48">
          <Select
            aria-label={t('Status')}
            value={status}
            onChange={(event) => {
              setStatus(event.target.value)
              table.resetPage()
            }}
          >
            <option value="">{t('All orders')}</option>
            <option value={MarketOrderStatus.Pending}>{t('Pending')}</option>
            <option value={MarketOrderStatus.Fulfilled}>{t('Fulfilled')}</option>
            <option value={MarketOrderStatus.Cancelled}>{t('Cancelled')}</option>
          </Select>
        </div>
      </Toolbar>
      {query.isError ? (
        <ErrorState error={query.error} onRetry={() => void query.refetch()} />
      ) : (
        <>
          <DataTable
            caption={t('Marketplace orders')}
            columns={columns}
            rows={query.data ? [...query.data.items] : []}
            getKey={(order) => order.id}
            loading={query.isPending}
            empty={<EmptyState icon={ShoppingBag} title={status === String(MarketOrderStatus.Pending) ? t('No pending orders') : t('No orders found')} description={t('Orders placed by students will appear here.')} />}
          />
          <Pagination page={table.page} pageSize={table.pageSize} total={query.data?.count ?? 0} onPageChange={table.setPage} onPageSizeChange={table.setPageSize} />
        </>
      )}
    </Section>
  )
}
