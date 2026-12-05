import { RoleSwitch } from '@/features/auth/guards'
import { ExamsManagePage } from './ExamsManagePage'
import { StudentExamsPage } from './StudentExamsPage'

export default function ExamsPage() {
  return <RoleSwitch staff={<ExamsManagePage />} teacher={<ExamsManagePage />} student={<StudentExamsPage />} />
}
