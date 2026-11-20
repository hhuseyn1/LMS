import { Link } from 'react-router-dom'
import { cn } from '@/lib/cn'

/** The open-logbook mark on an indigo tile. */
export function BrandMark({ className = 'size-9' }: { className?: string }) {
  return (
    <svg viewBox="0 0 34 34" className={className} aria-hidden="true">
      <rect width="34" height="34" rx="9" fill="var(--color-accent)" />
      <g transform="translate(8 8)" fill="none" stroke="#fff" strokeWidth="1.6" strokeLinecap="round" strokeLinejoin="round">
        <path d="M3 3h8.25A2.25 2.25 0 0 1 13.5 5.25V15H5.25A2.25 2.25 0 0 1 3 12.75z" />
        <path d="M6 6h4.5M6 9h4.5" />
      </g>
    </svg>
  )
}

export function Wordmark({ className }: { className?: string }) {
  return <span className={cn('font-display text-xl font-bold tracking-[-0.01em]', className)}>Logbook</span>
}

/** Logo and wordmark. `tone="dark"` is for the navy navigation rail. */
export function Brand({ tone = 'light' }: { tone?: 'light' | 'dark' }) {
  return (
    <Link to="/dashboard" className="flex items-center gap-2.5 rounded-md outline-offset-4">
      <BrandMark />
      <Wordmark className={tone === 'dark' ? 'text-white' : 'text-ink'} />
    </Link>
  )
}
