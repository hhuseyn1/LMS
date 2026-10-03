import { http } from '@/lib/http'
import type { AttendanceHistoryItem, LessonAttendanceDetails, TeacherLessonCard } from '@/types/models'
import type { AttendanceStatus } from '@/types/enums'

export const attendanceApi = {
  lessonsOn: (teacherId: string, date: string) =>
    http.get<TeacherLessonCard[]>(`/Attendance/Teacher/${teacherId}/Lessons`, { query: { date } }),
  lessonDetails: (lessonId: string) => http.get<LessonAttendanceDetails>(`/Attendance/Lesson/${lessonId}/Details`),
  saveTopic: (lessonId: string, topic: string) => http.put(`/Attendance/Lesson/${lessonId}/Topic`, { body: { topic } }),
  markStudent: (
    lessonId: string,
    studentId: string,
    body: { status: AttendanceStatus; mark: number | null; isConductedBySubstitute: boolean },
  ) => http.put(`/Attendance/Lesson/${lessonId}/Student/${studentId}`, { body }),
  studentHistory: (studentId: string) => http.get<AttendanceHistoryItem[]>(`/Attendance/Student/${studentId}/History`),
}
