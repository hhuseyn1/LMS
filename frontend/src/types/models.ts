import type {
  AttendanceStatus,
  CourseProgressStatus,
  MarketOrderStatus,
  NewsType,
  Role,
  SubmissionStatus,
  SupportCategory,
  SupportTicketStatus,
} from './enums'

/**
 * API response shapes. The API serialises PascalCase; the HTTP layer converts
 * keys to camelCase so these types describe the converted payloads.
 * Dates are ISO strings, DateOnly is "yyyy-MM-dd", TimeSpan is "hh:mm:ss".
 */

export interface Page<T> {
  items: T[]
  count: number
  hasMore: boolean
}

export interface Tokens {
  accessToken: string
  refreshToken: string
  accessTokenExpires: string | null
  refreshTokenExpires: string | null
}

/** `GET /Self`. Only id, name and role are guaranteed; the rest depends on the endpoint version. */
export interface SelfInfo {
  id: string
  name: string | null
  surname?: string | null
  role: Role
  isFrozen?: boolean
  isOnAcademicLeave?: boolean
}

export interface UserProfile {
  id: string
  name: string | null
  surname: string | null
  patronymic: string | null
  email: string | null
  phoneNumber: string | null
  photoUrl: string | null
  role: Role
  disabled: string | null
  groupId: string | null
  groupName: string | null
  teachingGroups: { id: string; name: string | null }[] | null
}

export interface Student {
  id: string
  name: string | null
  surname: string | null
  patronymic: string | null
  email: string | null
  phoneNumber: string | null
  groupId: string | null
  groupName: string | null
  photoUrl: string | null
  created: string
  disabled: string | null
  graduatedAt: string | null
  isFrozen: boolean
  isOnAcademicLeave: boolean
  facultyBasePrice: number | null
}

export interface Teacher {
  id: string
  name: string | null
  surname: string | null
  patronymic: string | null
  email: string | null
  phoneNumber: string | null
  created: string
}

export interface Manager {
  id: string
  name: string | null
  surname: string | null
  patronymic: string | null
  email: string | null
  phoneNumber: string | null
  created: string
}

export interface Group {
  id: string
  name: string | null
  students: Student[]
  teachers: Teacher[]
  isDefault: boolean
  maxStudent: number
  facultyId: string | null
  facultyName: string | null
  courseId: string | null
  courseName: string | null
}

export interface Faculty {
  id: string
  name: string
  basePrice: number | null
  groupCount: number
  created: string
}

export interface Course {
  id: string
  name: string
  description: string | null
  isActive: boolean
  groupCount: number
  created: string
}

export interface TrackCourseItem {
  courseId: string
  courseName: string
  order: number
}

export interface Track {
  id: string
  name: string
  description: string | null
  isActive: boolean
  courses: TrackCourseItem[]
  created: string
}

export interface Room {
  id: number
  name: string | null
  isAvailable: boolean
  created: string
}

export interface RoomAvailability {
  roomId: number
  roomName: string | null
  isAvailable: boolean
  conflictReason: string | null
}

export interface Lesson {
  id: string
  groupId: string
  groupName: string | null
  date: string
  startTime: string
  duration: string
  roomId: number
  roomName: string | null
  mainTeacherId: string
  mainTeacherFullName: string | null
  substituteTeacherId: string | null
  substituteTeacherFullName: string | null
  isCancelled: boolean
  note: string | null
  topic: string | null
}

export interface GroupScheduleRule {
  id: string
  groupId: string
  dayOfWeek: number
  startTime: string
  duration: string
  roomId: number
  roomName: string | null
  mainTeacherId: string
  mainTeacherName: string | null
  validFrom: string
  validTo: string
}

export interface TeacherLessonCard {
  lessonId: string
  groupId: string
  groupName: string | null
  startTime: string
  endTime: string
  roomName: string | null
  mainTeacherFullName: string | null
  substituteTeacherId: string | null
  substituteTeacherFullName: string | null
  topic: string | null
}

export interface LessonAttendanceStudent {
  studentId: string
  studentFullName: string | null
  status: AttendanceStatus | null
  mark: number | null
  photoUrl: string | null
  note: string | null
  isFrozen: boolean
}

export interface LessonAttendanceDetails {
  lessonId: string
  groupId: string
  groupName: string | null
  date: string
  startTime: string
  duration: string
  roomName: string | null
  mainTeacherFullName: string | null
  substituteTeacherId: string | null
  substituteTeacherFullName: string | null
  topic: string | null
  students: LessonAttendanceStudent[]
}

export interface AttendanceHistoryItem {
  lessonId: string
  date: string
  topic: string | null
  teacherFullName: string | null
  status: AttendanceStatus
  mark: number | null
  startTime: string
  duration: string
}

export interface Homework {
  id: string
  title: string
  comment: string | null
  deadline: string
  hasFile: boolean
  fileName: string | null
  banner: string | null
  groupId: string
  groupName: string | null
  lessonId: string | null
  lessonDate: string | null
  createdByTeacherId: string
  createdByTeacherName: string | null
  created: string
  totalSubmissions: number
  gradedSubmissions: number
  pendingSubmissions: number
  rejectedSubmissions: number
  isSubmitted: boolean
  mySubmissionStatus: SubmissionStatus | null
  myGrade: number | null
  isExpired: boolean
}

export interface HomeworkSubmission {
  id: string
  homeworkId: string
  homeworkTitle: string | null
  studentId: string
  studentName: string | null
  studentSurname: string | null
  hasFile: boolean
  fileName: string | null
  note: string | null
  status: SubmissionStatus
  point: number | null
  teacherNote: string | null
  gradedAt: string | null
  gradedByTeacherId: string | null
  gradedByTeacherName: string | null
  rejectionReason: string | null
  rejectedAt: string | null
  created: string
  modified: string | null
}

export interface HomeworkDetail {
  id: string
  title: string | null
  comment: string | null
  deadline: string
  hasFile: boolean
  fileName: string | null
  banner: string | null
  groupId: string
  groupName: string | null
  lessonId: string | null
  lessonDate: string | null
  lessonStartTime: string | null
  createdByTeacherId: string
  createdByTeacherName: string | null
  created: string
  modified: string | null
  isExpired: boolean
  submissions: HomeworkSubmission[]
  totalStudentsInGroup: number
}

export interface Exam {
  id: string
  title: string | null
  groupId: string
  deadline: string
  hasProjectGuide: boolean
  created: string
  isPastDeadline: boolean
}

export interface ExamSubmission {
  id: string
  examId: string
  studentId: string
  attemptNumber: number
  fileVersion: number
  studentFullName: string | null
  submittedAt: string
  grade: number | null
  teacherNote: string | null
  gradedAt: string | null
}

export interface PaymentInstallment {
  id: string
  dueDate: string
  amount: number
  label: string | null
  isPaid: boolean
  paidAt: string | null
  paymentNote: string | null
  daysOverdue: number
}

export interface PaymentSchedule {
  id: string
  description: string | null
  createdAt: string
  installments: PaymentInstallment[]
}

export interface PaymentPlanType {
  id: string
  name: string
  intervalMonths: number
  totalDurationMonths: number
  discountPercentage: number
  description: string | null
  isActive: boolean
  createdAt: string
}

export interface OverdueStudent {
  studentId: string
  fullName: string | null
  groupName: string | null
  email: string | null
  daysOverdue: number
  overdueInstallments: number
  overdueAmount: number
  isFrozen: boolean
}

export interface AcademicLeave {
  id: string
  studentId: string
  startDate: string
  endDate: string | null
  reason: string | null
  createdAt: string
  isActive: boolean
}

export interface News {
  id: string
  title: string | null
  description: string | null
  banner: string | null
  newsType: NewsType
  created: string
}

export interface StudentComment {
  id: string
  studentId: string
  teacherId: string
  teacherFullName: string
  content: string
  createdAt: string
}

export interface TeacherReview {
  id: string
  teacherName: string
  stars: number
  comment: string | null
  createdAt: string
}

export interface TeacherRating {
  teacherId: string
  teacherName: string
  averageStars: number
  reviewCount: number
}

export interface PendingReview {
  lessonId: string
  teacherId: string
  teacherName: string
  date: string
  startTime: string
  duration: string
}

export interface StudentRanking {
  studentId: string
  fullName: string
  patronymic: string | null
  photoUrl: string | null
  totalPoints: number
  rank: number
  /** Null in student-facing rankings: peers' levels are not exposed. */
  gradeCategory: string | null
}

export interface MyRanking {
  totalPoints: number
  groupRank: number
  groupSize: number
  facultyRank: number | null
  facultySize: number | null
  facultyName: string | null
  gradeCategory: string
}

export interface PointsHistoryItem {
  source: string
  label: string
  points: number
  date: string
}

export interface WatchlistItem {
  studentId: string
  fullName: string
  patronymic: string | null
  groupId: string | null
  groupName: string | null
  totalPoints: number
  gradeCategory: string
  absenceCount: number
  totalLessons: number
  missingHomeworkCount: number
  consecutiveAbsences: number
  averageGrade: number
}

export interface TrackCourseProgress {
  courseId: string
  courseName: string
  order: number
  status: CourseProgressStatus
  latestGrade: number | null
  isUnlocked: boolean
}

export interface StudentTrackEnrollment {
  enrollmentId: string
  trackId: string
  trackName: string
  enrolledAt: string
  completedAt: string | null
  allCoursesCompleted: boolean
  courses: TrackCourseProgress[]
}

export interface GraduationSnapshot {
  studentId: string
  trackId: string
  trackName: string | null
  graduatedAt: string
  courses: { courseId: string; courseName: string; grade: number; gradedAt: string }[]
}

export interface GroupHistoryItem {
  groupId: string | null
  groupName: string | null
  joinedAt: string
  leftAt: string | null
}

export interface MonthlyStats {
  year: number
  month: number
  newStudents: number
  newTeachers: number
  newManagers: number
  newGroups: number
}

export interface DashboardStats {
  totalStudents: number
  totalTeachers: number
  totalManagers: number
  totalGroups: number
  monthly: MonthlyStats[]
}

export interface SupportTicket {
  id: string
  creatorId: string
  creatorRole: Role
  creatorName: string
  title: string
  category: SupportCategory
  status: SupportTicketStatus
  createdAt: string
  messageCount: number
}

export interface SupportMessage {
  id: string
  ticketId: string
  senderId: string
  senderName: string
  content: string
  sentAt: string
  isFromStaff: boolean
}

export interface SupportTicketDetail {
  id: string
  creatorId: string
  creatorRole: Role
  creatorName: string
  title: string
  initialMessage: string
  category: SupportCategory
  status: SupportTicketStatus
  createdAt: string
  resolvedAt: string | null
  messages: SupportMessage[]
}

export interface SupportAnalytics {
  totalTickets: number
  categoryBreakdown: { category: SupportCategory; label: string; count: number; percentage: number }[]
  statusBreakdown: { status: SupportTicketStatus; count: number }[]
}

export interface MarketItem {
  id: string
  name: string | null
  description: string | null
  imageUrl: string | null
  price: number
  /** Units left; null means unlimited. */
  stock: number | null
  isActive: boolean
  created: string
}

export interface MarketBalance {
  earned: number
  spent: number
  balance: number
}

export interface MarketOrder {
  id: string
  studentId: string
  studentName: string | null
  groupName: string | null
  itemId: string
  itemName: string | null
  itemImageUrl: string | null
  price: number
  status: MarketOrderStatus
  created: string
  processedAt: string | null
}
