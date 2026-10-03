import { useState } from 'react'
import { Link } from 'react-router-dom'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { ImageOff, Newspaper } from 'lucide-react'
import { newsApi } from '@/api/content'
import { Button } from '@/components/ui/Button'
import { EmptyState } from '@/components/ui/EmptyState'
import { PageHeader } from '@/components/ui/PageHeader'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { Skeleton } from '@/components/ui/Skeleton'
import { formatDate } from '@/lib/dates'
import { mediaUrl } from '@/lib/format'
import type { News } from '@/types/models'
import { AudienceBadge } from './NewsManagePage'
import { t } from '@/i18n'

const STEP = 12

export function Banner({ src, className }: { src: string | null; className: string }) {
  const [failed, setFailed] = useState(false)
  const url = mediaUrl(src)
  if (!url || failed) {
    return (
      <div className={`${className} flex items-center justify-center bg-sunken text-ink-4`} aria-hidden="true">
        <ImageOff className="size-6" />
      </div>
    )
  }
  return <img src={url} alt="" className={`${className} object-cover`} onError={() => setFailed(true)} loading="lazy" />
}

function excerpt(text: string | null, max = 180) {
  if (!text) return ''
  return text.length <= max ? text : `${text.slice(0, max).trimEnd()}…`
}

export function NewsFeedPage({ audience }: { audience: 'teacher' | 'student' }) {
  const [limit, setLimit] = useState(STEP)

  const query = useQuery({
    queryKey: ['news', 'feed', audience, limit],
    placeholderData: keepPreviousData,
    queryFn: async () => {
      // Teachers see their own items as well as public ones.
      const [publicPage, teacherPage] = await Promise.all([
        newsApi.public({ skip: 0, take: limit }),
        audience === 'teacher' ? newsApi.teacher({ skip: 0, take: limit }) : Promise.resolve(null),
      ])
      const merged = new Map<string, News>()
      for (const item of [...publicPage.items, ...(teacherPage?.items ?? [])]) merged.set(item.id, item)
      const items = [...merged.values()].sort((a, b) => b.created.localeCompare(a.created))
      const more = publicPage.count > limit || (teacherPage?.count ?? 0) > limit
      return { items, more }
    },
  })

  return (
    <>
      <PageHeader title={t('News')} description={t('Announcements from the academy.')} />
      <QueryBoundary
        query={query}
        loading={
          <div className="space-y-6" role="status" aria-label={t('Loading')}>
            {[0, 1, 2].map((key) => (
              <div key={key} className="flex gap-4">
                <Skeleton className="h-24 w-40 shrink-0" />
                <div className="flex-1 space-y-2">
                  <Skeleton className="h-4 w-1/2" />
                  <Skeleton className="h-3 w-full" />
                  <Skeleton className="h-3 w-2/3" />
                </div>
              </div>
            ))}
          </div>
        }
        isEmpty={(data) => data.items.length === 0}
        empty={<EmptyState icon={Newspaper} title={t('No news yet')} description={t('Announcements will appear here.')} className="py-20" />}
      >
        {({ items, more }) => (
          <>
            <ul className="divide-y divide-line rounded-lg border border-line bg-surface">
              {items.map((item) => (
                <li key={item.id} className="relative flex gap-4 p-4 hover:bg-canvas/70 sm:p-5">
                  <Banner src={item.banner} className="h-20 w-28 shrink-0 rounded-md sm:h-24 sm:w-40" />
                  <div className="min-w-0 flex-1">
                    <div className="flex flex-wrap items-center gap-2 text-xs text-ink-3">
                      <time dateTime={item.created}>{formatDate(item.created)}</time>
                      {audience === 'teacher' && <AudienceBadge type={item.newsType} />}
                    </div>
                    <h2 className="mt-1 text-[15px] leading-snug font-semibold text-ink">
                      <Link to={`/news/${item.id}`} className="after:absolute after:inset-0 hover:text-brand-700 hover:underline">
                        {item.title}
                      </Link>
                    </h2>
                    <p className="mt-1 line-clamp-2 text-[13px] text-ink-3 max-sm:hidden">{excerpt(item.description)}</p>
                  </div>
                </li>
              ))}
            </ul>
            {more && (
              <div className="mt-5 flex justify-center">
                <Button loading={query.isFetching} onClick={() => setLimit((value) => value + STEP)}>
                  {t('Load more')}
                </Button>
              </div>
            )}
          </>
        )}
      </QueryBoundary>
    </>
  )
}
