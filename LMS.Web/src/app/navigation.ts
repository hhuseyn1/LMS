import {
  BookCheck,
  BookOpen,
  Building2,
  CalendarDays,
  CircleDollarSign,
  ClipboardCheck,
  ClipboardList,
  DoorOpen,
  GraduationCap,
  LayoutDashboard,
  LifeBuoy,
  MessageSquareText,
  Newspaper,
  Route,
  Signpost,
  Star,
  Store,
  TriangleAlert,
  Trophy,
  UserCog,
  Users,
  UsersRound,
  Wallet,
  Zap,
  type LucideIcon,
} from 'lucide-react'
import { Role } from '@/types/enums'
import { t } from '@/i18n'

export interface NavItem {
  label: string
  to: string
  icon: LucideIcon
  /** When set, only these roles see the item. */
  roles?: Role[]
}

export interface NavGroup {
  label?: string
  items: NavItem[]
}

const staffNav: NavGroup[] = [
  { items: [{ label: t('Dashboard'), to: '/dashboard', icon: LayoutDashboard }] },
  {
    label: t('People'),
    items: [
      { label: t('Students'), to: '/students', icon: GraduationCap },
      { label: t('Teachers'), to: '/teachers', icon: Users },
      { label: t('Managers'), to: '/managers', icon: UserCog, roles: [Role.Admin] },
      { label: t('Groups'), to: '/groups', icon: UsersRound },
    ],
  },
  {
    label: t('Academics'),
    items: [
      { label: t('Calendar'), to: '/calendar', icon: CalendarDays },
      { label: t('Exams'), to: '/exams', icon: ClipboardList },
      { label: t('Watchlist'), to: '/watchlist', icon: TriangleAlert },
      { label: t('Scoreboard'), to: '/scoreboard', icon: Trophy },
    ],
  },
  {
    label: t('Catalog'),
    items: [
      { label: t('Faculties'), to: '/faculties', icon: Building2, roles: [Role.Admin] },
      { label: t('Courses'), to: '/courses', icon: BookOpen },
      { label: t('Tracks'), to: '/tracks', icon: Route },
      { label: t('Rooms'), to: '/rooms', icon: DoorOpen },
      { label: t('Marketplace'), to: '/marketplace', icon: Store },
    ],
  },
  {
    label: t('Finance'),
    items: [
      { label: t('Overdue payments'), to: '/payments/overdue', icon: CircleDollarSign },
      { label: t('Payment plans'), to: '/payment-plans', icon: Wallet, roles: [Role.Admin] },
    ],
  },
  {
    label: t('Communication'),
    items: [
      { label: t('News'), to: '/news', icon: Newspaper },
      { label: t('Support'), to: '/support', icon: LifeBuoy },
      { label: t('Teacher reviews'), to: '/reviews', icon: Star },
    ],
  },
]

const teacherNav: NavGroup[] = [
  {
    items: [
      { label: t('Dashboard'), to: '/dashboard', icon: LayoutDashboard },
      { label: t('Calendar'), to: '/calendar', icon: CalendarDays },
      { label: t('Attendance'), to: '/attendance', icon: ClipboardCheck },
    ],
  },
  {
    label: t('Teaching'),
    items: [
      { label: t('Groups'), to: '/groups', icon: UsersRound },
      { label: t('Students'), to: '/students', icon: GraduationCap },
      { label: t('Homework'), to: '/homework', icon: BookCheck },
      { label: t('Exams'), to: '/exams', icon: ClipboardList },
      { label: t('Quizzes'), to: '/quizzes', icon: Zap },
      { label: t('Watchlist'), to: '/watchlist', icon: TriangleAlert },
    ],
  },
  {
    label: t('Updates'),
    items: [
      { label: t('News'), to: '/news', icon: Newspaper },
      { label: t('Support'), to: '/support', icon: LifeBuoy },
    ],
  },
]

const studentNav: NavGroup[] = [
  {
    items: [
      { label: t('Dashboard'), to: '/dashboard', icon: LayoutDashboard },
      { label: t('Calendar'), to: '/calendar', icon: CalendarDays },
      { label: t('Attendance'), to: '/attendance', icon: ClipboardCheck },
    ],
  },
  {
    label: t('Learning'),
    items: [
      { label: t('Homework'), to: '/homework', icon: BookCheck },
      { label: t('Exams'), to: '/exams', icon: ClipboardList },
      { label: t('Quizzes'), to: '/quizzes', icon: Zap },
      { label: t('Roadmap'), to: '/roadmap', icon: Signpost },
    ],
  },
  {
    label: t('Account'),
    items: [
      { label: t('Payments'), to: '/payments', icon: Wallet },
      { label: t('Marketplace'), to: '/marketplace', icon: Store },
      { label: t('Teacher comments'), to: '/comments', icon: MessageSquareText },
      { label: t('News'), to: '/news', icon: Newspaper },
      { label: t('Support'), to: '/support', icon: LifeBuoy },
    ],
  },
]

export function navFor(role: Role): NavGroup[] {
  const groups = role === Role.Teacher ? teacherNav : role === Role.Student ? studentNav : staffNav
  return groups
    .map((group) => ({ ...group, items: group.items.filter((item) => !item.roles || item.roles.includes(role)) }))
    .filter((group) => group.items.length > 0)
}

export const ROLE_LABEL: Record<Role, string> = {
  [Role.Admin]: t('Administrator'),
  [Role.Manager]: t('Manager'),
  [Role.Teacher]: t('Teacher'),
  [Role.Student]: t('Student'),
}
