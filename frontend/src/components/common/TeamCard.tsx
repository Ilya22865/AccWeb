import { Link } from 'react-router-dom'
import { ChevronRight, Shield, Star, Trophy } from 'lucide-react'
import type { TeamResponse } from '@/lib/types'
import { Avatar } from '@/components/ui/Avatar'
import { Card } from '@/components/ui/Card'

export function TeamCard({ team }: { team: TeamResponse }) {
  return (
    <Link to={`/teams/${team.id}`} className="group block h-full">
      <Card hover className="flex h-full flex-col">
        <div className="flex items-center gap-3">
          <Avatar src={team.avatarUrl} name={team.name} size="lg" />
          <div className="min-w-0">
            <p className="font-mono text-xs font-bold uppercase tracking-[0.16em] text-[var(--accent)]">
              [{team.tag}]
            </p>
            <h3 className="truncate text-lg font-semibold group-hover:text-[var(--accent)]">
              {team.name}
            </h3>
          </div>
        </div>

        <div className="mt-5 grid grid-cols-2 gap-3">
          <div className="rounded-xl border border-[var(--border)] bg-[var(--bg-input)]/60 px-3 py-2.5">
            <p className="flex items-center gap-1.5 text-[10px] font-bold uppercase tracking-wide text-[var(--muted)]">
              <Star className="h-3 w-3" /> Рейтинг
            </p>
            <p className="mt-1 font-display text-lg font-bold">{Math.round(team.averageRating)}</p>
          </div>
          <div className="rounded-xl border border-[var(--border)] bg-[var(--bg-input)]/60 px-3 py-2.5">
            <p className="flex items-center gap-1.5 text-[10px] font-bold uppercase tracking-wide text-[var(--muted)]">
              <Trophy className="h-3 w-3" /> Гонок
            </p>
            <p className="mt-1 font-display text-lg font-bold">{team.racesCount}</p>
          </div>
        </div>

        <div className="mt-auto flex items-center justify-between pt-5 text-sm font-semibold text-[var(--accent)]">
          <span className="inline-flex items-center gap-1.5">
            <Shield className="h-4 w-4" />
            Состав и заявки
          </span>
          <ChevronRight className="h-4 w-4 transition-transform group-hover:translate-x-1" />
        </div>
      </Card>
    </Link>
  )
}
