import { t } from '@/i18n'
import { Badge, type Tone } from '@/components/ui/Badge'

const TONES: Record<string, Tone> = {
  excellent: 'success',
  əla: 'success',
  good: 'brand',
  yaxşı: 'brand',
  average: 'warning',
  orta: 'warning',
  poor: 'danger',
  zəif: 'danger',
}

const LABELS: Record<string, () => string> = {
  excellent: () => t('Excellent'),
  good: () => t('Good'),
  average: () => t('Average'),
  poor: () => t('Poor'),
}

/** The server labels students by average grade: Excellent / Good / Average / Poor. */
export function GradeCategoryBadge({ category }: { category: string | null }) {
  if (!category) return null

  return <Badge tone={TONES[category.toLowerCase()] ?? 'neutral'}>{LABELS[category.toLowerCase()]?.() ?? category}</Badge>
}
