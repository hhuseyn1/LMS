import { Badge, type Tone } from '@/components/ui/Badge'
import { AttendanceStatus } from '@/types/enums'
import { t } from '@/i18n'

export const ATTENDANCE_LABEL: Record<AttendanceStatus, string> = {
  [AttendanceStatus.Present]: t('Present'),
  [AttendanceStatus.Late]: t('Late'),
  [AttendanceStatus.Absent]: t('Absent'),
  [AttendanceStatus.QB]: 'QB',
}

export const ATTENDANCE_TONE: Record<AttendanceStatus, Tone> = {
  [AttendanceStatus.Present]: 'success',
  [AttendanceStatus.Late]: 'warning',
  [AttendanceStatus.Absent]: 'danger',
  [AttendanceStatus.QB]: 'neutral',
}

export function AttendanceBadge({ status }: { status: AttendanceStatus }) {
  return (
    <Badge tone={ATTENDANCE_TONE[status]} dot>
      {ATTENDANCE_LABEL[status]}
    </Badge>
  )
}

/** Marks run 1–12: 8+ is strong, 5–7 acceptable, below that needs work. */
export function MarkBadge({ mark }: { mark: number | null }) {
  if (mark === null) return <span className="text-ink-4">—</span>
  return <Badge tone={mark >= 8 ? 'success' : mark >= 5 ? 'warning' : 'danger'}>{mark}</Badge>
}
