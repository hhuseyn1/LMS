import { Navigate, useLocation } from 'react-router-dom'

/**
 * The previous admin app used role-prefixed URLs (/Admin/Students/…).
 * Bookmarks and the payment provider's return URL may still point there,
 * so they are mapped onto the current routes.
 */
const SEGMENTS: Record<string, string> = {
  dashboard: 'dashboard',
  calendar: 'calendar',
  attendance: 'attendance',
  groups: 'groups',
  group: 'groups',
  students: 'students',
  teachers: 'teachers',
  managers: 'managers',
  faculties: 'faculties',
  courses: 'courses',
  tracks: 'tracks',
  rooms: 'rooms',
  exams: 'exams',
  homeworks: 'homework',
  watchlist: 'watchlist',
  facultyscoreboard: 'scoreboard',
  news: 'news',
  paymentplantypes: 'payment-plans',
  payments: 'payments',
  teacherreviews: 'reviews',
  support: 'support',
  profile: 'profile',
  roadmap: 'roadmap',
  comments: 'comments',
}

export function LegacyRedirect() {
  const { pathname, search } = useLocation()
  const [, , ...rest] = pathname.split('/')
  const [head, ...tail] = rest
  const mapped = SEGMENTS[(head ?? '').toLowerCase()]
  if (!mapped) return <Navigate to="/dashboard" replace />

  const last = (tail.at(-1) ?? '').toLowerCase()
  if (mapped === 'groups' && last === 'rules' && tail.length === 2) {
    return <Navigate to={`/groups/${tail[0]}?tab=schedule`} replace />
  }
  const path = [mapped, ...tail.map((segment) => (/^[0-9a-f-]{36}$/i.test(segment) ? segment : segment.toLowerCase()))].join('/')
  return <Navigate to={`/${path}${search}`} replace />
}
