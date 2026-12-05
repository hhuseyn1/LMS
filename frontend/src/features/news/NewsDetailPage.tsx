import { useState } from 'react'
import { useNavigate, useParams } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { Pencil, Trash2 } from 'lucide-react'
import { newsApi } from '@/api/content'
import { Button } from '@/components/ui/Button'
import { useConfirm } from '@/components/ui/ConfirmProvider'
import { PageHeader } from '@/components/ui/PageHeader'
import { QueryBoundary } from '@/components/ui/QueryBoundary'
import { useRole } from '@/features/auth/AuthProvider'
import { STAFF } from '@/features/auth/guards'
import { useAppMutation } from '@/hooks/useAppMutation'
import { formatDate } from '@/lib/dates'
import { NewsType } from '@/types/enums'
import { NewsDialog } from './NewsDialog'
import { Banner } from './NewsFeedPage'
import { AudienceBadge } from './NewsManagePage'
import { t } from '@/i18n'

export default function NewsDetailPage() {
  const { newsId = '' } = useParams()
  const navigate = useNavigate()
  const confirm = useConfirm()
  const role = useRole()
  const isStaff = STAFF.includes(role)
  const [editing, setEditing] = useState(false)

  const query = useQuery({ queryKey: ['news', 'detail', newsId], queryFn: () => newsApi.get(newsId) })
  const remove = useAppMutation(() => newsApi.remove(newsId), {
    success: t('News item deleted.'),
    invalidate: [['news']],
    onSuccess: () => navigate('/news', { replace: true }),
  })

  return (
    <QueryBoundary query={query}>
      {(news) => (
        <>
          <PageHeader
            breadcrumbs={[{ label: t('News'), to: '/news' }, { label: news.title ?? t('News item') }]}
            title={news.title ?? t('News item')}
            description={formatDate(news.created)}
            meta={isStaff || news.newsType === NewsType.Teacher ? <AudienceBadge type={news.newsType} /> : undefined}
            actions={
              isStaff && (
                <>
                  <Button icon={<Pencil className="size-4" />} onClick={() => setEditing(true)}>
                    {t('Edit')}
                  </Button>
                  <Button
                    variant="danger-outline"
                    icon={<Trash2 className="size-4" />}
                    loading={remove.isPending}
                    onClick={async () => {
                      const ok = await confirm({
                        title: t('Delete news item?'),
                        message: (
                          <>
                            <strong>{news.title}</strong> {t('will be removed for everyone. This cannot be undone.')}
                          </>
                        ),
                        confirmLabel: t('Delete'),
                        tone: 'danger',
                      })
                      if (ok) remove.mutate()
                    }}
                  >
                    {t('Delete')}
                  </Button>
                </>
              )
            }
          />
          <article className="max-w-3xl">
            {news.banner && <Banner src={news.banner} className="mb-6 aspect-[16/7] w-full rounded-lg" />}
            <div className="text-[15px] leading-7 whitespace-pre-wrap text-ink-2">{news.description}</div>
          </article>
          <NewsDialog target={editing ? news : null} onClose={() => setEditing(false)} />
        </>
      )}
    </QueryBoundary>
  )
}
