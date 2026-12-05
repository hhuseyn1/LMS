import { t } from '@/i18n'

export type AccountKind = 'teacher' | 'manager'

/** Whole sentences per account kind, so every language can phrase them naturally. */
export function accountLabels(kind: AccountKind) {
  if (kind === 'teacher') {
    return {
      column: t('Teacher'),
      newAction: t('New teacher'),
      createAction: t('Create teacher'),
      created: (name: string) => t('Teacher created: {{name}}.', { name }),
      updated: t('Teacher details updated.'),
      deleted: t('Teacher deleted.'),
      deleteAction: t('Delete teacher'),
      deleteTitle: t('Delete teacher?'),
      emptyNone: t('No teachers yet'),
      emptySearch: t('No teachers match your search'),
      emptyHint: t('Create the first teacher to get started.'),
    }
  }
  return {
    column: t('Manager'),
    newAction: t('New manager'),
    createAction: t('Create manager'),
    created: (name: string) => t('Manager created: {{name}}.', { name }),
    updated: t('Manager details updated.'),
    deleted: t('Manager deleted.'),
    deleteAction: t('Delete manager'),
    deleteTitle: t('Delete manager?'),
    emptyNone: t('No managers yet'),
    emptySearch: t('No managers match your search'),
    emptyHint: t('Create the first manager to get started.'),
  }
}
