import { Pencil, Trash2 } from 'lucide-react'
import { IconButton } from './Button'
import { t } from '@/i18n'

interface RowActionsProps {
  /** Name of the row's subject, used in accessible labels. */
  subject: string
  onEdit?: () => void
  onDelete?: () => void
  deleting?: boolean
}

export function RowActions({ subject, onEdit, onDelete, deleting }: RowActionsProps) {
  return (
    <span className="inline-flex gap-1">
      {onEdit && (
        <IconButton label={t('Edit {{subject}}', { subject })} size="sm" variant="secondary" onClick={onEdit}>
          <Pencil className="size-4" />
        </IconButton>
      )}
      {onDelete && (
        <IconButton label={t('Delete {{subject}}', { subject })} size="sm" variant="danger-outline" onClick={onDelete} disabled={deleting} aria-busy={deleting}>
          <Trash2 className="size-4" />
        </IconButton>
      )}
    </span>
  )
}
