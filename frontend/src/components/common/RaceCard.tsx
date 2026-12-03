import { Link } from 'react-router-dom'
import { CalendarDays, ChevronRight, Flag, MapPin, Timer } from 'lucide-react'
import type { RaceResponse } from '@/lib/types'
import { formatDateTime, plural, timeUntil } from '@/lib/format'
import { RaceStatusBadge } from '@/components/common/RaceStatusBadge'
import { Card } from '@/components/ui/Card'

export function RaceCard({ race }: { race: RaceResponse }) {
  return (
    <Link to={`/races/${race.id}`} className="group block h-full">
      <Card hover className="relative flex h-full flex-col overflow-hidden">
        <div className="absolute inset-x-0 top-0 h-0.5 bg-gradient-to-r from-[var(--accent)] via-[var(--accent)]/40 to-transparent opacity-60" />
        <div className="flex items-start justify-between gap-3">
          <div className="min-w-0">
            <p className="text-[11px] font-bold uppercase tracking-[0.18em] text-[var(--muted)]">
              #{race.id} · {race.laps > 0 ? `${race.laps} ${plural(race.laps, 'круг', 'круга', 'кругов')}` : 'Гонка'}
            </p>
            <h3 className="mt-1.5 truncate text-lg font-semibold group-hover:text-[var(--accent)]">
              {race.name}
            </h3>
          </div>
          <RaceStatusBadge status={race.status} />
        </div>

        <div className="mt-4 space-y-2 text-sm text-[var(--text-secondary)]">
          <div className="flex items-center gap-2">
            <MapPin className="h-4 w-4 shrink-0 text-[var(--muted)]" />
            <span className="truncate">{race.track || 'Трасса не указана'}</span>
          </div>
          <div className="flex items-center gap-2">
            <CalendarDays className="h-4 w-4 shrink-0 text-[var(--muted)]" />
            <span>{formatDateTime(race.startsAt)}</span>
          </div>
          <div className="flex items-center gap-2">
            <Timer className="h-4 w-4 shrink-0 text-[var(--muted)]" />
            <span>{timeUntil(race.startsAt)}</span>
          </div>
        </div>

        {race.description && (
          <p className="mt-4 line-clamp-2 text-sm text-[var(--muted)]">{race.description}</p>
        )}

        <div className="mt-auto flex items-center justify-between pt-5 text-sm font-semibold text-[var(--accent)]">
          <span className="inline-flex items-center gap-1.5">
            <Flag className="h-4 w-4" />
            Открыть гонку
          </span>
          <ChevronRight className="h-4 w-4 transition-transform group-hover:translate-x-1" />
        </div>
      </Card>
    </Link>
  )
}
