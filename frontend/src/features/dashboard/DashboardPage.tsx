import { RoleSwitch } from '@/features/auth/guards'
import StaffDashboardPage from './StaffDashboardPage'
import StudentDashboardPage from './StudentDashboardPage'
import TeacherDashboardPage from './TeacherDashboardPage'

export default function DashboardPage() {
  return <RoleSwitch staff={<StaffDashboardPage />} teacher={<TeacherDashboardPage />} student={<StudentDashboardPage />} />
}
