import { useEffect } from 'react'
import { useForm } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { Trash2 } from 'lucide-react'
import { groupsApi } from '@/api/groups'
import { Button } from '@/components/ui/Button'
import { useConfirm } from '@/components/ui/ConfirmProvider'
import { Field } from '@/components/ui/Field'
import { Checkbox, Input, Select } from '@/components/ui/controls'
import { Section } from '@/components/ui/Section'
import { useAppMutation } from '@/hooks/useAppMutation'
import { LIMITS } from '@/lib/config'
import type { Group } from '@/types/models'
import { useCourses, useFaculties } from '../hooks'
import { t } from '@/i18n'
import { NumberInput } from '@/components/ui/NumberInput'
import { MAX_LENGTH, numberRule, parseNumber, requiredText } from '@/lib/validation'

interface Values {
  name: string
  isDefault: boolean
  maxStudent: string
  facultyId: string
  courseId: string
}

function toValues(group: Group): Values {
  return {
    name: group.name ?? '',
    isDefault: group.isDefault,
    maxStudent: String(group.maxStudent),
    facultyId: group.facultyId ?? '',
    courseId: group.courseId ?? '',
  }
}

export function GeneralTab({ group }: { group: Group }) {
  const navigate = useNavigate()
  const confirm = useConfirm()
  const faculties = useFaculties()
  const courses = useCourses()
  const { register, handleSubmit, reset, formState } = useForm<Values>({ defaultValues: toValues(group) })
  const { errors, dirtyFields } = formState

  // Re-sync the form once faculties/courses arrive so the saved selection shows.
  useEffect(() => {
    reset(toValues(group))
  }, [group, faculties.data, courses.data, reset])

  const save = useAppMutation(
    async (values: Values) => {
      if (values.name.trim() !== (group.name ?? '')) await groupsApi.rename(group.id, values.name.trim())
      await groupsApi.updateSettings(group.id, {
        isDefault: values.isDefault,
        maxStudent: parseNumber(values.maxStudent) as number,
        facultyId: values.facultyId || null,
        courseId: values.courseId || null,
      })
    },
    { success: t('Group updated.'), invalidate: [['groups']] },
  )

  const remove = useAppMutation(() => groupsApi.remove(group.id), {
    success: t('Group deleted.'),
    invalidate: [['groups']],
    onSuccess: () => navigate('/groups', { replace: true }),
  })

  const dirty = Object.keys(dirtyFields).length > 0

  return (
    <div className="grid gap-6 lg:grid-cols-[minmax(0,1fr)_20rem]">
      <Section title={t('Details and settings')}>
        <form noValidate onSubmit={handleSubmit((values) => save.mutate(values))} className="space-y-5">
          <Field label={t('Group name')} required error={errors.name?.message}>
            <Input maxLength={MAX_LENGTH.catalogName} {...register('name', { validate: requiredText(t('Enter a group name.')) })} />
          </Field>

          <div className="grid gap-4 sm:grid-cols-2">
            <Field label={t('Faculty')}>
              <Select {...register('facultyId')}>
                <option value="">{t('No faculty')}</option>
                {faculties.data?.map((faculty) => (
                  <option key={faculty.id} value={faculty.id}>
                    {faculty.name}
                  </option>
                ))}
              </Select>
            </Field>
            <Field label={t('Course')}>
              <Select {...register('courseId')}>
                <option value="">{t('No course')}</option>
                {courses.data?.map((course) => (
                  <option key={course.id} value={course.id}>
                    {course.name}
                  </option>
                ))}
              </Select>
            </Field>
            <Field label={t('Maximum students')} required error={errors.maxStudent?.message} hint={t('Between 1 and {{maxGroupCapacity}}.', { maxGroupCapacity: LIMITS.maxGroupCapacity })}>
              <NumberInput
                {...register('maxStudent', {
                  validate: numberRule({
                    required: true,
                    min: 1,
                    max: LIMITS.maxGroupCapacity,
                    rangeMessage: t('Use a whole number from 1 to {{maxGroupCapacity}}.', { maxGroupCapacity: LIMITS.maxGroupCapacity }),
                  }),
                })}
              />
            </Field>
          </div>

          <Checkbox
            label={t('Default group')}
            description={t('New students without a chosen group are placed here.')}
            {...register('isDefault')}
          />

          <div className="flex justify-end border-t border-line pt-4">
            <Button type="submit" variant="primary" disabled={!dirty} loading={save.isPending}>
              {t('Save changes')}
            </Button>
          </div>
        </form>
      </Section>

      <Section title={t('Delete group')} description={t('Only possible when the group has no lessons or academic history.')} className="self-start">
        <Button
          variant="danger-outline"
          icon={<Trash2 className="size-4" />}
          loading={remove.isPending}
          onClick={async () => {
            const ok = await confirm({
              title: t('Delete group?'),
              message: (
                <>
                  <strong>{group.name}</strong> {t('will be removed. This cannot be undone, and is rejected if the group has lessons or academic history.')}
                </>
              ),
              confirmLabel: t('Delete group'),
              tone: 'danger',
            })
            if (ok) remove.mutate()
          }}
        >
          {t('Delete group')}
        </Button>
      </Section>
    </div>
  )
}
