import { http } from '@/lib/http'
import type { LiveQuizSession, Quiz, QuizDetail, SaveQuizBody } from '@/types/quiz'

export const quizzesApi = {
  mine: (groupId?: string) => http.get<Quiz[]>('/Quizzes', { query: { groupId } }),
  get: (quizId: string) => http.get<QuizDetail>(`/Quizzes/${quizId}`),
  create: (body: SaveQuizBody) => http.post<string>('/Quizzes', { body }),
  update: (quizId: string, body: SaveQuizBody) => http.put(`/Quizzes/${quizId}`, { body }),
  remove: (quizId: string) => http.delete(`/Quizzes/${quizId}`),
  /** Opens a live session (or returns the one already open) and gives its id. */
  startSession: (quizId: string) => http.post<string>(`/Quizzes/${quizId}/Sessions`),
  live: () => http.get<LiveQuizSession[]>('/Quizzes/Live'),
}
