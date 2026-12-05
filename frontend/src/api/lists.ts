import type { Query } from '@/lib/http'

/** Server-side list parameters shared by every paged endpoint. */
export interface ListParams {
  skip?: number
  take?: number
  filterBy?: string
  filterValue?: string
  orderBy?: string
  isDescending?: boolean
}

export function listQuery(params: ListParams): Query {
  const query: Query = { skip: params.skip ?? 0, take: params.take ?? 15 }
  if (params.filterBy && params.filterValue?.trim()) {
    query.filterBy = params.filterBy
    query.filterValue = params.filterValue.trim()
  }
  if (params.orderBy) {
    query.orderBy = params.orderBy
    query.isDescending = params.isDescending ?? false
  }
  return query
}
