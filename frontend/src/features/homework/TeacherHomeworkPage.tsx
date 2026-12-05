import { useState } from 'react'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { BookCheck, Download, Plus } from 'lucide-react'
import { groupsApi } from '@/api/groups'
import { homeworkApi } from '@/api/homework'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { useConfirm } from '@/components/ui/ConfirmProvider'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorState } from '@/components/ui/ErrorState'
import { PageHeader } from '@/components/ui/PageHeader'
import { Pagination } from '@/components/ui/Pagination'
import { RowActions } from '@/components/ui/RowActions'
import { Section } from '@/components/ui/Section'
import { Select } from '@/components/ui/controls'
import { Toolbar } from '@/components/ui/Toolbar'
import { useAppMutation } from '@/hooks/useAppMutation'
import { useTableState } from '@/hooks/useTableState'
import { describeDeadline, formatDate } from '@/lib/dates'
import type { Homework } from '@/types/models'
import { HomeworkFormDialog } from './HomeworkFormDialog'
import { t } from '@/i18n'

export default function TeacherHomeworkPage() {
  const confirm = useConfirm()
  const table = useTableState({ pageSize: 20 })
  const [groupId, setGroupId] = useState('')
  const [status, setStatus] = useState('')
  const [editing, setEditing] = useState<Homework | 'new' | null>(null)

  const groups = useQuery({ queryKey: ['groups', 'teaching', 'all'], queryFn: () => groupsApi.teaching({ take: 30 }).then((page) => page.items) })
  const query = useQuery({
    queryKey: ['homework', 'teaching', table.params.skip, table.params.take, groupId, status],
    queryFn: () =>
      homeworkApi.teaching({
        skip: table.params.skip,
        take: table.params.take,
        groupId: groupId || undefined,
        activeOnly: status === '' ? undefined : status === 'active',
      }),
    placeholderData: keepPreviousData,
  })

  const download = useAppMutation((homework: Homework) => homeworkApi.downloadTask(homework.id, homework.fileName ?? homework.title))
  const remove = useAppMutation((homework: Homework) => homeworkApi.remove(homework.id), {
    success: t('Homework deleted.'),
    invalidate: [['homework']],
  })

  const columns: Column<Homework>[] = [
    { key: 'title', header: t('Homework'), cell: (homework) => homework.title },
    { key: 'group', header: t('Group'), cell: (homework) => homework.groupName },
    {
      key: 'deadline',
      header: t('Deadline'),
      cell: (homework) => (
        <span>
          {formatDate(homework.deadline)}
          <span className="block text-xs text-ink-3">{homework.isExpired ? t('Ended') : describeDeadline(homework.deadline).label}</span>
        </span>
      ),
    },
    { key: 'submitted', header: t('Submitted'), hideBelow: 'md', cell: (homework) => homework.totalSubmissions },
    { key: 'graded', header: t('Graded'), hideBelow: 'lg', cell: (homework) => homework.gradedSubmissions },
    {
      key: 'pending',
      header: t('To review'),
      cell: (homework) => (homework.pendingSubmissions > 0 ? <Badge tone="warning" dot>{homework.pendingSubmissions}</Badge> : <span className="text-ink-4">0</span>),
    },
    {
      key: 'actions',
      header: t('Actions'),
      srOnlyHeader: true,
      align: 'right',
      mobile: 'footer',
      cell: (homework) => (
        <span className="relative z-10 inline-flex items-center gap-1">
          <Button size="sm" icon={<Download className="size-3.5" />} loading={download.isPending && download.variables?.id === homework.id} onClick={() => download.mutate(homework)}>
            {t('Task')}
          </Button>
          <RowActions
            subject={homework.title}
            onEdit={() => setEditing(homework)}
            deleting={remove.isPending && remove.variables?.id === homework.id}
            onDelete={async () => {
              const ok = await confirm({
                title: t('Delete homework?'),
                message: (
                  <>
                    <strong>{homework.title}</strong> {t('and every student submission for it will be deleted. This cannot be undone.')}
                  </>
                ),
                confirmLabel: t('Delete homework'),
                tone: 'danger',
              })
              if (ok) remove.mutate(homework)
            }}
          />
        </span>
      ),
    },
  ]

  const filtered = Boolean(groupId || status)

  return (
    <>
      <PageHeader
        title={t('Homework')}
        description={t('Tasks you have set, and the work students have handed in.')}
        actions={
          <Button variant="primary" icon={<Plus className="size-4" />} onClick={() => setEditing('new')}>
            {t('New homework')}
          </Button>
        }
      />
      <Section flush>
        <Toolbar>
          <div className="sm:w-56">
            <Select aria-label={t('Group')} value={groupId} onChange={(event) => { setGroupId(event.target.value); table.resetPage() }}>
              <option value="">{t('All groups')}</option>
              {groups.data?.map((group) => (
                <option key={group.id} value={group.id}>{group.name}</option>
              ))}
            </Select>
          </div>
          <div className="sm:w-40">
            <Select aria-label={t('Status')} value={status} onChange={(event) => { setStatus(event.target.value); table.resetPage() }}>
              <option value="">{t('All')}</option>
              <option value="active">{t('Active')}</option>
              <option value="ended">{t('Ended')}</option>
            </Select>
          </div>
        </Toolbar>
        {query.isError ? (
          <ErrorState error={query.error} onRetry={() => void query.refetch()} />
        ) : (
          <>
            <DataTable
              caption={t('Homework')}
              columns={columns}
              rows={query.data ? [...query.data.items] : []}
              getKey={(homework) => homework.id}
              loading={query.isPending}
              rowHref={(homework) => `/homework/${homework.id}`}
              empty={
                <EmptyState
                  icon={BookCheck}
                  title={filtered ? t('No homework matches your filters') : t('No homework yet')}
                  description={filtered ? undefined : t('Create a task for one of your groups.')}
                  action={!filtered && <Button variant="primary" icon={<Plus className="size-4" />} onClick={() => setEditing('new')}>{t('New homework')}</Button>}
                />
              }
            />
            <Pagination page={table.page} pageSize={table.pageSize} total={query.data?.count ?? 0} onPageChange={table.setPage} onPageSizeChange={table.setPageSize} pageSizes={[10, 20, 30]} />
          </>
        )}
      </Section>
      <HomeworkFormDialog target={editing} onClose={() => setEditing(null)} />
    </>
  )
}
