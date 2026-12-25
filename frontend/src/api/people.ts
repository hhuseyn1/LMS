import { http } from '@/lib/http'
import type {
  GraduationSnapshot,
  GroupHistoryItem,
  Manager,
  MyRanking,
  Page,
  PointsHistoryItem,
  Student,
  StudentComment,
  StudentRanking,
  Teacher,
  WatchlistItem,
} from '@/types/models'
import { listQuery, type ListParams } from './lists'

export interface PersonForm {
  name: string
  surname: string
  patronymic?: string | null
  phoneNumber?: string | null
}

export interface NewAccount extends PersonForm {
  email: string
  password: string
}

export const studentsApi = {
  list: (params: ListParams & { facultyId?: string }) =>
    http.get<Page<Student>>('/Students', { query: { ...listQuery(params), facultyId: params.facultyId } }),
  get: (id: string) => http.get<Student>(`/Students/${id}`),
  mine: () => http.get<Student[]>('/Students/MyStudents'),
  create: (body: NewAccount & { groupId: string; paymentPlanTypeId: string }) => http.post('/Students', { body }),
  reactivate: (email: string, newPassword: string) => http.post('/Students:Reactivate', { body: { email, newPassword } }),
  update: (id: string, body: PersonForm) => http.put(`/Students/${id}`, { body }),
  remove: (id: string, options?: { cancelPendingPayments: boolean; reason: string }) =>
    http.delete(`/Students/${id}`, {
      query: options?.cancelPendingPayments
        ? { cancelPendingPayments: true, reason: options.reason }
        : undefined,
    }),
  assignToGroup: (id: string, groupId: string) => http.post(`/Students/${id}/Groups/${groupId}:Assign`),
  removeFromGroup: (id: string) => http.delete(`/Students/${id}/Groups:Remove`),
  groupHistory: (id: string) => http.get<GroupHistoryItem[]>(`/Students/${id}/GroupHistory`),
  recordGraduation: (id: string) => http.post(`/Students/${id}/Graduation`),
  graduation: (id: string) => http.getOrNull<GraduationSnapshot>(`/Students/${id}/GraduationSnapshot`),
  myGraduation: () => http.getOrNull<GraduationSnapshot>('/Students/Me/GraduationSnapshot'),
  downloadTranscript: (id: string, filename: string) => http.download(`/Students/${id}/Transcript.pdf`, filename),

  groupRanking: (groupId: string) => http.get<StudentRanking[]>(`/Students/Rankings/Group/${groupId}`),
  facultyRanking: (facultyId: string) => http.get<StudentRanking[]>(`/Students/Rankings/Faculty/${facultyId}`),
  myRanking: () => http.get<MyRanking>('/Students/Me/Rankings'),
  myGroupRanking: () => http.get<StudentRanking[]>('/Students/Me/Rankings/Group'),
  myFacultyRanking: () => http.get<StudentRanking[]>('/Students/Me/Rankings/Faculty'),
  myPoints: () => http.get<PointsHistoryItem[]>('/Students/Me/PointsHistory'),

  watchlist: (params: { groupId?: string; skip?: number; take?: number }) =>
    http.get<Page<WatchlistItem>>('/Students/Watchlist', { query: params }),
  teacherWatchlist: (params: { skip?: number; take?: number }) =>
    http.get<Page<WatchlistItem>>('/Students/Watchlist/MyStudents', { query: params }),

  comments: (id: string) => http.get<StudentComment[]>(`/Students/${id}/Comments`),
  addComment: (id: string, content: string) =>
    http.post<StudentComment>(`/Students/${id}/Comments`, { body: { content } }),
  myComments: () => http.get<StudentComment[]>('/Me/Comments'),
}

export const teachersApi = {
  list: (params: ListParams) => http.get<Page<Teacher>>('/Teachers', { query: listQuery(params) }),
  get: (id: string) => http.get<Teacher>(`/Teachers/${id}`),
  create: (body: NewAccount) => http.post('/Teachers', { body }),
  update: (id: string, body: PersonForm) => http.put(`/Teachers/${id}`, { body }),
  remove: (id: string) => http.delete(`/Teachers/${id}`),
}

export const managersApi = {
  list: (params: ListParams) => http.get<Page<Manager>>('/Managers', { query: listQuery(params) }),
  get: (id: string) => http.get<Manager>(`/Managers/${id}`),
  create: (body: NewAccount) => http.post('/Managers', { body }),
  update: (id: string, body: PersonForm) => http.put(`/Managers/${id}`, { body }),
  remove: (id: string) => http.delete(`/Managers/${id}`),
}
