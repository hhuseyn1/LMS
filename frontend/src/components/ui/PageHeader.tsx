import type { ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { ChevronRight } from 'lucide-react'
import { t } from '@/i18n'

export interface Crumb {
  label: string
  to?: string
}

interface PageHeaderProps {
  title: string
  /** Small line above the title, such as the date or the page's area. */
  eyebrow?: ReactNode
  description?: ReactNode
  breadcrumbs?: Crumb[]
  /** Badges or status shown beside the title. */
  meta?: ReactNode
  actions?: ReactNode
}

export function PageHeader({ title, eyebrow, description, breadcrumbs, meta, actions }: PageHeaderProps) {
  return (
    <header className="mb-6">
      {breadcrumbs && breadcrumbs.length > 0 && (
        <nav aria-label={t('Breadcrumb')} className="mb-2">
          <ol className="flex flex-wrap items-center gap-1 text-[13px] text-ink-3">
            {breadcrumbs.map((crumb, index) => (
              <li key={`${crumb.label}-${index}`} className="flex items-center gap-1">
                {index > 0 && <ChevronRight className="size-3.5 text-ink-4" aria-hidden="true" />}
                {crumb.to ? (
                  <Link to={crumb.to} className="rounded-xs hover:text-ink hover:underline">
                    {crumb.label}
                  </Link>
                ) : (
                  <span aria-current="page" className="text-ink-2">
                    {crumb.label}
                  </span>
                )}
              </li>
            ))}
          </ol>
        </nav>
      )}
      <div className="flex flex-col gap-4 sm:flex-row sm:items-end sm:justify-between">
        <div className="min-w-0">
          {eyebrow && <p className="mb-1 text-sm text-ink-3">{eyebrow}</p>}
          <div className="flex flex-wrap items-center gap-x-3 gap-y-1.5">
            <h1 className="text-[26px] leading-tight font-bold text-ink sm:text-[32px]">{title}</h1>
            {meta}
          </div>
          {description && <p className="mt-1.5 max-w-2xl text-sm text-ink-3">{description}</p>}
        </div>
        {actions && <div className="flex shrink-0 flex-wrap items-center gap-2">{actions}</div>}
      </div>
    </header>
  )
}
