import { useEffect, useState } from 'react'
import { useForm } from 'react-hook-form'
import { DoorOpen, Plus } from 'lucide-react'
import { roomsApi } from '@/api/groups'
import { Button } from '@/components/ui/Button'
import { useConfirm } from '@/components/ui/ConfirmProvider'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { Dialog, DialogBody, DialogFooter, DialogForm } from '@/components/ui/Dialog'
import { EmptyState } from '@/components/ui/EmptyState'
import { Field } from '@/components/ui/Field'
import { Checkbox, Input } from '@/components/ui/controls'
import { PageHeader } from '@/components/ui/PageHeader'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { RowActions } from '@/components/ui/RowActions'
import { Section } from '@/components/ui/Section'
import { TableSkeleton } from '@/components/ui/Skeleton'
import { useAppMutation } from '@/hooks/useAppMutation'
import type { Room } from '@/types/models'
import { useRooms } from '../groups/hooks'
import { Badge } from '@/components/ui/Badge'
import { t } from '@/i18n'
import { MAX_LENGTH } from '@/lib/validation'

export default function RoomsPage() {
  const confirm = useConfirm()
  const [editing, setEditing] = useState<Room | 'new' | null>(null)
  const query = useRooms()

  const toggle = useAppMutation((room: Room) => roomsApi.update(room.id, { isAvailable: !room.isAvailable }), {
    success: (_, room) => t('{{name}} is now {{value}}.', { name: room.name, value: room.isAvailable ? 'unavailable' : 'available' }),
    invalidate: [['rooms']],
  })
  const remove = useAppMutation((room: Room) => roomsApi.remove(room.id), {
    success: (_, room) => t('Room deleted: {{name}}.', { name: room.name }),
    invalidate: [['rooms']],
  })

  const columns: Column<Room>[] = [
    { key: 'name', header: t('Room'), cell: (room) => <span className="font-medium text-ink">{room.name}</span> },
    {
      key: 'available',
      header: t('Availability'),
      cell: (room) => (
        <span className="flex items-center gap-3">
          <button
            type="button"
            role="switch"
            aria-checked={room.isAvailable}
            aria-label={t('{{name}} is {{value}}', { name: room.name, value: room.isAvailable ? 'available' : 'unavailable' })}
            disabled={toggle.isPending && toggle.variables?.id === room.id}
            onClick={() => toggle.mutate(room)}
            className={`relative h-6 w-10 shrink-0 rounded-full transition-colors disabled:opacity-60 ${room.isAvailable ? 'bg-brand-600' : 'bg-line-strong'}`}
          >
            <span className={`absolute top-0.5 left-0.5 size-5 rounded-full bg-white shadow-sm transition-transform ${room.isAvailable ? 'translate-x-4' : ''}`} />
          </button>
          {room.isAvailable ? <Badge tone="success" dot>{t('Available')}</Badge> : <Badge dot>{t('Unavailable')}</Badge>}
        </span>
      ),
    },
    {
      key: 'actions',
      header: t('Actions'),
      srOnlyHeader: true,
      align: 'right',
      mobile: 'footer',
      cell: (room) => (
        <RowActions
          subject={room.name ?? t('room')}
          onEdit={() => setEditing(room)}
          deleting={remove.isPending && remove.variables?.id === room.id}
          onDelete={async () => {
            const ok = await confirm({
              title: t('Delete room?'),
              message: (
                <>
                  <strong>{room.name}</strong> {t('will be removed. This cannot be undone.')}
                </>
              ),
              confirmLabel: t('Delete room'),
              tone: 'danger',
            })
            if (ok) remove.mutate(room)
          }}
        />
      ),
    },
  ]

  return (
    <>
      <PageHeader
        title={t('Rooms')}
        description={t('Rooms lessons can be scheduled in. Unavailable rooms can’t be picked for new lessons.')}
        actions={
          <Button variant="primary" icon={<Plus className="size-4" />} onClick={() => setEditing('new')}>
            {t('New room')}
          </Button>
        }
      />
      <Section flush>
        <QueryBoundary query={query} loading={<TableSkeleton rows={4} columns={3} />}>
          {(rooms) => (
            <DataTable
              caption={t('Rooms')}
              columns={columns}
              rows={[...rooms]}
              getKey={(room) => String(room.id)}
              empty={<EmptyState icon={DoorOpen} title={t('No rooms yet')} description={t('Add a room before scheduling lessons.')} action={<Button variant="primary" icon={<Plus className="size-4" />} onClick={() => setEditing('new')}>{t('New room')}</Button>} />}
            />
          )}
        </QueryBoundary>
      </Section>
      <RoomDialog target={editing} onClose={() => setEditing(null)} />
    </>
  )
}

function RoomDialog({ target, onClose }: { target: Room | 'new' | null; onClose: () => void }) {
  const room = target !== null && target !== 'new' ? target : null
  const { register, handleSubmit, reset, formState } = useForm<{ name: string; isAvailable: boolean }>({ defaultValues: { name: '', isAvailable: true } })

  useEffect(() => {
    if (target !== null) reset({ name: room?.name ?? '', isAvailable: room?.isAvailable ?? true })
  }, [target, room, reset])

  const save = useAppMutation(
    (values: { name: string; isAvailable: boolean }) =>
      room ? roomsApi.update(room.id, { name: values.name.trim(), isAvailable: values.isAvailable }) : roomsApi.create({ name: values.name.trim(), isAvailable: values.isAvailable }),
    { success: room ? t('Room updated.') : t('Room created.'), invalidate: [['rooms']], onSuccess: onClose },
  )

  return (
    <Dialog open={target !== null} onClose={onClose} dismissible={!save.isPending} title={room ? t('Edit room') : t('New room')} size="sm">
      <DialogForm onSubmit={handleSubmit((values) => save.mutate(values))}>
        <DialogBody className="space-y-4">
          <Field label={t('Name')} required error={formState.errors.name?.message}>
            <Input autoFocus autoComplete="off" maxLength={MAX_LENGTH.roomName} {...register('name', { validate: (value) => value.trim().length > 0 || t('Enter a room name.') })} />
          </Field>
          <Checkbox label={t('Available')} description={t('Unavailable rooms can’t be chosen for lessons.')} {...register('isAvailable')} />
        </DialogBody>
        <DialogFooter>
          <Button onClick={onClose} disabled={save.isPending}>{t('Cancel')}</Button>
          <Button type="submit" variant="primary" loading={save.isPending}>{room ? t('Save changes') : t('Create room')}</Button>
        </DialogFooter>
      </DialogForm>
    </Dialog>
  )
}
