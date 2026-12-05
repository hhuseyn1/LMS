import { http } from '@/lib/http'
import type { OverdueStudent, Page, PaymentPlanType, PaymentSchedule } from '@/types/models'
import { listQuery, type ListParams } from './lists'

export interface ScheduleFromPlan {
  paymentPlanTypeId: string
  baseCoursePrice: number | null
  startDate: string
  overrideDurationMonths: number | null
  discountPercentage: number | null
  description: string | null
}

export interface ManualSchedule {
  description: string | null
  installments: { dueDate: string; amount: number; label: string | null }[]
}

export interface PlanTypeInput {
  name: string
  intervalMonths: number
  totalDurationMonths: number
  discountPercentage: number
  description: string | null
  isActive: boolean
}

export const paymentsApi = {
  schedules: (studentId: string) => http.get<PaymentSchedule[]>(`/Payments/Students/${studentId}/Schedules`),
  createManual: (studentId: string, body: ManualSchedule) =>
    http.post<PaymentSchedule>(`/Payments/Students/${studentId}/Schedules`, { body }),
  createFromPlan: (studentId: string, body: ScheduleFromPlan) =>
    http.post<PaymentSchedule>(`/Payments/Students/${studentId}/Schedules/FromPlan`, { body }),
  switchPlan: (
    studentId: string,
    scheduleId: string,
    body: { newPaymentPlanTypeId: string; newStartDate: string; discountPercentage: number | null; reason: string },
  ) => http.post<PaymentSchedule>(`/Payments/Students/${studentId}/Schedules/${scheduleId}:SwitchPlan`, { body }),
  removeSchedule: (scheduleId: string) => http.delete(`/Payments/Schedules/${scheduleId}`),

  /** Records a payment received outside the system (cash, bank transfer, card terminal). */
  markPaid: (installmentId: string, body: { paidOn: string | null; note: string | null }) =>
    http.post(`/Payments/Installments/${installmentId}:MarkPaid`, { body }),
  markUnpaid: (installmentId: string) => http.post(`/Payments/Installments/${installmentId}:MarkUnpaid`),

  freeze: (studentId: string) => http.post(`/Payments/Students/${studentId}/Freeze`),
  unfreeze: (studentId: string) => http.post(`/Payments/Students/${studentId}/Unfreeze`),

  overdue: (params: ListParams) => http.get<Page<OverdueStudent>>('/Payments/Overdue', { query: listQuery(params) }),
}

export const planTypesApi = {
  list: () => http.get<PaymentPlanType[]>('/PaymentPlanTypes'),
  create: (body: PlanTypeInput) => http.post<PaymentPlanType>('/PaymentPlanTypes', { body }),
  update: (id: string, body: PlanTypeInput) => http.put<PaymentPlanType>(`/PaymentPlanTypes/${id}`, { body }),
  remove: (id: string) => http.delete(`/PaymentPlanTypes/${id}`),
}
