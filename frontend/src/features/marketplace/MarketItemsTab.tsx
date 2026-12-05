import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Plus, Store } from 'lucide-react'
import { marketplaceApi } from '@/api/marketplace'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { useConfirm } from '@/components/ui/ConfirmProvider'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { EmptyState } from '@/components/ui/EmptyState'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { RowActions } from '@/components/ui/RowActions'
import { Section } from '@/components/ui/Section'
import { TableSkeleton } from '@/components/ui/Skeleton'
import { useAppMutation } from '@/hooks/useAppMutation'
import type { MarketItem } from '@/types/models'
import { ItemImage } from './ItemImage'
import { MarketItemDialog } from './MarketItemDialog'
import { t } from '@/i18n'

export function MarketItemsTab() {
  const confirm = useConfirm()
  const [editing, setEditing] = useState<MarketItem | 'new' | null>(null)
  const query = useQuery({ queryKey: ['marketplace', 'items'], queryFn: marketplaceApi.items })

  const remove = useAppMutation((item: MarketItem) => marketplaceApi.removeItem(item.id), {
    success: (_, item) => t('Item deleted: {{name}}.', { name: item.name }),
    invalidate: [['marketplace']],
  })

  const columns: Column<MarketItem>[] = [
    {
      key: 'name',
      header: t('Item'),
      cell: (item) => (
        <span className="flex items-center gap-3">
          <ItemImage src={item.imageUrl} className="size-10 shrink-0 rounded-md [&_svg]:size-5" />
          <span className="min-w-0 truncate font-medium text-ink">{item.name}</span>
        </span>
      ),
    },
    { key: 'price', header: t('Price'), align: 'right', cell: (item) => <span className="font-semibold tabular-nums">{item.price}</span> },
    { key: 'stock', header: t('Stock'), align: 'right', cell: (item) => (item.stock === null ? <span className="text-ink-3">{t('Unlimited')}</span> : <span className="tabular-nums">{item.stock}</span>) },
    { key: 'status', header: t('Status'), cell: (item) => (item.isActive ? <Badge tone="success" dot>{t('Active')}</Badge> : <Badge dot>{t('Hidden')}</Badge>) },
    {
      key: 'actions',
      header: t('Actions'),
      srOnlyHeader: true,
      align: 'right',
      mobile: 'footer',
      cell: (item) => (
        <RowActions
          subject={item.name ?? t('item')}
          onEdit={() => setEditing(item)}
          deleting={remove.isPending && remove.variables?.id === item.id}
          onDelete={async () => {
            const ok = await confirm({
              title: t('Delete item?'),
              message: (
                <>
                  <strong>{item.name}</strong> {t('will be removed from the shop. Items that already have orders can only be hidden.')}
                </>
              ),
              confirmLabel: t('Delete item'),
              tone: 'danger',
            })
            if (ok) remove.mutate(item)
          }}
        />
      ),
    },
  ]

  const add = (
    <Button variant="primary" icon={<Plus className="size-4" />} onClick={() => setEditing('new')}>
      {t('New item')}
    </Button>
  )

  return (
    <>
      <div className="mb-4 flex justify-end">{add}</div>
      <Section flush>
        <QueryBoundary query={query} loading={<TableSkeleton rows={4} columns={5} />}>
          {(items) => (
            <DataTable
              caption={t('Marketplace items')}
              columns={columns}
              rows={[...items]}
              getKey={(item) => item.id}
              empty={<EmptyState icon={Store} title={t('No items yet')} description={t('Add stickers, merch or other rewards students can buy.')} action={add} />}
            />
          )}
        </QueryBoundary>
      </Section>
      <MarketItemDialog target={editing} onClose={() => setEditing(null)} />
    </>
  )
}
