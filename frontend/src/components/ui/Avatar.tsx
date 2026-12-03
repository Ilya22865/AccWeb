import { useState } from 'react'
import { cn } from '@/lib/utils'
import { initials } from '@/lib/format'

interface AvatarProps {
  src?: string | null
  name?: string | null
  size?: 'xs' | 'sm' | 'md' | 'lg' | 'xl'
  className?: string
  rounded?: 'xl' | 'full'
}

const sizes = {
  xs: 'h-7 w-7 text-[10px]',
  sm: 'h-9 w-9 text-xs',
  md: 'h-11 w-11 text-sm',
  lg: 'h-16 w-16 text-lg',
  xl: 'h-24 w-24 text-2xl',
}

export function Avatar({ src, name, size = 'md', className, rounded = 'xl' }: AvatarProps) {
  const [failed, setFailed] = useState(false)
  const showImage = Boolean(src) && !failed

  return (
    <div
      className={cn(
        'relative flex shrink-0 items-center justify-center overflow-hidden border border-[var(--border)] bg-gradient-to-br from-[var(--bg-card-hover)] to-[var(--bg-input)] font-bold text-[var(--text-secondary)]',
        rounded === 'full' ? 'rounded-full' : 'rounded-xl',
        sizes[size],
        className
      )}
    >
      {showImage ? (
        <img
          src={src ?? ''}
          alt={name ?? 'Аватар'}
          loading="lazy"
          onError={() => setFailed(true)}
          className="h-full w-full object-cover"
        />
      ) : (
        <span>{initials(name)}</span>
      )}
    </div>
  )
}
