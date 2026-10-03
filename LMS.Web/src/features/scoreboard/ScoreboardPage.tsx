import { useMemo, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { ArrowDownWideNarrow, ArrowUpNarrowWide, Trophy } from 'lucide-react'
import { groupsApi } from '@/api/groups'
import { studentsApi } from '@/api/people'
import { Button } from '@/components/ui/Button'
import { EmptyState } from '@/components/ui/EmptyState'
import { Field } from '@/components/ui/Field'
import { Select } from '@/components/ui/controls'
import { PageHeader } from '@/components/ui/PageHeader'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { SearchInput } from '@/components/ui/SearchInput'
import { SearchSelect } from '@/components/ui/SearchSelect'
import { SegmentedControl } from '@/components/ui/SegmentedControl'
import { Section } from '@/components/ui/Section'
import { TableSkeleton } from '@/components/ui/Skeleton'
import { useFaculties } from '../groups/hooks'
import { RankingTable } from './RankingTable'
import { t } from '@/i18n'

type Mode = 'faculty' | 'group'

export default function ScoreboardPage() {
  const [mode, setMode] = useState<Mode>('faculty')
  const [facultyId, setFacultyId] = useState('')
  const [groupId, setGroupId] = useState('')
  const [search, setSearch] = useState('')
  const [descending, setDescending] = useState(true)
  const faculties = useFaculties()

  const subjectId = mode === 'faculty' ? facultyId : groupId
  const query = useQuery({
    queryKey: ['scoreboard', mode, subjectId],
    queryFn: () => (mode === 'faculty' ? studentsApi.facultyRanking(subjectId) : studentsApi.groupRanking(subjectId)),
    enabled: Boolean(subjectId),
  })

  const rows = useMemo(() => {
    const term = search.trim().toLowerCase()
    return (query.data ?? [])
      .filter((entry) => !term || `${entry.fullName} ${entry.patronymic ?? ''}`.toLowerCase().includes(term))
      .sort((a, b) => (descending ? b.totalPoints - a.totalPoints : a.totalPoints - b.totalPoints))
  }, [query.data, search, descending])

  return (
    <>
      <PageHeader title={t('Scoreboard')} description={t('Students ranked by the points they earn from lessons and exams.')} />
      <Section flush>
        <div className="flex flex-col gap-3 border-b border-line px-4 py-3 sm:flex-row sm:flex-wrap sm:items-end">
          <SegmentedControl
            label={t('Rank by')}
            value={mode}
            onChange={(value) => {
              setMode(value)
              setSearch('')
            }}
            options={[
              { value: 'faculty', label: t('Faculty') },
              { value: 'group', label: t('Group') },
            ]}
          />
          <div className="sm:w-72">
            {mode === 'faculty' ? (
              <Field label={t('Faculty')} hideLabel>
                <Select value={facultyId} onChange={(event) => setFacultyId(event.target.value)}>
                  <option value="">{t('Select a faculty')}</option>
                  {faculties.data?.map((faculty) => (
                    <option key={faculty.id} value={faculty.id}>{faculty.name}</option>
                  ))}
                </Select>
              </Field>
            ) : (
              <SearchSelect
                value={groupId}
                onChange={setGroupId}
                queryKey="groups:scoreboard"
                searchLabel={t('Groups')}
                placeholder={t('Select a group')}
                search={(term) => groupsApi.list({ take: 30, filterBy: 'Name', filterValue: term }).then((page) => page.items)}
                getId={(group) => group.id}
                getLabel={(group) => group.name ?? t('Unnamed group')}
              />
            )}
          </div>
          {subjectId && (
            <>
              <SearchInput className="sm:w-64" value={search} onChange={setSearch} label={t('Search by name')} placeholder={t('Search by name')} />
              <Button
                icon={descending ? <ArrowDownWideNarrow className="size-4" /> : <ArrowUpNarrowWide className="size-4" />}
                onClick={() => setDescending((value) => !value)}
              >
                {descending ? t('Highest first') : t('Lowest first')}
              </Button>
            </>
          )}
        </div>

        {!subjectId ? (
          <EmptyState icon={Trophy} title={t('Choose a {{mode}} to see its ranking', { mode })} />
        ) : (
          <QueryBoundary
            query={query}
            loading={<TableSkeleton rows={6} columns={4} />}
            isEmpty={(data) => data.length === 0}
            empty={<EmptyState icon={Trophy} title={t('No ranking data yet')} description={t('Points appear once students are graded.')} />}
          >
            {() => <RankingTable rows={rows} caption={t('{{mode}} ranking', { mode })} />}
          </QueryBoundary>
        )}
      </Section>
    </>
  )
}
