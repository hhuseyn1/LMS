import { Badge } from '@/components/ui/Badge'
import type { Student } from '@/types/models'
import { t } from '@/i18n'

type StatusSource = Pick<Student, 'isFrozen' | 'isOnAcademicLeave' | 'graduatedAt'>

export function StudentStatusBadge({ student }: { student: StatusSource }) {
  if (student.isFrozen) return <Badge tone="danger" dot>{t('Frozen')}</Badge>
  if (student.isOnAcademicLeave) return <Badge tone="warning" dot>{t('On leave')}</Badge>
  if (student.graduatedAt) return <Badge tone="info" dot>{t('Graduated')}</Badge>
  return <Badge tone="success" dot>{t('Active')}</Badge>
}
