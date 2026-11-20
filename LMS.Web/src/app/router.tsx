import { createBrowserRouter, Navigate, type RouteObject } from 'react-router-dom'
import { AppShell } from '@/components/layout/AppShell'
import { RequireAuth, RequireRole, RoleSwitch, STAFF } from '@/features/auth/guards'
import LoginPage from '@/features/auth/pages/LoginPage'
import { Role } from '@/types/enums'
import { page } from './lazy'
import { LegacyRedirect } from './legacyRedirects'
import NotFoundPage from './pages/NotFoundPage'

const admin = [Role.Admin]
const teacherAndStaff = [...STAFF, Role.Teacher]

const routes: RouteObject[] = [
  { path: '/login', element: <LoginPage /> },
  {
    path: '/',
    element: (
      <RequireAuth>
        <AppShell />
      </RequireAuth>
    ),
    children: [
      { index: true, element: <Navigate to="/dashboard" replace /> },
      { path: 'dashboard', element: page(() => import('@/features/dashboard/DashboardPage')) },
      {
        path: 'calendar',
        element: (
          <RoleSwitch
            staff={page(() => import('@/features/schedule/StaffCalendarPage'))}
            teacher={page(() => import('@/features/schedule/TeacherCalendarPage'))}
            student={page(() => import('@/features/schedule/StudentCalendarPage'))}
          />
        ),
      },
      {
        path: 'attendance',
        element: (
          <RoleSwitch
            teacher={page(() => import('@/features/attendance/TeacherAttendancePage'))}
            student={page(() => import('@/features/attendance/StudentAttendancePage'))}
          />
        ),
      },
      {
        path: 'groups',
        element: (
          <RoleSwitch
            staff={page(() => import('@/features/groups/GroupsPage'))}
            teacher={page(() => import('@/features/groups/TeacherGroupsPage'))}
          />
        ),
      },
      {
        path: 'groups/:groupId',
        element: (
          <RoleSwitch
            staff={page(() => import('@/features/groups/GroupDetailPage'))}
            teacher={page(() => import('@/features/groups/TeacherGroupDetailPage'))}
          />
        ),
      },
      { path: 'groups/:groupId/rules', element: <LegacyRedirect /> },
      {
        path: 'students',
        element: (
          <RoleSwitch
            staff={page(() => import('@/features/students/StudentsPage'))}
            teacher={page(() => import('@/features/students/TeacherStudentsPage'))}
          />
        ),
      },
      {
        path: 'students/:studentId',
        element: (
          <RoleSwitch
            staff={page(() => import('@/features/students/StudentDetailPage'))}
            teacher={page(() => import('@/features/students/TeacherStudentDetailPage'))}
          />
        ),
      },
      { path: 'teachers', element: <RequireRole roles={STAFF}>{page(() => import('@/features/teachers/TeachersPage'))}</RequireRole> },
      { path: 'teachers/:id', element: <RequireRole roles={STAFF}>{page(() => import('@/features/teachers/TeacherDetailPage'))}</RequireRole> },
      { path: 'managers', element: <RequireRole roles={admin}>{page(() => import('@/features/managers/ManagersPage'))}</RequireRole> },
      { path: 'managers/:id', element: <RequireRole roles={admin}>{page(() => import('@/features/managers/ManagerDetailPage'))}</RequireRole> },
      { path: 'faculties', element: <RequireRole roles={admin}>{page(() => import('@/features/catalog/FacultiesPage'))}</RequireRole> },
      { path: 'courses', element: <RequireRole roles={STAFF}>{page(() => import('@/features/catalog/CoursesPage'))}</RequireRole> },
      { path: 'tracks', element: <RequireRole roles={STAFF}>{page(() => import('@/features/catalog/TracksPage'))}</RequireRole> },
      { path: 'rooms', element: <RequireRole roles={STAFF}>{page(() => import('@/features/catalog/RoomsPage'))}</RequireRole> },
      { path: 'payment-plans', element: <RequireRole roles={admin}>{page(() => import('@/features/catalog/PaymentPlansPage'))}</RequireRole> },
      { path: 'exams', element: page(() => import('@/features/exams/ExamsPage')) },
      { path: 'quizzes', element: page(() => import('@/features/quizzes/QuizzesPage')) },
      { path: 'quizzes/host/:sessionId', element: <RequireRole roles={[Role.Teacher]}>{page(() => import('@/features/quizzes/HostSessionPage'))}</RequireRole> },
      {
        path: 'homework',
        element: (
          <RoleSwitch
            teacher={page(() => import('@/features/homework/TeacherHomeworkPage'))}
            student={page(() => import('@/features/homework/StudentHomeworkPage'))}
          />
        ),
      },
      { path: 'homework/:homeworkId', element: <RequireRole roles={teacherAndStaff}>{page(() => import('@/features/homework/HomeworkDetailPage'))}</RequireRole> },
      { path: 'watchlist', element: <RequireRole roles={teacherAndStaff}>{page(() => import('@/features/watchlist/WatchlistPage'))}</RequireRole> },
      { path: 'scoreboard', element: <RequireRole roles={STAFF}>{page(() => import('@/features/scoreboard/ScoreboardPage'))}</RequireRole> },
      { path: 'payments', element: <RequireRole roles={[Role.Student]}>{page(() => import('@/features/payments/StudentPaymentsPage'))}</RequireRole> },
      { path: 'payments/overdue', element: <RequireRole roles={STAFF}>{page(() => import('@/features/payments/OverduePaymentsPage'))}</RequireRole> },
      { path: 'reviews', element: <RequireRole roles={STAFF}>{page(() => import('@/features/reviews/ReviewsPage'))}</RequireRole> },
      { path: 'roadmap', element: <RequireRole roles={[Role.Student]}>{page(() => import('@/features/roadmap/StudentRoadmapPage'))}</RequireRole> },
      { path: 'comments', element: <RequireRole roles={[Role.Student]}>{page(() => import('@/features/comments/StudentCommentsPage'))}</RequireRole> },
      {
        path: 'marketplace',
        element: (
          <RoleSwitch
            staff={page(() => import('@/features/marketplace/ManageMarketplacePage'))}
            student={page(() => import('@/features/marketplace/StudentMarketplacePage'))}
          />
        ),
      },
      { path: 'news', element: page(() => import('@/features/news/NewsPage')) },
      { path: 'news/:newsId', element: page(() => import('@/features/news/NewsDetailPage')) },
      { path: 'support', element: page(() => import('@/features/support/SupportPage')) },
      { path: 'support/analytics', element: <RequireRole roles={STAFF}>{page(() => import('@/features/support/SupportAnalyticsPage'))}</RequireRole> },
      { path: 'support/:ticketId', element: page(() => import('@/features/support/TicketPage')) },
      { path: 'profile', element: page(() => import('@/features/profile/ProfilePage')) },
      { path: '*', element: <NotFoundPage /> },
    ],
  },
  // The student's quiz screen runs fullscreen, outside the app shell.
  {
    path: '/quizzes/play/:sessionId',
    element: (
      <RequireAuth>
        <RequireRole roles={[Role.Student]}>{page(() => import('@/features/quizzes/PlaySessionPage'))}</RequireRole>
      </RequireAuth>
    ),
  },
  // Old role-prefixed URLs from the previous app.
  ...['Admin', 'Manager', 'Teacher', 'Student'].map((role): RouteObject => ({ path: `/${role}/*`, element: <LegacyRedirect /> })),
]

export const router = createBrowserRouter(routes)
