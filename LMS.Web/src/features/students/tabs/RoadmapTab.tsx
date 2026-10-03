import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Route, UserMinus } from 'lucide-react'
import { tracksApi } from '@/api/content'
import { Button } from '@/components/ui/Button'
import { useConfirm } from '@/components/ui/ConfirmProvider'
import { EmptyState } from '@/components/ui/EmptyState'
import { Field } from '@/components/ui/Field'
import { Select } from '@/components/ui/controls'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { Section } from '@/components/ui/Section'
import { ListSkeleton } from '@/components/ui/Skeleton'
import { useAppMutation } from '@/hooks/useAppMutation'
import type { Student } from '@/types/models'
import { EnrollmentList } from '../../roadmap/EnrollmentList'
import { t } from '@/i18n'

export function RoadmapTab({ student, isAdmin }: { student: Student; isAdmin: boolean }) {
  const [trackId, setTrackId] = useState('')
  const confirm = useConfirm()

  const enrollments = useQuery({ queryKey: ['students', 'tracks', student.id], queryFn: () => tracksApi.studentTracks(student.id) })
  const tracks = useQuery({ queryKey: ['tracks'], queryFn: tracksApi.list })

  const enrolledIds = new Set(enrollments.data?.map((enrollment) => enrollment.trackId))
  const available = (tracks.data ?? []).filter((track) => track.isActive && !enrolledIds.has(track.id))

  const enroll = useAppMutation(() => tracksApi.enroll(student.id, trackId), {
    success: t('Student enrolled in the track.'),
    invalidate: [['students', 'tracks', student.id]],
    onSuccess: () => setTrackId(''),
  })
  const unenroll = useAppMutation((id: string) => tracksApi.unenroll(student.id, id), {
    success: t('Student unenrolled from the track.'),
    invalidate: [['students', 'tracks', student.id]],
  })

  return (
    <div className="space-y-6">
      <Section title={t('Enroll in a track')} description={t('Tracks are ordered sequences of courses.')}>
        <form
          noValidate
          className="flex flex-col gap-3 sm:flex-row sm:items-end"
          onSubmit={(event) => {
            event.preventDefault()
            if (trackId) enroll.mutate()
          }}
        >
          <Field label={t('Track')} className="sm:w-80">
            <Select value={trackId} onChange={(event) => setTrackId(event.target.value)} disabled={available.length === 0}>
              <option value="">{available.length === 0 ? t('No tracks available') : t('Select a track')}</option>
              {available.map((track) => (
                <option key={track.id} value={track.id}>{track.name}</option>
              ))}
            </Select>
          </Field>
          <Button type="submit" variant="primary" disabled={!trackId} loading={enroll.isPending}>
            {t('Enroll')}
          </Button>
        </form>
      </Section>

      <QueryBoundary
        query={enrollments}
        loading={<ListSkeleton rows={3} />}
        isEmpty={(items) => items.length === 0}
        empty={
          <Section>
            <EmptyState icon={Route} title={t('Not enrolled in any track')} description={t('Choose a track above to give this student a learning path.')} />
          </Section>
        }
      >
        {(items) => (
          <EnrollmentList
            enrollments={items}
            actions={(enrollment) =>
              isAdmin && (
                <Button
                  size="sm"
                  variant="danger-outline"
                  icon={<UserMinus className="size-3.5" />}
                  loading={unenroll.isPending && unenroll.variables === enrollment.trackId}
                  onClick={async () => {
                    const ok = await confirm({
                      title: t('Unenroll from this track?'),
                      message: t('{{trackName}} and the student\'s progress in it will be removed.', { trackName: enrollment.trackName }),
                      confirmLabel: t('Unenroll'),
                      tone: 'danger',
                    })
                    if (ok) unenroll.mutate(enrollment.trackId)
                  }}
                >
                  {t('Unenroll')}
                </Button>
              )
            }
          />
        )}
      </QueryBoundary>
    </div>
  )
}
