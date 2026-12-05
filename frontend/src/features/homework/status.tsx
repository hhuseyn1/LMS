import { Badge } from '@/components/ui/Badge'
import { SubmissionStatus } from '@/types/enums'
import { t } from '@/i18n'

export function SubmissionStatusBadge({ status }: { status: SubmissionStatus }) {
  switch (status) {
    case SubmissionStatus.Graded:
      return <Badge tone="success" dot>{t('Graded')}</Badge>
    case SubmissionStatus.Rejected:
      return <Badge tone="danger" dot>{t('Rejected')}</Badge>
    default:
      return <Badge tone="warning" dot>{t('Pending review')}</Badge>
  }
}
