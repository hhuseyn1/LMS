import { RoleSwitch } from '@/features/auth/guards'
import { NewsFeedPage } from './NewsFeedPage'
import { NewsManagePage } from './NewsManagePage'

export default function NewsPage() {
  return <RoleSwitch staff={<NewsManagePage />} teacher={<NewsFeedPage audience="teacher" />} student={<NewsFeedPage audience="student" />} />
}
