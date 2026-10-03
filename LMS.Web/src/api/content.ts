import { http } from '@/lib/http'
import type {
  Course,
  DashboardStats,
  Faculty,
  News,
  Page,
  PendingReview,
  StudentTrackEnrollment,
  SupportAnalytics,
  SupportTicket,
  SupportTicketDetail,
  TeacherRating,
  TeacherReview,
  Track,
} from '@/types/models'
import { SUPPORT_STATUS_NAMES, type NewsType, type SupportTicketStatus } from '@/types/enums'
import { listQuery, type ListParams } from './lists'

export interface NewsInput {
  title: string
  description: string
  banner: string | null
  type: NewsType
}

export const newsApi = {
  /** Admin / manager: every item, optionally by audience. */
  list: (params: ListParams & { type?: NewsType }) =>
    http.get<Page<News>>('/News', { query: { ...listQuery(params), type: params.type } }),
  public: (params: { skip?: number; take?: number }) => http.get<Page<News>>('/News/Public', { query: params }),
  teacher: (params: { skip?: number; take?: number }) => http.get<Page<News>>('/News/Teacher', { query: params }),
  get: (id: string) => http.get<News>(`/News/${id}`),
  create: (body: NewsInput) => http.post('/News', { body }),
  update: (id: string, body: NewsInput) => http.put(`/News/${id}`, { body }),
  remove: (id: string) => http.delete(`/News/${id}`),
  async uploadBanner(file: File): Promise<string> {
    const form = new FormData()
    form.append('file', file, file.name)
    const path = await http.post<string>('/News/Banner:Upload', { form })
    return String(path).replace(/^"|"$/g, '')
  },
}

export const facultiesApi = {
  all: () => http.get<Faculty[]>('/Faculties'),
  page: (params: ListParams) => http.get<Page<Faculty>>('/Faculties/Page', { query: listQuery(params) }),
  create: (name: string) => http.post('/Faculties', { body: { name } }),
  update: (id: string, body: { name: string; basePrice: number | null }) => http.put(`/Faculties/${id}`, { body }),
  remove: (id: string) => http.delete(`/Faculties/${id}`),
}

export const coursesApi = {
  list: () => http.get<Course[]>('/Courses'),
  create: (body: { name: string; description: string | null }) => http.post('/Courses', { body }),
  update: (id: string, body: { name: string; description: string | null; isActive: boolean }) =>
    http.put(`/Courses/${id}`, { body }),
  remove: (id: string) => http.delete(`/Courses/${id}`),
}

export interface TrackInput {
  name: string
  description: string | null
  courseIds: string[]
  isActive?: boolean
}

export const tracksApi = {
  list: () => http.get<Track[]>('/Tracks'),
  create: (body: TrackInput) => http.post('/Tracks', { body }),
  update: (id: string, body: TrackInput) => http.put(`/Tracks/${id}`, { body }),
  remove: (id: string) => http.delete(`/Tracks/${id}`),

  studentTracks: (studentId: string) => http.get<StudentTrackEnrollment[]>(`/Students/${studentId}/Tracks`),
  myTracks: () => http.get<StudentTrackEnrollment[]>('/Students/Me/Tracks'),
  enroll: (studentId: string, trackId: string) => http.post(`/Students/${studentId}/Tracks/${trackId}:Enroll`),
  unenroll: (studentId: string, trackId: string) => http.delete(`/Students/${studentId}/Tracks/${trackId}:Unenroll`),
}

export const reviewsApi = {
  pending: () => http.get<PendingReview[]>('/TeacherReviews/Pending'),
  submit: (body: { lessonId: string; teacherId: string; stars: number; comment: string | null }) =>
    http.post('/TeacherReviews', { body }),
  list: (params: ListParams) => http.get<Page<TeacherReview>>('/TeacherReviews', { query: listQuery(params) }),
  ratings: () => http.get<TeacherRating[]>('/TeacherReviews/Ratings'),
}

export const supportApi = {
  tickets: (params: { skip?: number; take?: number; status?: SupportTicketStatus }) =>
    http.get<Page<SupportTicket>>('/Support/Tickets', {
      query: {
        skip: params.skip ?? 0,
        take: params.take ?? 20,
        status: params.status === undefined ? undefined : SUPPORT_STATUS_NAMES[params.status],
      },
    }),
  ticket: (id: string) => http.get<SupportTicketDetail>(`/Support/Tickets/${id}`),
  create: (body: { title: string; initialMessage: string }) => http.post<string>('/Support/Tickets', { body }),
  setStatus: (id: string, status: SupportTicketStatus) =>
    http.patch(`/Support/Tickets/${id}/Status`, { body: { status } }),
  close: (id: string) => http.post(`/Support/Tickets/${id}/Close`),
  analytics: () => http.get<SupportAnalytics>('/Support/Analytics'),
}

export const dashboardApi = {
  stats: (months: number) => http.get<DashboardStats>('/Dashboard', { query: { months } }),
}
