import { Link } from 'react-router-dom'
import {
  ArrowRight,
  CalendarDays,
  CheckCircle2,
  Flag,
  Gauge,
  MapPin,
  Sparkles,
  Trophy,
  Users,
  Zap,
} from 'lucide-react'
import { useAuth } from '@/context/AuthContext'
import { driversApi, racesApi, teamsApi } from '@/lib/api'
import { formatDateTime, plural, timeUntil } from '@/lib/format'
import { useApi } from '@/hooks/useApi'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { Skeleton } from '@/components/ui/Loading'
import { StatCard } from '@/components/ui/StatCard'
import { SectionHeading } from '@/components/ui/SectionHeading'
import { RaceCard } from '@/components/common/RaceCard'
import { DriverRow } from '@/components/common/DriverCard'
import { RaceStatusBadge } from '@/components/common/RaceStatusBadge'

export function HomePage() {
  const { isAuthenticated, loginWithSteam } = useAuth()
  const races = useApi(() => racesApi.list(1, 6, false), [])
  const teams = useApi(() => teamsApi.list(1, 6), [])
  const drivers = useApi(() => driversApi.list(1, 8), [])

  const upcoming =
    races.data?.items.filter(
      (race) => race.status === 'Scheduled' || race.status === 'RegistrationClosed' || race.status === 'InProgress'
    ) ?? []
  const nextRace = upcoming[0] ?? races.data?.items[0] ?? null
  const topTeams = [...(teams.data?.items ?? [])].sort(
    (a, b) => b.averageRating - a.averageRating
  )

  return (
    <div>
      <section className="relative overflow-hidden border-b border-[var(--border)]">
        <div className="hero-glow left-1/4 top-0 h-72 w-72 bg-[var(--accent)]/20" />
        <div className="hero-glow bottom-0 right-1/4 h-80 w-80 bg-[var(--accent-2)]/10" />
        <div className="container relative grid gap-12 py-16 lg:grid-cols-[1.15fr_0.85fr] lg:items-center lg:py-24">
          <div>
            <div className="inline-flex items-center gap-2 rounded-full border border-[var(--accent)]/25 bg-[var(--accent-soft)] px-3 py-1.5 text-xs font-bold uppercase tracking-[0.14em] text-[var(--accent)]">
              <Sparkles className="h-3.5 w-3.5" />
              Сезон 2026 · открыта регистрация
            </div>
            <h1 className="mt-6 text-balance font-display text-4xl font-bold leading-[1.05] sm:text-5xl lg:text-6xl">
              Гоняй. Собирай команду.
              <br />
              <span className="gradient-text">Поднимай Elo.</span>
            </h1>
            <p className="mt-5 max-w-xl text-base leading-relaxed text-[var(--text-secondary)] sm:text-lg">
              ApexGrid — это календарь гонок, заявки экипажей, результаты и живой рейтинг
              пилотов. Всё, что нужно любительской лиге, без таблиц в мессенджерах.
            </p>

            <div className="mt-8 flex flex-wrap items-center gap-3">
              <Link to="/races">
                <Button size="lg">
                  Смотреть гонки
                  <ArrowRight className="h-4 w-4" />
                </Button>
              </Link>
              {isAuthenticated ? (
                <Link to="/teams">
                  <Button size="lg" variant="secondary">
                    <Users className="h-4 w-4" />
                    Моя команда
                  </Button>
                </Link>
              ) : (
                <Button size="lg" variant="secondary" onClick={() => loginWithSteam('/')}>
                  <Gauge className="h-4 w-4" />
                  Войти через Steam
                </Button>
              )}
            </div>

            <div className="mt-8 flex flex-wrap gap-x-6 gap-y-2 text-sm text-[var(--muted)]">
              <span className="inline-flex items-center gap-2">
                <CheckCircle2 className="h-4 w-4 text-[var(--accent)]" /> Steam OpenID
              </span>
              <span className="inline-flex items-center gap-2">
                <CheckCircle2 className="h-4 w-4 text-[var(--accent)]" /> Рейтинг Elo
              </span>
              <span className="inline-flex items-center gap-2">
                <CheckCircle2 className="h-4 w-4 text-[var(--accent)]" /> До 2 машин на гонку
              </span>
            </div>
          </div>

          <div className="relative">
            <div className="absolute -inset-3 rounded-3xl bg-gradient-to-br from-[var(--accent)]/10 to-transparent blur-2xl" />
            <Card className="relative overflow-hidden" padding="none">
              <div className="flex items-center justify-between border-b border-[var(--border)] px-5 py-4">
                <p className="text-[11px] font-bold uppercase tracking-[0.18em] text-[var(--muted)]">
                  Ближайшая гонка
                </p>
                {nextRace ? <RaceStatusBadge status={nextRace.status} /> : <Skeleton className="h-6 w-28" />}
              </div>
              {nextRace ? (
                <div className="p-5">
                  <p className="text-xs font-semibold text-[var(--accent)]">#{nextRace.id}</p>
                  <h2 className="mt-1 text-2xl font-bold">{nextRace.name}</h2>
                  <div className="mt-4 space-y-2.5 text-sm text-[var(--text-secondary)]">
                    <p className="flex items-center gap-2">
                      <MapPin className="h-4 w-4 text-[var(--muted)]" />
                      {nextRace.track || 'Трасса не указана'}
                    </p>
                    <p className="flex items-center gap-2">
                      <CalendarDays className="h-4 w-4 text-[var(--muted)]" />
                      {formatDateTime(nextRace.startsAt)}
                    </p>
                    <p className="flex items-center gap-2">
                      <Flag className="h-4 w-4 text-[var(--muted)]" />
                      {nextRace.laps > 0
                        ? `${nextRace.laps} ${plural(nextRace.laps, 'круг', 'круга', 'кругов')}`
                        : 'Дистанция уточняется'}
                    </p>
                  </div>
                  <div className="mt-5 flex items-center justify-between rounded-xl border border-[var(--border)] bg-[var(--bg-input)] px-4 py-3">
                    <div>
                      <p className="text-[10px] font-bold uppercase tracking-wide text-[var(--muted)]">
                        До старта
                      </p>
                      <p className="mt-0.5 text-sm font-semibold">{timeUntil(nextRace.startsAt)}</p>
                    </div>
                    <Link to={`/races/${nextRace.id}`}>
                      <Button size="sm">
                        Открыть
                        <ArrowRight className="h-4 w-4" />
                      </Button>
                    </Link>
                  </div>
                </div>
              ) : (
                <div className="space-y-3 p-5">
                  <Skeleton className="h-7 w-3/4" />
                  <Skeleton className="h-4 w-1/2" />
                  <Skeleton className="h-4 w-2/3" />
                  <Skeleton className="mt-4 h-16 w-full" />
                </div>
              )}
            </Card>
          </div>
        </div>
      </section>

      <section className="container -mt-8 relative z-10">
        <div className="grid gap-3 sm:grid-cols-3">
          <StatCard
            label="Гонок в календаре"
            value={races.data?.totalCount ?? '—'}
            icon={Flag}
            hint="включая завершённые"
          />
          <StatCard
            label="Команд"
            value={teams.data?.totalCount ?? '—'}
            icon={Users}
            hint="активные составы"
          />
          <StatCard
            label="Пилотов"
            value={drivers.data?.totalCount ?? '—'}
            icon={Trophy}
            hint="в рейтинге Elo"
          />
        </div>
      </section>

      <section className="container section">
        <SectionHeading
          eyebrow="Календарь"
          title="Ближайшие гонки"
          description="Регистрация открывается автоматически, заявки подаёт владелец команды."
          action={
            <Link to="/races">
              <Button variant="secondary" size="sm">
                Все гонки <ArrowRight className="h-4 w-4" />
              </Button>
            </Link>
          }
        />
        {races.loading ? (
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
            {Array.from({ length: 3 }).map((_, index) => (
              <Skeleton key={index} className="h-64" />
            ))}
          </div>
        ) : upcoming.length > 0 ? (
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
            {upcoming.slice(0, 6).map((race) => (
              <RaceCard key={race.id} race={race} />
            ))}
          </div>
        ) : (
          <Card className="text-center text-sm text-[var(--muted)]">
            Пока нет запланированных гонок. Создайте первую — и она появится здесь.
          </Card>
        )}
      </section>

      <section className="border-y border-[var(--border)] bg-[var(--bg-elev)]/50">
        <div className="container section grid gap-10 lg:grid-cols-2">
          <div>
            <SectionHeading
              eyebrow="Рейтинг"
              title="Топ пилотов"
              action={
                <Link to="/drivers">
                  <Button variant="ghost" size="sm">
                    Все пилоты <ArrowRight className="h-4 w-4" />
                  </Button>
                </Link>
              }
            />
            <Card padding="sm">
              {drivers.loading ? (
                <div className="space-y-2 p-2">
                  {Array.from({ length: 5 }).map((_, index) => (
                    <Skeleton key={index} className="h-12" />
                  ))}
                </div>
              ) : (
                <div className="space-y-0.5">
                  {(drivers.data?.items ?? []).map((driver, index) => (
                    <DriverRow key={driver.id} driver={driver} index={index + 1} />
                  ))}
                </div>
              )}
            </Card>
          </div>

          <div>
            <SectionHeading
              eyebrow="Рейтинг"
              title="Топ команд"
              action={
                <Link to="/teams">
                  <Button variant="ghost" size="sm">
                    Все команды <ArrowRight className="h-4 w-4" />
                  </Button>
                </Link>
              }
            />
            <div className="space-y-3">
              {teams.loading
                ? Array.from({ length: 3 }).map((_, index) => <Skeleton key={index} className="h-24" />)
                : topTeams.slice(0, 4).map((team) => (
                    <Link
                      key={team.id}
                      to={`/teams/${team.id}`}
                      className="surface surface-hover flex items-center gap-4 p-4"
                    >
                      <span className="w-5 text-center font-display text-sm font-bold text-[var(--muted)]">
                        {topTeams.indexOf(team) + 1}
                      </span>
                      <div className="flex h-11 w-11 items-center justify-center overflow-hidden rounded-xl border border-[var(--border)] bg-[var(--bg-input)]">
                        {team.avatarUrl ? (
                          <img src={team.avatarUrl} alt="" className="h-full w-full object-cover" />
                        ) : (
                          <span className="font-mono text-xs font-bold text-[var(--accent)]">
                            {team.tag}
                          </span>
                        )}
                      </div>
                      <div className="min-w-0 flex-1">
                        <p className="truncate font-semibold">{team.name}</p>
                        <p className="text-xs text-[var(--muted)]">
                          [{team.tag}] · {team.racesCount} гонок
                        </p>
                      </div>
                      <span className="font-display text-lg font-bold">
                        {Math.round(team.averageRating)}
                      </span>
                    </Link>
                  ))}
            </div>
          </div>
        </div>
      </section>

      <section className="container section">
        <SectionHeading
          eyebrow="Как это работает"
          title="От входа до клетчатого флага"
          description="Три шага — и вы в стартовой решётке."
        />
        <div className="grid gap-4 md:grid-cols-3">
          {[
            {
              icon: Gauge,
              title: 'Войдите через Steam',
              text: 'Профиль пилота создаётся автоматически. Ник и аватар подтягиваются из Steam.',
            },
            {
              icon: Users,
              title: 'Соберите команду',
              text: 'Создайте команду, пригласите пилотов и распределите экипажи по машинам.',
            },
            {
              icon: Zap,
              title: 'Подайте заявку',
              text: 'Владелец команды заявляет до двух машин на гонку. Результаты обновляют Elo.',
            },
          ].map((step, index) => (
            <Card key={step.title} className="relative overflow-hidden">
              <span className="absolute right-4 top-3 font-display text-5xl font-bold text-[var(--border)]">
                0{index + 1}
              </span>
              <div className="relative">
                <div className="flex h-11 w-11 items-center justify-center rounded-xl bg-[var(--accent-soft)] text-[var(--accent)]">
                  <step.icon className="h-5 w-5" />
                </div>
                <h3 className="mt-4 text-lg font-semibold">{step.title}</h3>
                <p className="mt-2 text-sm leading-relaxed text-[var(--muted)]">{step.text}</p>
              </div>
            </Card>
          ))}
        </div>
      </section>
    </div>
  )
}
