import { useEffect, useState } from 'react'
import { useForm } from 'react-hook-form'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { Building2, Plus } from 'lucide-react'
import { facultiesApi } from '@/api/content'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { useConfirm } from '@/components/ui/ConfirmProvider'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { Dialog, DialogBody, DialogFooter, DialogForm } from '@/components/ui/Dialog'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorState } from '@/components/ui/ErrorState'
import { Field } from '@/components/ui/Field'
import { Input } from '@/components/ui/controls'
import { PageHeader } from '@/components/ui/PageHeader'
import { Pagination } from '@/components/ui/Pagination'
import { RowActions } from '@/components/ui/RowActions'
import { SearchInput } from '@/components/ui/SearchInput'
import { Section } from '@/components/ui/Section'
import { Toolbar } from '@/components/ui/Toolbar'
import { useAppMutation } from '@/hooks/useAppMutation'
import { useTableState } from '@/hooks/useTableState'
import { formatDate } from '@/lib/dates'
import { formatMoney } from '@/lib/format'
import type { Faculty } from '@/types/models'
import { t } from '@/i18n'
import { NumberInput } from '@/components/ui/NumberInput'
import { MAX_LENGTH, MAX_MONEY, numberRule, parseNumber, requiredText } from '@/lib/validation'

export default function FacultiesPage() {
  const confirm = useConfirm()
  const table = useTableState({ sort: { key: 'Name', desc: false } })
  const [editing, setEditing] = useState<Faculty | 'new' | null>(null)

  const query = useQuery({
    queryKey: ['faculties', 'page', table.params, table.debouncedSearch],
    queryFn: () => facultiesApi.page({ ...table.params, filterBy: 'Name', filterValue: table.debouncedSearch }),
    placeholderData: keepPreviousData,
  })

  const remove = useAppMutation((faculty: Faculty) => facultiesApi.remove(faculty.id), {
    success: t('Faculty deleted.'),
    invalidate: [['faculties']],
  })

  const columns: Column<Faculty>[] = [
    { key: 'name', header: t('Faculty'), sortKey: 'Name', cell: (faculty) => <span className="font-medium text-ink">{faculty.name}</span> },
    {
      key: 'price',
      header: t('Base price'),
      cell: (faculty) =>
        faculty.basePrice ? formatMoney(faculty.basePrice) : <Badge tone="warning" dot>{t('Not set')}</Badge>,
    },
    { key: 'groups', header: t('Groups'), sortKey: 'GroupCount', cell: (faculty) => faculty.groupCount },
    { key: 'created', header: t('Created'), sortKey: 'Created', hideBelow: 'lg', cell: (faculty) => formatDate(faculty.created) },
    {
      key: 'actions',
      header: t('Actions'),
      srOnlyHeader: true,
      align: 'right',
      mobile: 'footer',
      cell: (faculty) => (
        <RowActions
          subject={faculty.name}
          onEdit={() => setEditing(faculty)}
          deleting={remove.isPending && remove.variables?.id === faculty.id}
          onDelete={async () => {
            const ok = await confirm({
              title: t('Delete faculty?'),
              message: (
                <>
                  <strong>{faculty.name}</strong> {t('will be removed. This cannot be undone.')}
                </>
              ),
              confirmLabel: t('Delete faculty'),
              tone: 'danger',
            })
            if (ok) remove.mutate(faculty)
          }}
        />
      ),
    },
  ]

  return (
    <>
      <PageHeader
        title={t('Faculties')}
        description={t('Faculties group the academy’s classes and set the base course price used for payment schedules.')}
        actions={
          <Button variant="primary" icon={<Plus className="size-4" />} onClick={() => setEditing('new')}>
            {t('New faculty')}
          </Button>
        }
      />
      <Section flush>
        <Toolbar>
          <SearchInput className="sm:w-72" value={table.search} onChange={table.setSearch} label={t('Search faculties')} placeholder={t('Search faculties')} />
        </Toolbar>
        {query.isError ? (
          <ErrorState error={query.error} onRetry={() => void query.refetch()} />
        ) : (
          <>
            <DataTable
              caption={t('Faculties')}
              columns={columns}
              rows={query.data ? [...query.data.items] : []}
              getKey={(faculty) => faculty.id}
              loading={query.isPending}
              sort={table.sort}
              onSortChange={table.setSort}
              empty={<EmptyState icon={Building2} title={table.debouncedSearch ? t('No faculties match your search') : t('No faculties yet')} description={table.debouncedSearch ? undefined : t('Create a faculty before adding groups.')} />}
            />
            <Pagination page={table.page} pageSize={table.pageSize} total={query.data?.count ?? 0} onPageChange={table.setPage} onPageSizeChange={table.setPageSize} />
          </>
        )}
      </Section>
      <FacultyDialog target={editing} onClose={() => setEditing(null)} />
    </>
  )
}

interface FacultyValues {
  name: string
  basePrice: string
}

function FacultyDialog({ target, onClose }: { target: Faculty | 'new' | null; onClose: () => void }) {
  const faculty = target !== null && target !== 'new' ? target : null
  const { register, handleSubmit, reset, formState } = useForm<FacultyValues>({ defaultValues: { name: '', basePrice: '' } })

  useEffect(() => {
    if (target !== null) reset({ name: faculty?.name ?? '', basePrice: faculty?.basePrice ? String(faculty.basePrice) : '' })
  }, [target, faculty, reset])

  const save = useAppMutation(
    (values: FacultyValues) =>
      faculty
        ? facultiesApi.update(faculty.id, { name: values.name.trim(), basePrice: parseNumber(values.basePrice, 2) })
        : facultiesApi.create(values.name.trim()),
    { success: faculty ? t('Faculty updated.') : t('Faculty created.'), invalidate: [['faculties']], onSuccess: onClose },
  )

  return (
    <Dialog open={target !== null} onClose={onClose} dismissible={!save.isPending} title={faculty ? t('Edit faculty') : t('New faculty')} size="sm">
      <DialogForm onSubmit={handleSubmit((values) => save.mutate(values))}>
        <DialogBody className="space-y-4">
          <Field label={t('Name')} required error={formState.errors.name?.message}>
            <Input autoFocus autoComplete="off" maxLength={MAX_LENGTH.catalogName} {...register('name', { validate: requiredText(t('Enter a name.')) })} />
          </Field>
          {faculty ? (
            <Field label={t('Base price (AZN)')} hint={t('Used as the default course price when creating payment schedules.')} error={formState.errors.basePrice?.message}>
              <NumberInput decimals={2} placeholder={t('e.g. 4000')} {...register('basePrice', { validate: numberRule({ decimals: 2, min: 0.01, max: MAX_MONEY, rangeMessage: t('Enter a price from 0.01 to {{max}}.', { max: MAX_MONEY }) }) })} />
            </Field>
          ) : (
            <p className="text-[13px] text-ink-3">{t('Set the base price after creating the faculty.')}</p>
          )}
        </DialogBody>
        <DialogFooter>
          <Button onClick={onClose} disabled={save.isPending}>{t('Cancel')}</Button>
          <Button type="submit" variant="primary" loading={save.isPending}>{faculty ? t('Save changes') : t('Create faculty')}</Button>
        </DialogFooter>
      </DialogForm>
    </Dialog>
  )
}
