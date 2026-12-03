import { Link } from 'react-router-dom'
import { ChevronRight, Star } from 'lucide-react'
import type { ProfileResponse } from '@/lib/types'
import { rankMeta } from '@/lib/format'
import { Avatar } from '@/components/ui/Avatar'
import { CountryFlag } from '@/components/ui/CountryFlag'
import { Card } from '@/components/ui/Card'

export function RankPill({ rank }: { rank: ProfileResponse['rank'] }) {
  const meta = rankMeta[rank]
  return (
    <span
      className="inline-flex items-center gap-1 rounded-full px-2 py-0.5 text-[10px] font-bold uppercase tracking-wide"
      style={{ color: meta.tone, backgroundColor: 'color-mix(in srgb, currentColor 12%, transparent)' }}
    >
      <Star className="h-3 w-3" />
      {meta.label}
    </span>
  )
}

export function DriverCard({ driver }: { driver: ProfileResponse }) {
  return (
    <Link to={`/drivers/${driver.id}`} className="group block h-full">
      <Card hover className="flex h-full flex-col">
        <div className="flex items-center gap-3">
          <Avatar src={driver.avatarUrl} name={driver.fullName || driver.nickName} size="lg" />
          <div className="min-w-0">
            <div className="flex items-center gap-2">
              <h3 className="truncate text-lg font-semibold group-hover:text-[var(--accent)]">
                {driver.fullName || driver.nickName}
              </h3>
              <CountryFlag code={driver.country} />
            </div>
            <p className="truncate text-sm text-[var(--muted)]">@{driver.nickName}</p>
            <div className="mt-1.5">
              <RankPill rank={driver.rank} />
            </div>
          </div>
        </div>

        <div className="mt-5 grid grid-cols-3 gap-2 text-center">
          <div className="rounded-xl border border-[var(--border)] bg-[var(--bg-input)]/60 px-2 py-2">
            <p className="font-display text-base font-bold">{driver.rating}</p>
            <p className="text-[10px] uppercase tracking-wide text-[var(--muted)]">Elo</p>
          </div>
          <div className="rounded-xl border border-[var(--border)] bg-[var(--bg-input)]/60 px-2 py-2">
            <p className="font-display text-base font-bold">{driver.racesCount}</p>
            <p className="text-[10px] uppercase tracking-wide text-[var(--muted)]">Гонок</p>
          </div>
          <div className="rounded-xl border border-[var(--border)] bg-[var(--bg-input)]/60 px-2 py-2">
            <p className="font-display text-base font-bold">{driver.winsCount}</p>
            <p className="text-[10px] uppercase tracking-wide text-[var(--muted)]">Побед</p>
          </div>
        </div>

        <div className="mt-auto flex items-center justify-between pt-5 text-sm font-semibold text-[var(--accent)]">
          <span>Профиль пилота</span>
          <ChevronRight className="h-4 w-4 transition-transform group-hover:translate-x-1" />
        </div>
      </Card>
    </Link>
  )
}

export function DriverRow({
  driver,
  index,
}: {
  driver: ProfileResponse
  index?: number
}) {
  return (
    <Link
      to={`/drivers/${driver.id}`}
      className="group flex items-center gap-3 rounded-xl border border-transparent px-3 py-2.5 transition-colors hover:border-[var(--border)] hover:bg-[var(--bg-card-hover)]"
    >
      {typeof index === 'number' && (
        <span className="w-6 shrink-0 text-center font-display text-sm font-bold text-[var(--muted)]">
          {index}
        </span>
      )}
      <Avatar src={driver.avatarUrl} name={driver.fullName || driver.nickName} size="sm" />
      <div className="min-w-0 flex-1">
        <p className="flex items-center gap-1.5 truncate text-sm font-semibold group-hover:text-[var(--accent)]">
          {driver.fullName || driver.nickName}
          <CountryFlag code={driver.country} />
        </p>
        <p className="truncate text-xs text-[var(--muted)]">@{driver.nickName}</p>
      </div>
      <div className="hidden text-right sm:block">
        <p className="text-xs text-[var(--muted)]">{driver.racesCount} гонок</p>
        <p className="text-xs text-[var(--muted)]">{driver.winsCount} побед</p>
      </div>
      <span className="w-14 text-right font-display text-sm font-bold">{driver.rating}</span>
      <ChevronRight className="h-4 w-4 shrink-0 text-[var(--muted)] transition-transform group-hover:translate-x-0.5" />
    </Link>
  )
}
