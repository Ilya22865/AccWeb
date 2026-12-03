import { useState } from 'react'
import { countryName, flagEmoji, flagUrl } from '@/lib/format'
import { cn } from '@/lib/utils'

interface CountryFlagProps {
  code?: string | null
  showName?: boolean
  className?: string
}

export function CountryFlag({ code, showName = false, className }: CountryFlagProps) {
  const [failed, setFailed] = useState(false)
  if (!code) return null

  const url = flagUrl(code)
  return (
    <span
      className={cn('inline-flex items-center gap-1.5 align-middle', className)}
      title={countryName(code)}
    >
      {url && !failed ? (
        <img
          src={url}
          alt={code.toUpperCase()}
          loading="lazy"
          onError={() => setFailed(true)}
          className="h-3 w-[18px] rounded-[2px] object-cover ring-1 ring-black/10"
        />
      ) : (
        <span className="text-xs leading-none">{flagEmoji(code)}</span>
      )}
      {showName && <span className="text-xs text-[var(--muted)]">{countryName(code)}</span>}
    </span>
  )
}
