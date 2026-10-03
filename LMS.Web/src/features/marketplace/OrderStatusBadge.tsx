import { Badge } from '@/components/ui/Badge'
import { MarketOrderStatus } from '@/types/enums'
import { t } from '@/i18n'

export function OrderStatusBadge({ status }: { status: MarketOrderStatus }) {
  if (status === MarketOrderStatus.Fulfilled) return <Badge tone="success" dot>{t('Fulfilled')}</Badge>
  if (status === MarketOrderStatus.Cancelled) return <Badge tone="danger" dot>{t('Cancelled')}</Badge>
  return <Badge tone="warning" dot>{t('Pending')}</Badge>
}
