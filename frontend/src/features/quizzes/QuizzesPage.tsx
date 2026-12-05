import { RoleSwitch } from '@/features/auth/guards'
import { StudentQuizzesPage } from './StudentQuizzesPage'
import { TeacherQuizzesPage } from './TeacherQuizzesPage'

export default function QuizzesPage() {
  return <RoleSwitch teacher={<TeacherQuizzesPage />} student={<StudentQuizzesPage />} />
}
