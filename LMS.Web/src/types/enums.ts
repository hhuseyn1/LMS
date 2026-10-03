export const Role = { Admin: 0, Manager: 1, Student: 2, Teacher: 3 } as const
export type Role = (typeof Role)[keyof typeof Role]

export const AttendanceStatus = { Present: 0, Absent: 1, Late: 2, QB: 3 } as const
export type AttendanceStatus = (typeof AttendanceStatus)[keyof typeof AttendanceStatus]

export const CourseProgressStatus = { NotStarted: 0, InProgress: 1, Completed: 2, Failed: 3 } as const
export type CourseProgressStatus = (typeof CourseProgressStatus)[keyof typeof CourseProgressStatus]

export const NewsType = { Public: 0, Teacher: 1 } as const
export type NewsType = (typeof NewsType)[keyof typeof NewsType]

export const SubmissionStatus = { Pending: 0, Graded: 1, Rejected: 2 } as const
export type SubmissionStatus = (typeof SubmissionStatus)[keyof typeof SubmissionStatus]

export const MarketOrderStatus = { Pending: 0, Fulfilled: 1, Cancelled: 2 } as const
export type MarketOrderStatus = (typeof MarketOrderStatus)[keyof typeof MarketOrderStatus]

export const SupportCategory = {
  TechnicalError: 0,
  AboutTeacher: 1,
  AboutLesson: 2,
  AboutCourse: 3,
  AboutAnotherStudent: 4,
  Other: 5,
  TeacherTechnicalSupport: 6,
} as const
export type SupportCategory = (typeof SupportCategory)[keyof typeof SupportCategory]

/** Query strings use the enum names, so the ordered list doubles as the name table. */
export const SUPPORT_STATUS_NAMES = ['Open', 'InProgress', 'Resolved', 'Closed'] as const
export const SupportTicketStatus = { Open: 0, InProgress: 1, Resolved: 2, Closed: 3 } as const
export type SupportTicketStatus = (typeof SupportTicketStatus)[keyof typeof SupportTicketStatus]
