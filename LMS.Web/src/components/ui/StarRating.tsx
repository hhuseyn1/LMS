import { Star } from 'lucide-react'
import { cn } from '@/lib/cn'
import { t } from '@/i18n'

export function StarDisplay({ value, className }: { value: number; className?: string }) {
  return (
    <span className={cn('inline-flex items-center gap-0.5', className)} role="img" aria-label={t('{{value}} out of 5 stars', { value: value.toFixed(1) })}>
      {[1, 2, 3, 4, 5].map((star) => (
        <Star
          key={star}
          className={cn('size-3.5', star <= Math.round(value) ? 'fill-star text-star' : 'text-line-strong')}
          aria-hidden="true"
        />
      ))}
    </span>
  )
}

export function StarInput({ value, onChange }: { value: number; onChange: (value: number) => void }) {
  return (
    <div role="radiogroup" aria-label={t('Rating')} className="flex gap-1">
      {[1, 2, 3, 4, 5].map((star) => (
        <button
          key={star}
          type="button"
          role="radio"
          aria-checked={value === star}
          aria-label={`${star} ${star === 1 ? 'star' : 'stars'}`}
          onClick={() => onChange(star)}
          className="flex size-10 items-center justify-center rounded-md hover:bg-sunken"
        >
          <Star className={cn('size-6', star <= value ? 'fill-star text-star' : 'text-line-strong')} />
        </button>
      ))}
    </div>
  )
}
