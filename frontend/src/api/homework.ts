import { http } from '@/lib/http'
import type { Homework, HomeworkDetail, HomeworkSubmission, Page } from '@/types/models'
import type { SubmissionStatus } from '@/types/enums'

export interface HomeworkFormValues {
  title: string
  comment: string
  /** Deadline as the API expects it (date at midnight). Omit to leave an existing deadline untouched. */
  deadline?: string
  groupId?: string
  file?: File | null
}

function toForm(values: HomeworkFormValues, includeGroup: boolean): FormData {
  const form = new FormData()
  form.append('Title', values.title)
  if (values.comment) form.append('Comment', values.comment)
  if (values.deadline) form.append('Deadline', values.deadline)
  if (includeGroup && values.groupId) form.append('GroupId', values.groupId)
  if (values.file) form.append('File', values.file, values.file.name)
  return form
}

export const homeworkApi = {
  /** Admin / manager overview across all groups. */
  all: (params: { skip?: number; take?: number; groupId?: string; activeOnly?: boolean }) =>
    http.get<Page<Homework>>('/Homeworks', { query: params }),
  teaching: (params: { skip?: number; take?: number; groupId?: string; activeOnly?: boolean }) =>
    http.get<Page<Homework>>('/Homeworks/Teacher', { query: params }),
  mine: (params: { skip?: number; take?: number; pendingOnly?: boolean }) =>
    http.get<Page<Homework>>('/Homeworks/My', { query: params }),
  get: (id: string) => http.get<HomeworkDetail>(`/Homeworks/${id}`),

  create: (values: HomeworkFormValues) => http.post<string>('/Homeworks', { form: toForm(values, true) }),
  update: (id: string, values: HomeworkFormValues) => http.put(`/Homeworks/${id}`, { form: toForm(values, false) }),
  remove: (id: string) => http.delete(`/Homeworks/${id}`),

  downloadTask: (id: string, filename: string) => http.download(`/Homeworks/${id}:Download`, filename),
  downloadSubmission: (submissionId: string, filename: string) =>
    http.download(`/Homeworks/Submissions/${submissionId}:Download`, filename),
  downloadMySubmission: (homeworkId: string, filename: string) =>
    http.download(`/Homeworks/${homeworkId}/MySubmission:Download`, filename),

  submissions: (id: string, params: { skip?: number; take?: number; status?: SubmissionStatus }) =>
    http.get<Page<HomeworkSubmission>>(`/Homeworks/${id}/Submissions`, { query: params }),
  grade: (submissionId: string, point: number, note: string | null) =>
    http.post(`/Homeworks/Submissions/${submissionId}:Grade`, { body: { point, note } }),
  reject: (submissionId: string, reason: string | null) =>
    http.post(`/Homeworks/Submissions/${submissionId}:Reject`, { body: { reason } }),
  removeSubmission: (submissionId: string) => http.delete(`/Homeworks/Submissions/${submissionId}`),

  mySubmission: (homeworkId: string) => http.getOrNull<HomeworkSubmission>(`/Homeworks/${homeworkId}/MySubmission`),
  submit(homeworkId: string, file: File, note: string) {
    const form = new FormData()
    form.append('File', file, file.name)
    if (note.trim()) form.append('Note', note.trim())
    return http.post<string>(`/Homeworks/${homeworkId}:Submit`, { form })
  },
}
