const raw = import.meta.env.VITE_API_BASE_URL as string | undefined

export const API_BASE_URL = (raw ?? 'http://localhost:5001').replace(/\/+$/, '')
export const API_PREFIX = '/Api/V1.0'

/** Business constants mirrored from the API (LMS.Application AppConstants). */
export const LIMITS = {
  minMark: 1,
  maxMark: 12,
  maxPageSize: 30,
  maxGroupCapacity: 100,
  maxPhotoBytes: 5 * 1024 * 1024,
  maxAttachmentBytes: 20 * 1024 * 1024,
  minPasswordLength: 10,
  refreshWindowMinutes: 2,
  freezeOverdueDays: 10,
} as const

export const ATTACHMENT_ACCEPT = '.pdf,.doc,.docx,.xls,.xlsx,.ppt,.pptx,.txt,.zip,.rar,.jpg,.jpeg,.png,.mp4,.mp3'
