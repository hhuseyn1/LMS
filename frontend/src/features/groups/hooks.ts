import { useQuery } from '@tanstack/react-query'
import { groupsApi, roomsApi } from '@/api/groups'
import { coursesApi, facultiesApi } from '@/api/content'
import { teachersApi } from '@/api/people'
import type { Teacher } from '@/types/models'
import { t } from '@/i18n'

/** Every teacher, paging through the API (it serves at most 30 at a time). */
export function useAllTeachers(enabled = true) {
  return useQuery({
    queryKey: ['teachers', 'all'],
    enabled,
    staleTime: 60_000,
    queryFn: async () => {
      const all: Teacher[] = []
      for (let skip = 0; ; skip += 30) {
        const page = await teachersApi.list({ skip, take: 30, orderBy: 'Surname' })
        all.push(...page.items)
        if (all.length >= page.count || page.items.length === 0) break
      }
      return all
    },
  })
}

export function useRooms(enabled = true) {
  return useQuery({ queryKey: ['rooms'], queryFn: roomsApi.list, enabled })
}

export function useFaculties(enabled = true) {
  return useQuery({ queryKey: ['faculties', 'all'], queryFn: facultiesApi.all, enabled })
}

export function useCourses(enabled = true) {
  return useQuery({ queryKey: ['courses'], queryFn: coursesApi.list, enabled })
}

/** `{ id, label }` for the SearchSelect's current value, so a preselected group shows its name. */
export function useGroupOption(groupId: string) {
  const query = useQuery({
    queryKey: ['groups', 'detail', groupId],
    queryFn: () => groupsApi.get(groupId),
    enabled: Boolean(groupId),
    staleTime: 60_000,
  })
  return groupId ? { id: groupId, label: query.data?.name ?? t('Loading…') } : null
}
