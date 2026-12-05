import { http } from '@/lib/http'
import type {
  AcademicLeave,
  Group,
  GroupScheduleRule,
  Lesson,
  Page,
  Room,
  RoomAvailability,
  Student,
} from '@/types/models'
import { listQuery, type ListParams } from './lists'

export interface GroupSettings {
  isDefault: boolean
  maxStudent: number
  facultyId: string | null
  courseId: string | null
}

export interface RuleInput {
  dayOfWeek: number
  startTime: string
  duration: string
  roomId: number
  mainTeacherId: string
  validFrom: string
  validTo: string
}

export interface RuleChange {
  effectiveFrom: string
  startTime: string | null
  duration: string | null
  roomId: number
  mainTeacherId: string | null
}

export interface LessonOverride {
  lessonId: string | null
  groupId: string
  date: string
  startTime: string
  duration: string
  roomId: number
  mainTeacherId: string
  substituteTeacherId: string | null
  isCancelled: boolean
  note: string | null
}

export const groupsApi = {
  list: (params: ListParams & { facultyId?: string }) =>
    http.get<Page<Group>>('/Groups', { query: { ...listQuery(params), facultyId: params.facultyId } }),
  get: (id: string) => http.get<Group>(`/Groups/${id}`),
  /** The signed-in student's group. */
  mine: () => http.get<Group>('/Groups/Student'),
  /** Groups the signed-in teacher teaches. */
  teaching: (params: { skip?: number; take?: number } = {}) =>
    http.get<Page<Group>>('/Groups/Teacher', { query: { skip: params.skip ?? 0, take: params.take ?? 30 } }),
  teachingGet: (id: string) => http.get<Group>(`/Groups/${id}/Teacher`),
  byTeacher: (teacherId: string, params: { skip?: number; take?: number } = {}) =>
    http.get<Page<Group>>(`/Groups/ByTeacher/${teacherId}`, { query: { skip: params.skip ?? 0, take: params.take ?? 30 } }),
  students: (id: string, params: { skip?: number; take?: number; search?: string; orderBy?: string; isDescending?: boolean }) =>
    http.get<Page<Student>>(`/Groups/${id}/Students`, { query: params }),

  create: (body: { name: string; facultyId: string }) => http.post('/Groups', { body }),
  rename: (id: string, name: string) => http.put(`/Groups/${id}`, { body: { name } }),
  updateSettings: (id: string, settings: GroupSettings) =>
    http.patch(`/Groups/${id}/Settings`, {
      body: {
        isDefault: settings.isDefault,
        maxStudent: settings.maxStudent,
        facultyId: settings.facultyId,
        clearFacultyId: !settings.facultyId,
        courseId: settings.courseId,
        clearCourseId: !settings.courseId,
      },
    }),
  remove: (id: string) => http.delete(`/Groups/${id}`),
  addTeacher: (id: string, teacherId: string) => http.post(`/Groups/${id}/Teachers/${teacherId}`),
  removeTeacher: (id: string, teacherId: string) => http.delete(`/Groups/${id}/Teachers/${teacherId}`),
}

export const rulesApi = {
  list: (groupId: string) => http.get<GroupScheduleRule[]>(`/Groups/${groupId}/Rules`),
  create: (groupId: string, body: RuleInput) => http.post(`/Groups/${groupId}/Rules`, { body }),
  update: (groupId: string, ruleId: string, body: Partial<RuleInput>) =>
    http.put(`/Groups/${groupId}/Rules/${ruleId}`, { body }),
  changeFrom: (groupId: string, ruleId: string, body: RuleChange) =>
    http.post(`/Groups/${groupId}/Rules/${ruleId}:Change`, { body }),
  remove: (groupId: string, ruleId: string) => http.delete(`/Groups/${groupId}/Rules/${ruleId}`),
}

export const lessonsApi = {
  forGroup: (groupId: string, from: string, to: string) =>
    http.get<Lesson[]>(`/Lessons/Group/${groupId}`, { query: { from, to } }),
  forStudent: (studentId: string, from: string, to: string) =>
    http.get<Lesson[]>(`/Lessons/Student/${studentId}`, { query: { from, to } }),
  forTeacher: (teacherId: string, from: string, to: string) =>
    http.get<Lesson[]>(`/Lessons/Teacher/${teacherId}`, { query: { from, to } }),
  assignSubstitute: (lessonId: string, substituteTeacherId: string | null) =>
    http.patch(`/Lessons/${lessonId}/Substitute`, { body: { substituteTeacherId } }),
  override: (body: LessonOverride) => http.post('/Lessons/Override', { body }),
}

export const roomsApi = {
  list: () => http.get<Room[]>('/Rooms'),
  create: (body: { name: string; isAvailable: boolean }) => http.post('/Rooms', { body }),
  update: (id: number, body: { name?: string; isAvailable?: boolean }) => http.put(`/Rooms/${id}`, { body }),
  remove: (id: number) => http.delete(`/Rooms/${id}`),
  availability: (date: string, startTime: string, durationMinutes: number) =>
    http.get<RoomAvailability[]>('/Rooms/availability', { query: { date, startTime, durationMinutes } }),
}

export const leaveApi = {
  list: (studentId: string) => http.get<AcademicLeave[]>(`/Students/${studentId}/AcademicLeave`),
  grant: (studentId: string, body: { startDate: string; endDate: string | null; reason: string | null }) =>
    http.post<AcademicLeave>(`/Students/${studentId}/AcademicLeave`, { body }),
  end: (studentId: string, leaveId: string) => http.post(`/Students/${studentId}/AcademicLeave/${leaveId}/End`),
}
