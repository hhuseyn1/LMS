import { http } from '@/lib/http'
import type { Exam, ExamSubmission, Page } from '@/types/models'

export const examsApi = {
  create: (body: { title: string; groupId: string; deadline: string }) => http.post<string>('/Exams', { body }),
  byGroup: (groupId: string, params: { skip?: number; take?: number } = {}) =>
    http.get<Page<Exam>>(`/Exams/Group/${groupId}`, { query: { skip: params.skip ?? 0, take: params.take ?? 30 } }),
  forStudent: (params: { skip?: number; take?: number } = {}) =>
    http.get<Page<Exam>>('/Exams/Student', { query: { skip: params.skip ?? 0, take: params.take ?? 30 } }),

  downloadGuide: (examId: string, filename: string) => http.download(`/Exams/${examId}/ProjectGuide`, filename),
  uploadGuide(examId: string, file: File) {
    const form = new FormData()
    form.append('file', file, file.name)
    return http.post(`/Exams/${examId}/ProjectGuide`, { form })
  },

  submissions: (examId: string, params: { skip?: number; take?: number } = {}) =>
    http.get<Page<ExamSubmission>>(`/Exams/${examId}/Submissions`, { query: { skip: params.skip ?? 0, take: params.take ?? 30 } }),
  submissionsOfStudent: (studentId: string, params: { skip?: number; take?: number } = {}) =>
    http.get<Page<ExamSubmission>>(`/Exams/Submissions/Student/${studentId}`, {
      query: { skip: params.skip ?? 0, take: params.take ?? 30 },
    }),
  mySubmissions: (params: { skip?: number; take?: number } = {}) =>
    http.get<Page<ExamSubmission>>('/Exams/MySubmissions', { query: { skip: params.skip ?? 0, take: params.take ?? 30 } }),

  submit(examId: string, file: File, note?: string) {
    const form = new FormData()
    form.append('file', file, file.name)
    if (note) form.append('note', note)
    return http.post<string>(`/Exams/${examId}/Submissions`, { form })
  },
  grade: (submissionId: string, body: { grade: number; teacherNote: string | null; fileVersion: number }) =>
    http.put(`/Exams/Submissions/${submissionId}/Grade`, { body }),
  downloadSubmission: (submissionId: string, filename: string) =>
    http.download(`/Exams/Submissions/${submissionId}/File`, filename),
  deleteMySubmission: (submissionId: string) => http.delete(`/Exams/MySubmissions/${submissionId}`),
  /** Admin only: wipes every attempt of the student for this exam. */
  resetSubmission: (submissionId: string) => http.delete(`/Exams/Submissions/${submissionId}`, { query: { confirm: true } }),
}
