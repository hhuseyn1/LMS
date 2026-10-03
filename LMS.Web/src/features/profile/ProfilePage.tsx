import { useEffect, useRef } from 'react'
import { FormProvider, useForm } from 'react-hook-form'
import { Camera, Trash2 } from 'lucide-react'
import { authApi } from '@/api/auth'
import { Avatar } from '@/components/ui/Avatar'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { useConfirm } from '@/components/ui/ConfirmProvider'
import { DescriptionList } from '@/components/ui/DescriptionList'
import { PageHeader } from '@/components/ui/PageHeader'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { Section } from '@/components/ui/Section'
import { useToast } from '@/components/ui/Toast'
import { ROLE_LABEL } from '@/app/navigation'
import { useProfile, useRole } from '@/features/auth/AuthProvider'
import { useAppMutation } from '@/hooks/useAppMutation'
import { LIMITS } from '@/lib/config'
import { formatBytes, fullName } from '@/lib/format'
import { Role } from '@/types/enums'
import type { UserProfile } from '@/types/models'
import { PersonFields, toPersonBody, type PersonValues } from '../people/personForms'
import { t } from '@/i18n'

const PHOTO_TYPES = ['image/jpeg', 'image/png', 'image/webp']

function toValues(profile: UserProfile): PersonValues {
  return {
    name: profile.name ?? '',
    surname: profile.surname ?? '',
    patronymic: profile.patronymic ?? '',
    phoneNumber: profile.phoneNumber,
  }
}

export default function ProfilePage() {
  const query = useProfile()

  return (
    <>
      <PageHeader title={t('Profile')} description={t('Your account details.')} />
      <QueryBoundary query={query}>
        {(profile) => (
          <div className="grid items-start gap-6 lg:grid-cols-[20rem_minmax(0,1fr)]">
            <PhotoSection profile={profile} />
            <DetailsSection profile={profile} />
          </div>
        )}
      </QueryBoundary>
    </>
  )
}

function PhotoSection({ profile }: { profile: UserProfile }) {
  const role = useRole()
  const toast = useToast()
  const confirm = useConfirm()
  const input = useRef<HTMLInputElement>(null)
  const name = fullName(profile)

  const upload = useAppMutation((file: File) => authApi.uploadPhoto(file), { success: t('Photo updated.'), invalidate: [['profile']] })
  const remove = useAppMutation(() => authApi.removePhoto(), { success: t('Photo removed.'), invalidate: [['profile']] })

  function pick(file: File | undefined) {
    if (input.current) input.current.value = ''
    if (!file) return
    if (!PHOTO_TYPES.includes(file.type)) {
      toast.error(new Error(t('Use a JPG, PNG or WebP image.')))
    } else if (file.size > LIMITS.maxPhotoBytes) {
      toast.error(new Error(t('The image is too large. The limit is {{value}}.', { value: formatBytes(LIMITS.maxPhotoBytes) })))
    } else {
      upload.mutate(file)
    }
  }

  return (
    <Section>
      <div className="flex flex-col items-center text-center">
        <Avatar name={name} src={profile.photoUrl} size="xl" />
        <h2 className="mt-4 text-base font-semibold text-ink">{name}</h2>
        <div className="mt-1.5 flex flex-wrap justify-center gap-1.5">
          <Badge tone="brand">{ROLE_LABEL[role]}</Badge>
          {profile.groupName && <Badge>{profile.groupName}</Badge>}
        </div>
        <div className="mt-5 flex flex-wrap justify-center gap-2">
          <input ref={input} type="file" accept=".jpg,.jpeg,.png,.webp" className="sr-only" aria-label={t('Choose profile photo')} onChange={(event) => pick(event.target.files?.[0])} />
          <Button size="sm" icon={<Camera className="size-3.5" />} loading={upload.isPending} onClick={() => input.current?.click()}>
            {profile.photoUrl ? t('Change photo') : t('Upload photo')}
          </Button>
          {profile.photoUrl && (
            <Button
              size="sm"
              variant="ghost"
              icon={<Trash2 className="size-3.5" />}
              loading={remove.isPending}
              onClick={async () => {
                const ok = await confirm({ title: t('Remove your photo?'), message: t('Your initials will be shown instead.'), confirmLabel: t('Remove photo') })
                if (ok) remove.mutate()
              }}
            >
              {t('Remove')}
            </Button>
          )}
        </div>
        <p className="mt-3 text-xs text-ink-3">{t('JPG, PNG or WebP, up to')} {formatBytes(LIMITS.maxPhotoBytes)}.</p>
      </div>
    </Section>
  )
}

function DetailsSection({ profile }: { profile: UserProfile }) {
  const role = useRole()
  // Teachers may change patronymic and phone; staff may change everything; students ask the office.
  const editable = role !== Role.Student
  const namesEditable = role === Role.Admin || role === Role.Manager
  const form = useForm<PersonValues>({ defaultValues: toValues(profile) })

  useEffect(() => {
    form.reset(toValues(profile))
  }, [profile, form])

  const save = useAppMutation(
    (values: PersonValues) => {
      const body = toPersonBody(values)
      return role === Role.Teacher ? authApi.updateTeacherProfile({ patronymic: body.patronymic, phoneNumber: body.phoneNumber }) : authApi.updateProfile(body)
    },
    { success: t('Profile updated.'), invalidate: [['profile']] },
  )

  if (!editable) {
    return (
      <Section title={t('Personal information')} description={t('Contact the office if any of this needs correcting.')}>
        <DescriptionList
          items={[
            { label: t('First name'), value: profile.name },
            { label: t('Last name'), value: profile.surname },
            { label: t('Patronymic'), value: profile.patronymic },
            { label: t('Phone'), value: profile.phoneNumber },
            { label: t('Email'), value: profile.email },
            { label: t('Group'), value: profile.groupName ?? t('Not assigned to a group') },
          ]}
        />
      </Section>
    )
  }

  return (
    <Section title={t('Personal information')}>
      <FormProvider {...form}>
        <form noValidate onSubmit={form.handleSubmit((values) => save.mutate(values))} className="space-y-5">
          <PersonFields nameRequired={namesEditable} lockNames={!namesEditable} />
          <DescriptionList columns={1} items={[{ label: t('Email'), value: profile.email }]} />
          {!namesEditable && <p className="text-xs text-ink-3">{t('Your name is managed by the office. You can update your patronymic and phone number.')}</p>}
          <div className="flex justify-end border-t border-line pt-4">
            <Button type="submit" variant="primary" disabled={!form.formState.isDirty} loading={save.isPending}>
              {t('Save changes')}
            </Button>
          </div>
        </form>
      </FormProvider>
    </Section>
  )
}
