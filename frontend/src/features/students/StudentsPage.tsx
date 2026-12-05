import { useState } from 'react'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { GraduationCap, Plus } from 'lucide-react'
import { facultiesApi } from '@/api/content'
import { studentsApi } from '@/api/people'
import { Button } from '@/components/ui/Button'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorState } from '@/components/ui/ErrorState'
import { PageHeader } from '@/components/ui/PageHeader'
import { Pagination } from '@/components/ui/Pagination'
import { SearchInput } from '@/components/ui/SearchInput'
import { Section } from '@/components/ui/Section'
import { Select } from '@/components/ui/controls'
import { Toolbar } from '@/components/ui/Toolbar'
import { Avatar } from '@/components/ui/Avatar'
import { useTableState } from '@/hooks/useTableState'
import { formatDate } from '@/lib/dates'
import { fullName } from '@/lib/format'
import type { Student } from '@/types/models'
import { CreateStudentDialog } from './CreateStudentDialog'
import { StudentStatusBadge } from './status'
import { t } from '@/i18n'

const SEARCH_FIELDS = [
  { value: 'Name', label: t('First name') },
  { value: 'Surname', label: t('Last name') },
  { value: 'Email', label: t('Email') },
]

export default function StudentsPage() {
  const table = useTableState({ sort: { key: 'Surname', desc: false } })
  const [field, setField] = useState('Name')
  const [facultyId, setFacultyId] = useState('')
  const [creating, setCreating] = useState(false)

  const faculties = useQuery({ queryKey: ['faculties', 'all'], queryFn: facultiesApi.all })
  const query = useQuery({
    queryKey: ['students', 'list', table.params, field, table.debouncedSearch, facultyId],
    queryFn: () =>
      studentsApi.list({
        ...table.params,
        filterBy: field,
        filterValue: table.debouncedSearch,
        facultyId: facultyId || undefined,
      }),
    placeholderData: keepPreviousData,
  })

  const columns: Column<Student>[] = [
    {
      key: 'student',
      header: t('Student'),
      sortKey: 'Surname',
      cell: (student) => (
        <span className="flex items-center gap-3">
          <Avatar name={fullName(student)} src={student.photoUrl} size="sm" />
          <span className="min-w-0">
            <span className="block truncate">{fullName(student)}</span>
            <span className="block truncate text-xs font-normal text-ink-3">{student.email}</span>
          </span>
        </span>
      ),
    },
    { key: 'group', header: t('Group'), cell: (student) => student.groupName ?? <span className="text-ink-4">{t('Not assigned')}</span> },
    { key: 'status', header: t('Status'), cell: (student) => <StudentStatusBadge student={student} /> },
    { key: 'phone', header: t('Phone'), hideBelow: 'lg', cell: (student) => student.phoneNumber ?? <span className="text-ink-4">—</span> },
    { key: 'created', header: t('Joined'), sortKey: 'Created', hideBelow: 'lg', cell: (student) => formatDate(student.created) },
  ]

  const filtered = Boolean(table.debouncedSearch || facultyId)

  return (
    <>
      <PageHeader
        title={t('Students')}
        description={t('Everyone enrolled across all groups.')}
        actions={
          <Button variant="primary" icon={<Plus className="size-4" />} onClick={() => setCreating(true)}>
            {t('New student')}
          </Button>
        }
      />

      <Section flush>
        <Toolbar>
          <SearchInput
            className="sm:w-72"
            value={table.search}
            onChange={table.setSearch}
            label={t('Search students')}
            placeholder={t('Search by {{value}}', { value: SEARCH_FIELDS.find((f) => f.value === field)?.label.toLowerCase() })}
          />
          <div className="sm:w-36">
            <Select aria-label={t('Search in')} value={field} onChange={(event) => setField(event.target.value)}>
              {SEARCH_FIELDS.map((option) => (
                <option key={option.value} value={option.value}>
                  {option.label}
                </option>
              ))}
            </Select>
          </div>
          <div className="sm:w-52">
            <Select
              aria-label={t('Faculty')}
              value={facultyId}
              onChange={(event) => {
                setFacultyId(event.target.value)
                table.resetPage()
              }}
            >
              <option value="">{t('All faculties')}</option>
              {faculties.data?.map((faculty) => (
                <option key={faculty.id} value={faculty.id}>
                  {faculty.name}
                </option>
              ))}
            </Select>
          </div>
        </Toolbar>

        {query.isError ? (
          <ErrorState error={query.error} onRetry={() => void query.refetch()} />
        ) : (
          <>
            <DataTable
              caption={t('Students')}
              columns={columns}
              rows={query.data ? [...query.data.items] : []}
              getKey={(student) => student.id}
              loading={query.isPending}
              rowHref={(student) => `/students/${student.id}`}
              sort={table.sort}
              onSortChange={table.setSort}
              empty={
                <EmptyState
                  icon={GraduationCap}
                  title={filtered ? t('No students match your filters') : t('No students yet')}
                  description={filtered ? t('Try a different search term or clear the faculty filter.') : t('Create the first student to get started.')}
                  action={
                    !filtered && (
                      <Button variant="primary" icon={<Plus className="size-4" />} onClick={() => setCreating(true)}>
                        {t('New student')}
                      </Button>
                    )
                  }
                />
              }
            />
            <Pagination
              page={table.page}
              pageSize={table.pageSize}
              total={query.data?.count ?? 0}
              onPageChange={table.setPage}
              onPageSizeChange={table.setPageSize}
            />
          </>
        )}
      </Section>

      <CreateStudentDialog open={creating} onClose={() => setCreating(false)} />
    </>
  )
}
