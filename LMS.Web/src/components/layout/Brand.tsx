import { Link } from 'react-router-dom'

export function BrandMark({ className = 'size-8' }: { className?: string }) {
  return (
    <svg viewBox="0 0 32 32" className={className} aria-hidden="true">
      <rect width="32" height="32" rx="7" fill="var(--color-brand-600)" />
      <path d="M8 21.5V10.5l8-3.5 8 3.5v11l-8 3.5z" fill="none" stroke="#fff" strokeWidth="2" strokeLinejoin="round" />
      <path d="M16 7v18M8 10.5l8 3.5 8-3.5" fill="none" stroke="#fff" strokeWidth="2" strokeLinejoin="round" />
    </svg>
  )
}

export function Brand() {
  return (
    <Link to="/dashboard" className="flex items-center gap-2.5 rounded-md outline-offset-4">
      <BrandMark />
      <span className="text-[15px] font-semibold tracking-tight text-ink">LMS</span>
    </Link>
  )
}
