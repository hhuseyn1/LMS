import { useMemo, useState } from 'react'
import { GraduationCap } from 'lucide-react'
import { Avatar } from '@/components/ui/Avatar'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { EmptyState } from '@/components/ui/EmptyState'
import { SearchInput } from '@/components/ui/SearchInput'
import { Section } from '@/components/ui/Section'
import { Toolbar } from '@/components/ui/Toolbar'
import { fullName } from '@/lib/format'
import { formatDate } from '@/lib/dates'
import type { Group, Student } from '@/types/models'
import { StudentStatusBadge } from '@/features/students/status'
import { t } from '@/i18n'

export function StudentsTab({ group }: { group: Group }) {
  const [search, setSearch] = useState('')

  const rows = useMemo(() => {
    const term = search.trim().toLowerCase()
    return group.students
      .filter((student) => !term || `${fullName(student)} ${student.email ?? ''}`.toLowerCase().includes(term))
      .sort((a, b) => (a.surname ?? '').localeCompare(b.surname ?? ''))
  }, [group.students, search])

  const columns: Column<Student>[] = [
    {
      key: 'student',
      header: t('Student'),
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
    { key: 'status', header: t('Status'), cell: (student) => <StudentStatusBadge student={student} /> },
    { key: 'phone', header: t('Phone'), hideBelow: 'lg', cell: (student) => student.phoneNumber ?? <span className="text-ink-4">—</span> },
    { key: 'created', header: t('Joined'), hideBelow: 'lg', cell: (student) => formatDate(student.created) },
  ]

  return (
    <Section
      flush
      title={t('Students ({{length}} of {{maxStudent}})', { length: group.students.length, maxStudent: group.maxStudent })}
      description={t('Add or move students from the student’s own page.')}
    >
      {group.students.length > 0 && (
        <Toolbar>
          <SearchInput className="sm:w-72" value={search} onChange={setSearch} label={t('Search students in this group')} placeholder={t('Search this group')} />
        </Toolbar>
      )}
      <DataTable
        caption={t('Students in {{name}}', { name: group.name })}
        columns={columns}
        rows={rows}
        getKey={(student) => student.id}
        rowHref={(student) => `/students/${student.id}`}
        empty={
          <EmptyState
            icon={GraduationCap}
            title={search ? t('No students match your search') : t('No students in this group')}
            description={search ? undefined : t('Open a student and assign them to this group.')}
          />
        }
      />
    </Section>
  )
}
