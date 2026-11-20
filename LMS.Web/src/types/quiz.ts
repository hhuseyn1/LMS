export type QuizSessionStatus = 'Lobby' | 'Question' | 'Reveal' | 'Finished'

export interface Quiz {
  id: string
  title: string
  topic: string
  groupId: string
  groupName: string | null
  questionCount: number
  created: string
  activeSessionId: string | null
  lastRunAt: string | null
}

export interface QuizQuestion {
  id?: string
  text: string
  options: string[]
  correctOptionIndex: number
  timeLimitSeconds: number
}

export interface QuizDetail extends Quiz {
  questions: QuizQuestion[]
}

export interface SaveQuizBody {
  title: string
  topic: string
  groupId: string
  questions: QuizQuestion[]
}

export interface LiveQuizSession {
  sessionId: string
  quizTitle: string
  topic: string
  teacherName: string
  status: QuizSessionStatus
  startedAt: string
  isBlocked: boolean
}

export interface QuizLiveQuestion {
  id: string
  text: string
  options: string[]
  timeLimitSeconds: number
  startedAt: string
  endsAt: string
  correctOptionIndex: number | null
  optionCounts: number[] | null
}

export interface QuizLeaderboardEntry {
  participantId: string
  name: string
  score: number
  lastPoints: number
  rank: number
}

export interface QuizParticipant {
  id: string
  studentId: string
  name: string
  score: number
  violations: number
  isBlocked: boolean
  hasAnswered: boolean
  answerIndex: number | null
  joinedAt: string
}

export interface QuizSessionState {
  sessionId: string
  quizId: string
  quizTitle: string
  topic: string
  status: QuizSessionStatus
  questionIndex: number
  questionCount: number
  question: QuizLiveQuestion | null
  answeredCount: number
  playerCount: number
  exitLimit: number
  serverTime: string
  leaderboard: QuizLeaderboardEntry[]
  participants: QuizParticipant[] | null
  me: QuizParticipant | null
}

export interface QuizExitResult {
  violations: number
  exitLimit: number
  counted: boolean
  teacherNotified: boolean
}
