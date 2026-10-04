import { ApiError, http } from '@/lib/http'
import type { SelfInfo, Tokens, UserProfile } from '@/types/models'

export const FROZEN_MESSAGE =
  'Your account is frozen because of overdue payments. Please settle your balance or contact the office.'

export interface ProfileUpdate {
  name?: string
  surname?: string
  patronymic?: string | null
  phoneNumber?: string | null
}

export const authApi = {
  async login(email: string, password: string): Promise<Tokens> {
    try {
      return await http.post<Tokens>('/Login', { body: { email, password }, auth: false })
    } catch (error) {
      if (error instanceof ApiError && error.status === 403) throw new ApiError(FROZEN_MESSAGE, 403)
      throw error
    }
  },

  logout: () => http.post('/Logout'),
  self: () => http.get<SelfInfo>('/Self'),
  profile: () => http.get<UserProfile>('/Self/Profile'),
  updateProfile: (body: ProfileUpdate) => http.patch('/Self/Profile', { body }),
  updateTeacherProfile: (body: Pick<ProfileUpdate, 'patronymic' | 'phoneNumber'>) => http.patch('/Teachers/Profile', { body }),

  uploadPhoto(file: File) {
    const form = new FormData()
    form.append('photo', file, file.name)
    return http.post('/Self/Profile/Photo:Upload', { form })
  },
  removePhoto: () => http.delete('/Self/Profile/Photo:Remove'),
  changePassword: (body: { currentPassword: string; newPassword: string }) => http.post('/Self/Password:Change', { body }),

  resetPassword: (userId: string, newPassword: string) =>
    http.post(`/${userId}:Reset-password`, { body: { newPassword } }),
}
