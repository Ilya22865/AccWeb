import { Link } from 'react-router-dom'
import { ArrowRight, Flag, Shield, Trophy, Users } from 'lucide-react'
import { driversApi, racesApi, teamsApi } from '@/lib/api'
import { formatDateTime } from '@/lib/format'
import { useApi } from '@/hooks/useApi'
import { useAuth } from '@/context/AuthContext'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { PageLoader } from '@/components/ui/Loading'
import { PageHeader } from '@/components/ui/SectionHeading'
import { StatCard } from '@/components/ui/StatCard'
import { ErrorState } from '@/components/common/ErrorState'
import { RaceStatusBadge } from '@/components/common/RaceStatusBadge'

export function AdminPage() {
  const { user } = useAuth()
  const races = useApi(() => racesApi.list(1, 100, true), [])
  const drivers = useApi(() => driversApi.list(1, 1), [])
  const teams = useApi(() => teamsApi.list(1, 1), [])

  const items = races.data?.items ?? []
  const activeCount = items.filter(
    (race) =>
      race.status === 'Scheduled' ||
      race.status === 'RegistrationClosed' ||
      race.status === 'InProgress'
  ).length
  const finishedCount = items.filter((race) => race.status === 'Finished').length

  return (
    <div className="container py-8 sm:py-10">
      <PageHeader
        eyebrow="Администрирование"
        title="Админ-панель"
        description="Управление любой гонкой платформы: редактирование, старт, отмена и завершение с результатами."
        action={
          <Badge tone="info">
            <Shield className="h-3.5 w-3.5" />
            {user?.nickName ?? 'Admin'}
          </Badge>
        }
      />

      <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
        <StatCard
          label="Гонок всего"
          value={races.data?.totalCount ?? '—'}
          icon={Flag}
          hint="включая отменённые"
        />
        <StatCard
          label="Активных"
          value={races.loading ? '—' : activeCount}
          icon={Trophy}
          hint="запланированы или идут"
        />
        <StatCard
          label="Пилотов"
          value={drivers.data?.totalCount ?? '—'}
          icon={Users}
          hint="в рейтинге Elo"
        />
        <StatCard
          label="Команд"
          value={teams.data?.totalCount ?? '—'}
          icon={Shield}
          hint="активные составы"
        />
      </div>

      <Card padding="none" className="mt-6">
        <div className="flex flex-wrap items-center justify-between gap-3 border-b border-[var(--border)] px-4 py-4 sm:px-5">
          <div>
            <h2 className="flex items-center gap-2 text-lg font-semibold">
              <Flag className="h-5 w-5 text-[var(--accent)]" /> Все гонки
            </h2>
            <p className="mt-1 text-xs text-[var(--muted)]">
              Показаны последние {Math.min(items.length, 100)} из {races.data?.totalCount ?? 0}.
              Завершено: {finishedCount}.
            </p>
          </div>
          <Link to="/races">
            <Button variant="secondary" size="sm">
              Календарь <ArrowRight className="h-4 w-4" />
            </Button>
          </Link>
        </div>

        {races.loading ? (
          <PageLoader label="Загружаем гонки…" />
        ) : races.error ? (
          <div className="p-4">
            <ErrorState error={races.error} onRetry={races.reload} />
          </div>
        ) : items.length === 0 ? (
          <p className="px-5 py-10 text-center text-sm text-[var(--muted)]">
            Гонок пока нет. Создайте первую в разделе «Гонки».
          </p>
        ) : (
          <div className="divide-y divide-[var(--border)]">
            {items.map((race) => (
              <div
                key={race.id}
                className="flex flex-wrap items-center gap-3 px-4 py-3.5 sm:px-5"
              >
                <RaceStatusBadge status={race.status} />
                <div className="min-w-0 flex-1">
                  <Link
                    to={`/races/${race.id}`}
                    className="block truncate text-sm font-semibold hover:text-[var(--accent)]"
                  >
                    #{race.id} · {race.name}
                  </Link>
                  <p className="truncate text-xs text-[var(--muted)]">
                    {formatDateTime(race.startsAt)} · создатель Auth #{race.createdByAuthUserId}
                  </p>
                </div>
                <Link to={`/races/${race.id}`} className="shrink-0">
                  <Button size="sm" variant="secondary">
                    Управлять <ArrowRight className="h-4 w-4" />
                  </Button>
                </Link>
              </div>
            ))}
          </div>
        )}
      </Card>

      <Card className="mt-4 border-[var(--info)]/25 bg-[var(--info-soft)]">
        <p className="text-sm leading-relaxed text-[var(--text-secondary)]">
          <strong className="text-[var(--text)]">Как это работает.</strong> Администратор
          определяется по SteamID из <code>ADMIN_STEAM_IDS</code> при входе. Роль приходит в
          токене, поэтому после изменения списка нужно перелогиниться. На странице любой гонки
          админу доступны кнопки «Изменить», «Начать», «Отменить» и «Завершить».
        </p>
      </Card>
    </div>
  )
}
