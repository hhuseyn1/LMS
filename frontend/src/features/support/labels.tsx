import { Badge, type Tone } from '@/components/ui/Badge'
import { SupportCategory, SupportTicketStatus } from '@/types/enums'

export const CATEGORY_LABEL: Record<SupportCategory, string> = {
  [SupportCategory.TechnicalError]: 'Technical error',
  [SupportCategory.AboutTeacher]: 'About a teacher',
  [SupportCategory.AboutLesson]: 'About a lesson',
  [SupportCategory.AboutCourse]: 'About a course',
  [SupportCategory.AboutAnotherStudent]: 'About another student',
  [SupportCategory.Other]: 'Other',
  [SupportCategory.TeacherTechnicalSupport]: 'Technical support',
}

export const STATUS_LABEL: Record<SupportTicketStatus, string> = {
  [SupportTicketStatus.Open]: 'Open',
  [SupportTicketStatus.InProgress]: 'In progress',
  [SupportTicketStatus.Resolved]: 'Resolved',
  [SupportTicketStatus.Closed]: 'Closed',
}

export const STATUS_TONE: Record<SupportTicketStatus, Tone> = {
  [SupportTicketStatus.Open]: 'danger',
  [SupportTicketStatus.InProgress]: 'warning',
  [SupportTicketStatus.Resolved]: 'success',
  [SupportTicketStatus.Closed]: 'neutral',
}

export const STATUS_ORDER = [
  SupportTicketStatus.Open,
  SupportTicketStatus.InProgress,
  SupportTicketStatus.Resolved,
  SupportTicketStatus.Closed,
] as const

export function TicketStatusBadge({ status }: { status: SupportTicketStatus }) {
  return (
    <Badge tone={STATUS_TONE[status]} dot>
      {STATUS_LABEL[status]}
    </Badge>
  )
}
