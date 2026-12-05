import { Store } from 'lucide-react'
import { cn } from '@/lib/cn'
import { mediaUrl } from '@/lib/format'

export function ItemImage({ src, className }: { src: string | null | undefined; className?: string }) {
  const url = mediaUrl(src)
  return (
    <div className={cn('flex items-center justify-center overflow-hidden bg-sunken text-ink-4', className)}>
      {url ? (
        <img src={url} alt="" loading="lazy" className="size-full object-cover" onError={(event) => (event.currentTarget.style.display = 'none')} />
      ) : (
        <Store className="size-8" aria-hidden="true" />
      )}
    </div>
  )
}
