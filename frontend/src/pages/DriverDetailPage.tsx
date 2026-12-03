import { Link, useParams } from 'react-router-dom'
import {
  ArrowLeft,
  CalendarDays,
  Flag,
  Gauge,
  Medal,
  Star,
  Trophy,
} from 'lucide-react'
import { driversApi } from '@/lib/api'
import { formatDate, positionLabel, rankMeta, signed } from '@/lib/format'
import { useApi } from '@/hooks/useApi'
import { useAuth } from '@/context/AuthContext'
import { Avatar } from '@/components/ui/Avatar'
import { CountryFlag } from '@/components/ui/CountryFlag'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { PageLoader, Skeleton } from '@/components/ui/Loading'
import { StatCard } from '@/components/ui/StatCard'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorState } from '@/components/common/ErrorState'
import { RankPill } from '@/components/common/DriverCard'

export function DriverDetailPage() {
  const { driverId } = useParams()
  const id = Number(driverId)
  const { isAuthenticated } = useAuth()

  const profile = useApi(() => driversApi.byId(id), [id])
  const rating = useApi(() => driversApi.rating(id), [id])
  const history = useApi(() => driversApi.ratingHistory(id, 1, 20), [id])
  const me = useApi(async () => {
    if (!isAuthenticated) return null
    try {
      return await driversApi.me()
    } catch {
      return null
    }
  }, [isAuthenticated])

  if (profile.loading) return <PageLoader label="Загружаем профиль…" />
  if (profile.error) {
    return (
      <div className="container py-10">
        <ErrorState error={profile.error} onRetry={profile.reload} title="Пилот не найден" />
      </div>
    )
  }
  if (!profile.data) return null

  const driver = profile.data
  const isMe = Boolean(me.data && me.data.id === driver.id)

  return (
    <div className="container py-8 sm:py-10">
      <Link
        to="/drivers"
        className="mb-5 inline-flex items-center gap-1.5 text-sm font-semibold text-[var(--muted)] transition-colors hover:text-[var(--text)]"
      >
        <ArrowLeft className="h-4 w-4" /> Все пилоты
      </Link>

      <div className="relative overflow-hidden rounded-2xl border border-[var(--border)] bg-[var(--bg-card)] p-5 sm:p-7">
        <div className="absolute inset-x-0 top-0 h-0.5 bg-gradient-to-r from-[var(--accent)] via-[var(--accent-2)] to-transparent" />
        <div className="flex flex-wrap items-center justify-between gap-5">
          <div className="flex min-w-0 items-center gap-4">
            <Avatar
              src={driver.avatarUrl}
              name={driver.fullName || driver.nickName}
              size="xl"
            />
            <div className="min-w-0">
              <div className="flex flex-wrap items-center gap-2">
                <RankPill rank={driver.rank} />
                {isMe && <Badge tone="accent">Это вы</Badge>}
              </div>
              <h1 className="mt-2 flex min-w-0 flex-wrap items-center gap-2 break-words text-3xl font-bold sm:text-4xl">
                {driver.fullName || driver.nickName}
                <CountryFlag code={driver.country} />
              </h1>
              <p className="mt-1 truncate text-sm text-[var(--muted)]">@{driver.nickName}</p>
            </div>
          </div>

          <div className="flex flex-wrap items-center gap-2">
            <div className="rounded-2xl border border-[var(--border)] bg-[var(--bg-input)] px-5 py-3 text-center">
              <p className="text-[10px] font-bold uppercase tracking-[0.16em] text-[var(--muted)]">
                Elo
              </p>
              <p className="font-display text-3xl font-bold leading-none text-[var(--accent)]">
                {driver.rating}
              </p>
            </div>
            {isMe && (
              <Link to="/profile">
                <Button variant="secondary">
                  <Gauge className="h-4 w-4" /> Мой профиль
                </Button>
              </Link>
            )}
          </div>
        </div>

      </div>

      <div className="mt-4 grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
        <StatCard label="Гонок" value={driver.racesCount} icon={Flag} />
        <StatCard label="Побед" value={driver.winsCount} icon={Trophy} />
        <StatCard label="Подиумов" value={driver.podiumsCount} icon={Medal} />
        <StatCard label="Топ-10" value={driver.topTenCount} icon={Star} />
      </div>

      <div className="mt-6 grid gap-6 lg:grid-cols-[1fr_320px]">
        <Card padding="none">
          <div className="border-b border-[var(--border)] px-5 py-4">
            <h2 className="flex items-center gap-2 text-lg font-semibold">
              <CalendarDays className="h-5 w-5 text-[var(--accent)]" /> История рейтинга
            </h2>
            <p className="mt-1 text-xs text-[var(--muted)]">
              Изменения Elo по завершённым гонкам
            </p>
          </div>

          {history.loading ? (
            <div className="space-y-2 p-4">
              {Array.from({ length: 6 }).map((_, index) => (
                <Skeleton key={index} className="h-14" />
              ))}
            </div>
          ) : (history.data?.items.length ?? 0) === 0 ? (
            <EmptyState
              icon={Trophy}
              title="Пока нет гонок"
              description="Рейтинг начнёт меняться после первого завершённого заезда."
              className="m-4 border-0"
            />
          ) : (
            <div className="divide-y divide-[var(--border)]">
              {history.data?.items.map((item) => (
                <div
                  key={item.id}
                  className="flex flex-wrap items-center gap-3 px-4 py-3.5 sm:px-5"
                >
                  <div className="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-[var(--bg-input)] font-display text-sm font-bold">
                    {item.position}
                  </div>
                  <div className="min-w-0 flex-1">
                    <Link
                      to={`/races/${item.raceId}`}
                      className="text-sm font-semibold hover:text-[var(--accent)]"
                    >
                      Гонка #{item.raceId}
                    </Link>
                    <p className="text-xs text-[var(--muted)]">
                      {positionLabel(item.position)} · {formatDate(item.createdAt)}
                    </p>
                  </div>
                  <div className="text-right">
                    <p className="font-display text-sm font-bold">
                      {item.oldRating} → {item.newRating}
                    </p>
                    <p
                      className={`text-xs font-bold ${
                        item.ratingDelta >= 0
                          ? 'text-[var(--success)]'
                          : 'text-[var(--danger)]'
                      }`}
                    >
                      {signed(item.ratingDelta)}
                    </p>
                  </div>
                </div>
              ))}
            </div>
          )}
        </Card>

        <div className="space-y-4">
          <Card>
            <h3 className="text-sm font-bold uppercase tracking-wide text-[var(--muted)]">
              Рейтинг
            </h3>
            {rating.loading ? (
              <Skeleton className="mt-4 h-24" />
            ) : rating.data ? (
              <div className="mt-4 space-y-3 text-sm">
                <div className="flex items-center justify-between">
                  <span className="text-[var(--muted)]">Текущий Elo</span>
                  <span className="font-display text-lg font-bold text-[var(--accent)]">
                    {rating.data.rating}
                  </span>
                </div>
                <div className="flex items-center justify-between">
                  <span className="text-[var(--muted)]">Ранг</span>
                  <span
                    className="font-semibold"
                    style={{ color: rankMeta[rating.data.rank].tone }}
                  >
                    {rankMeta[rating.data.rank].label}
                  </span>
                </div>
                <div className="flex items-center justify-between">
                  <span className="text-[var(--muted)]">Гонок</span>
                  <span className="font-semibold">{rating.data.racesCount}</span>
                </div>
                <div className="flex items-center justify-between">
                  <span className="text-[var(--muted)]">Побед</span>
                  <span className="font-semibold">{rating.data.winsCount}</span>
                </div>
              </div>
            ) : (
              <p className="mt-4 text-sm text-[var(--muted)]">Нет данных.</p>
            )}
          </Card>

          <Card>
            <h3 className="text-sm font-bold uppercase tracking-wide text-[var(--muted)]">
              Как считается Elo
            </h3>
            <p className="mt-3 text-sm leading-relaxed text-[var(--muted)]">
              После финиша рейтинг каждого пилота пересчитывается относительно силы
              соперников. Победа над сильным составом даёт больше очков.
            </p>
          </Card>
        </div>
      </div>
    </div>
  )
}
