import { useMemo, useState } from 'react'
import { Link, useLocation, useNavigate, useParams } from 'react-router-dom'
import {
  ArrowLeft,
  CalendarDays,
  CheckCircle2,
  ChevronRight,
  Flag,
  Info,
  Lock,
  MapPin,
  Pencil,
  Play,
  Plus,
  Timer,
  Trash2,
  Trophy,
  Unlock,
  Users,
  XCircle,
} from 'lucide-react'
import type { TeamEntryResponse } from '@/lib/types'
import { ApiError, driversApi, racesApi, teamsApi } from '@/lib/api'
import { formatDateTime, formatLap, plural, timeUntil } from '@/lib/format'
import { useApi } from '@/hooks/useApi'
import { useAuth } from '@/context/AuthContext'
import { useToast } from '@/components/ui/Toast'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { Avatar } from '@/components/ui/Avatar'
import { CountryFlag } from '@/components/ui/CountryFlag'
import { Badge } from '@/components/ui/Badge'
import { PageLoader } from '@/components/ui/Loading'
import { EmptyState } from '@/components/ui/EmptyState'
import { Modal } from '@/components/ui/Modal'
import { ErrorState } from '@/components/common/ErrorState'
import { RaceStatusBadge } from '@/components/common/RaceStatusBadge'
import { RaceFormModal } from '@/components/races/RaceFormModal'
import { FinishRaceModal } from '@/components/races/FinishRaceModal'

type Action = 'close' | 'open' | 'start' | 'cancel' | 'delete' | null

export function RaceDetailPage() {
  const { raceId } = useParams()
  const id = Number(raceId)
  const navigate = useNavigate()
  const location = useLocation()
  const toast = useToast()
  const { user, isAuthenticated, loginWithSteam } = useAuth()

  const [action, setAction] = useState<Action>(null)
  const [editOpen, setEditOpen] = useState(false)
  const [finishOpen, setFinishOpen] = useState(false)
  const [confirmDelete, setConfirmDelete] = useState(false)

  const race = useApi(() => racesApi.byId(id), [id])
  const entries = useApi(() => teamsApi.entriesByRace(id), [id])
  const results = useApi(
    () => (race.data?.status === 'Finished' ? racesApi.results(id) : Promise.resolve([])),
    [id, race.data?.status]
  )
  const me = useApi(
    async () => {
      if (!isAuthenticated) return null
      try {
        return await driversApi.me()
      } catch (error) {
        if (error instanceof ApiError && error.status === 404) return null
        throw error
      }
    },
    [isAuthenticated]
  )
  const myTeam = useApi(
    async () => {
      if (!isAuthenticated) return null
      try {
        return await teamsApi.my()
      } catch (error) {
        if (error instanceof ApiError && (error.status === 404 || error.status === 401)) return null
        throw error
      }
    },
    [isAuthenticated]
  )

  const isManager = Boolean(
    race.data && user && (user.role === 'Admin' || race.data.createdByAuthUserId === user.userId)
  )

  const driverMap = useMemo(() => {
    const map = new Map<number, { name: string; team: string; avatar: string | null; country: string | null }>()
    entries.data?.forEach((entry) => {
      entry.drivers.forEach((driver) => {
        map.set(driver.authUserId, {
          name: driver.fullName || driver.nickName,
          team: entry.teamName,
          avatar: driver.avatarUrl,
          country: driver.country,
        })
      })
    })
    return map
  }, [entries.data])

  const runAction = async (kind: Exclude<Action, null>) => {
    setAction(kind)
    try {
      if (kind === 'close') await racesApi.closeRegistration(id)
      if (kind === 'open') await racesApi.openRegistration(id)
      if (kind === 'start') await racesApi.start(id)
      if (kind === 'cancel') await racesApi.cancel(id)
      if (kind === 'delete') {
        await racesApi.remove(id)
        toast.success('Гонка удалена')
        navigate('/races')
        return
      }
      toast.success('Статус гонки обновлён')
      race.reload()
      entries.reload()
      results.reload()
    } catch (caught) {
      toast.error('Ошибка', caught instanceof ApiError ? caught.message : 'Попробуйте ещё раз')
    } finally {
      setAction(null)
      setConfirmDelete(false)
    }
  }

  if (race.loading) return <PageLoader label="Загружаем гонку…" />
  if (race.error) {
    return (
      <div className="container py-10">
        <ErrorState error={race.error} onRetry={race.reload} title="Гонка не найдена" />
      </div>
    )
  }
  if (!race.data) return null

  const data = race.data
  const myEntry = myTeam.data
    ? entries.data?.find((entry) => entry.teamId === myTeam.data?.id)
    : undefined

  return (
    <div className="container py-8 sm:py-10">
      <Link
        to="/races"
        className="mb-5 inline-flex items-center gap-1.5 text-sm font-semibold text-[var(--muted)] transition-colors hover:text-[var(--text)]"
      >
        <ArrowLeft className="h-4 w-4" /> Все гонки
      </Link>

      <div className="relative overflow-hidden rounded-2xl border border-[var(--border)] bg-[var(--bg-card)] p-5 sm:p-7">
        <div className="absolute inset-x-0 top-0 h-0.5 bg-gradient-to-r from-[var(--accent)] via-[var(--accent-2)] to-transparent" />
        <div className="flex flex-wrap items-start justify-between gap-4">
          <div className="min-w-0">
            <div className="flex flex-wrap items-center gap-2">
              <RaceStatusBadge status={data.status} />
              <span className="text-xs font-semibold text-[var(--muted)]">Гонка #{data.id}</span>
            </div>
            <h1 className="mt-3 text-3xl font-bold sm:text-4xl">{data.name}</h1>
            <div className="mt-4 flex flex-wrap gap-x-5 gap-y-2 text-sm text-[var(--text-secondary)]">
              <span className="inline-flex items-center gap-2">
                <MapPin className="h-4 w-4 text-[var(--muted)]" />
                {data.track || 'Трасса не указана'}
              </span>
              <span className="inline-flex items-center gap-2">
                <CalendarDays className="h-4 w-4 text-[var(--muted)]" />
                {formatDateTime(data.startsAt)}
              </span>
              <span className="inline-flex items-center gap-2">
                <Timer className="h-4 w-4 text-[var(--muted)]" />
                {data.laps > 0
                  ? `${data.laps} ${plural(data.laps, 'круг', 'круга', 'кругов')}`
                  : 'Дистанция не указана'}
              </span>
              <span className="inline-flex items-center gap-2">
                <Flag className="h-4 w-4 text-[var(--muted)]" />
                {timeUntil(data.startsAt)}
              </span>
            </div>
          </div>

          {isManager && (
            <div className="flex flex-wrap gap-2">
              <Button variant="secondary" size="sm" onClick={() => setEditOpen(true)}>
                <Pencil className="h-4 w-4" /> Изменить
              </Button>
              <Button variant="danger" size="sm" onClick={() => setConfirmDelete(true)}>
                <Trash2 className="h-4 w-4" /> Удалить
              </Button>
            </div>
          )}
        </div>

        {data.description && (
          <p className="mt-5 max-w-3xl whitespace-pre-line text-sm leading-relaxed text-[var(--text-secondary)]">
            {data.description}
          </p>
        )}

        {!isManager && (
          <p className="mt-5 flex items-start gap-2 rounded-lg border border-[var(--border)] bg-[var(--bg-input)]/50 px-3 py-2 text-xs leading-relaxed text-[var(--muted)]">
            <Info className="mt-0.5 h-3.5 w-3.5 shrink-0" />
            Управлять гонкой может её создатель и администраторы платформы.
          </p>
        )}

        {isManager && (
          <div className="mt-6 flex flex-wrap gap-2 border-t border-[var(--border)] pt-5">
            {data.status === 'Scheduled' && (
              <Button size="sm" variant="secondary" onClick={() => runAction('close')} loading={action === 'close'}>
                <Lock className="h-4 w-4" /> Закрыть заявки
              </Button>
            )}
            {data.status === 'RegistrationClosed' && (
              <Button size="sm" variant="secondary" onClick={() => runAction('open')} loading={action === 'open'}>
                <Unlock className="h-4 w-4" /> Открыть заявки
              </Button>
            )}
            {(data.status === 'Scheduled' || data.status === 'RegistrationClosed') && (
              <Button size="sm" onClick={() => runAction('start')} loading={action === 'start'}>
                <Play className="h-4 w-4" /> Начать гонку
              </Button>
            )}
            {data.status === 'InProgress' && (
              <Button size="sm" onClick={() => setFinishOpen(true)}>
                <CheckCircle2 className="h-4 w-4" /> Завершить и внести результаты
              </Button>
            )}
            {(data.status === 'Scheduled' ||
              data.status === 'RegistrationClosed' ||
              data.status === 'InProgress') && (
              <Button size="sm" variant="danger" onClick={() => runAction('cancel')} loading={action === 'cancel'}>
                <XCircle className="h-4 w-4" /> Отменить
              </Button>
            )}
          </div>
        )}
      </div>

      <div className="mt-6 grid gap-6 lg:grid-cols-[1fr_340px]">
        <div className="space-y-6">
          <Card>
            <div className="mb-4 flex items-center justify-between gap-3">
              <h2 className="flex items-center gap-2 text-lg font-semibold">
                <Users className="h-5 w-5 text-[var(--accent)]" /> Заявки
              </h2>
              <Badge tone="muted">{entries.data?.length ?? 0}</Badge>
            </div>

            {entries.loading ? (
              <p className="py-6 text-center text-sm text-[var(--muted)]">Загружаем заявки…</p>
            ) : entries.error ? (
              <p className="py-6 text-center text-sm text-[var(--muted)]">
                Не удалось загрузить заявки
              </p>
            ) : (entries.data?.length ?? 0) === 0 ? (
              <EmptyState
                icon={Flag}
                title="Заявок пока нет"
                description="Владелец команды может заявить до двух машин, пока открыта регистрация."
              />
            ) : (
              <div className="grid gap-3 sm:grid-cols-2">
                {entries.data?.map((entry) => (
                  <EntryCard key={entry.id} entry={entry} />
                ))}
              </div>
            )}
          </Card>

          <Card>
            <div className="mb-4 flex items-center justify-between gap-3">
              <h2 className="flex items-center gap-2 text-lg font-semibold">
                <Trophy className="h-5 w-5 text-[var(--accent)]" /> Результаты
              </h2>
              {data.status !== 'Finished' && <Badge tone="muted">Ещё не финиш</Badge>}
            </div>
            {data.status !== 'Finished' ? (
              <p className="py-4 text-sm text-[var(--muted)]">
                Результаты появятся после завершения гонки. Позиции и лучшие круги вносит
                создатель гонки или администратор.
              </p>
            ) : results.loading ? (
              <p className="py-6 text-center text-sm text-[var(--muted)]">Загружаем результаты…</p>
            ) : (results.data?.length ?? 0) === 0 ? (
              <p className="py-4 text-sm text-[var(--muted)]">Результаты не найдены.</p>
            ) : (
              <div className="overflow-x-auto">
                <table className="w-full text-sm">
                  <thead>
                    <tr className="border-b border-[var(--border)] text-left text-[11px] uppercase tracking-wide text-[var(--muted)]">
                      <th className="py-2 pr-3">Место</th>
                      <th className="py-2 pr-3">Пилот</th>
                      <th className="hidden py-2 pr-3 sm:table-cell">Команда</th>
                      <th className="py-2 text-right">Лучший круг</th>
                    </tr>
                  </thead>
                  <tbody>
                    {results.data?.map((result) => {
                      const driver = driverMap.get(result.authUserId)
                      return (
                        <tr key={`${result.authUserId}-${result.position}`} className="border-b border-[var(--border)]/60">
                          <td className="py-3 pr-3 font-display font-bold">{result.position}</td>
                          <td className="py-3 pr-3">
                            <div className="flex min-w-0 items-center gap-2">
                              <Avatar src={driver?.avatar} name={driver?.name} size="xs" />
                              <div className="min-w-0">
                                <p className="truncate font-semibold">
                                  {driver?.name ?? `Auth #${result.authUserId}`}
                                </p>
                                {driver?.country && <CountryFlag code={driver.country} />}
                              </div>
                            </div>
                          </td>
                          <td className="hidden py-3 pr-3 text-[var(--muted)] sm:table-cell">
                            {driver?.team ?? `Team #${result.teamId}`}
                          </td>
                          <td className="py-3 text-right font-mono text-xs">
                            {formatLap(result.bestLapMs)}
                          </td>
                        </tr>
                      )
                    })}
                  </tbody>
                </table>
              </div>
            )}
          </Card>
        </div>

        <div className="space-y-4">
          <Card>
            <h3 className="flex items-center gap-2 text-sm font-bold uppercase tracking-wide text-[var(--muted)]">
              <Info className="h-4 w-4" /> Информация
            </h3>
            <dl className="mt-4 space-y-3 text-sm">
              <div className="flex items-center justify-between gap-3">
                <dt className="text-[var(--muted)]">Создал</dt>
                <dd className="font-semibold">Auth #{data.createdByAuthUserId}</dd>
              </div>
              <div className="flex items-center justify-between gap-3">
                <dt className="text-[var(--muted)]">Создана</dt>
                <dd className="text-right">{formatDateTime(data.createdAt)}</dd>
              </div>
              <div className="flex items-center justify-between gap-3">
                <dt className="text-[var(--muted)]">Старт</dt>
                <dd className="text-right">{formatDateTime(data.startsAt)}</dd>
              </div>
              <div className="flex items-center justify-between gap-3">
                <dt className="text-[var(--muted)]">Круги</dt>
                <dd>{data.laps > 0 ? data.laps : '—'}</dd>
              </div>
            </dl>
          </Card>

          <Card>
            <h3 className="flex items-center gap-2 text-sm font-bold uppercase tracking-wide text-[var(--muted)]">
              <Users className="h-4 w-4" /> Моя команда
            </h3>
            {!isAuthenticated ? (
              <div className="mt-4">
                <p className="text-sm text-[var(--muted)]">
                  Войдите, чтобы увидеть свою команду и подать заявку.
                </p>
                <Button
                  className="mt-3 w-full"
                  size="sm"
                  onClick={() => loginWithSteam(location.pathname)}
                >
                  Войти через Steam
                </Button>
              </div>
            ) : me.loading ? (
              <p className="mt-4 text-sm text-[var(--muted)]">Загружаем…</p>
            ) : !me.data ? (
              <p className="mt-4 text-sm text-[var(--muted)]">
                Профиль пилота ещё создаётся. Обновите страницу через минуту.
              </p>
            ) : !myTeam.data ? (
              <div className="mt-4">
                <p className="text-sm text-[var(--muted)]">
                  Вы пока не состоите в команде. Создайте её или примите приглашение.
                </p>
                <Link to="/teams">
                  <Button className="mt-3 w-full" size="sm" variant="secondary">
                    <Plus className="h-4 w-4" /> К командам
                  </Button>
                </Link>
              </div>
            ) : (
              <div className="mt-4">
                <Link
                  to={`/teams/${myTeam.data.id}`}
                  className="flex items-center gap-3 rounded-xl border border-[var(--border)] bg-[var(--bg-input)]/60 p-3 transition-colors hover:border-[var(--border-strong)]"
                >
                  <Avatar src={myTeam.data.avatarUrl} name={myTeam.data.name} size="sm" />
                  <div className="min-w-0 flex-1">
                    <p className="truncate text-sm font-semibold">{myTeam.data.name}</p>
                    <p className="font-mono text-[10px] text-[var(--muted)]">[{myTeam.data.tag}]</p>
                  </div>
                  <ChevronRight className="h-4 w-4 text-[var(--muted)]" />
                </Link>

                {myEntry ? (
                  <div className="mt-3 rounded-xl border border-[var(--accent)]/25 bg-[var(--accent-soft)] p-3 text-sm">
                    <p className="font-semibold text-[var(--accent)]">Заявка подана</p>
                    <p className="mt-1 text-[var(--text-secondary)]">
                      {myEntry.name} · слот {myEntry.slot}
                    </p>
                  </div>
                ) : data.status === 'Scheduled' ? (
                  <Link
                    to={`/teams/${myTeam.data.id}?entryRace=${data.id}`}
                    className="mt-3 block"
                  >
                    <Button className="w-full" size="sm">
                      <Plus className="h-4 w-4" /> Заявить машину
                    </Button>
                  </Link>
                ) : (
                  <p className="mt-3 text-xs text-[var(--muted)]">
                    Регистрация на эту гонку уже недоступна.
                  </p>
                )}
              </div>
            )}
          </Card>
        </div>
      </div>

      <RaceFormModal
        open={editOpen}
        onClose={() => setEditOpen(false)}
        race={data}
        onSaved={() => race.reload()}
      />

      <FinishRaceModal
        open={finishOpen}
        onClose={() => setFinishOpen(false)}
        race={data}
        entries={entries.data ?? []}
        onFinished={() => {
          race.reload()
          results.reload()
          entries.reload()
        }}
      />

      <Modal
        open={confirmDelete}
        onClose={() => setConfirmDelete(false)}
        title="Удалить гонку?"
        description="Действие необратимо. Завершённые и идущие гонки удалить нельзя."
        footer={
          <>
            <Button variant="ghost" onClick={() => setConfirmDelete(false)}>
              Отмена
            </Button>
            <Button
              variant="danger"
              loading={action === 'delete'}
              onClick={() => runAction('delete')}
            >
              Удалить
            </Button>
          </>
        }
      >
        <p className="text-sm text-[var(--text-secondary)]">
          Гонка «{data.name}» будет удалена из календаря.
        </p>
      </Modal>
    </div>
  )
}

function EntryCard({ entry }: { entry: TeamEntryResponse }) {
  return (
    <div className="rounded-xl border border-[var(--border)] bg-[var(--bg-input)]/40 p-4">
      <div className="flex items-start justify-between gap-2">
        <div className="min-w-0">
          <Link
            to={`/teams/${entry.teamId}`}
            className="truncate text-sm font-semibold hover:text-[var(--accent)]"
          >
            {entry.teamName}
          </Link>
          <p className="font-mono text-[10px] text-[var(--muted)]">
            [{entry.teamTag}] · слот {entry.slot}
          </p>
        </div>
        {entry.carNumber && <Badge tone="accent">#{entry.carNumber}</Badge>}
      </div>
      <p className="mt-2 text-sm font-semibold">{entry.name}</p>
      <div className="mt-3 space-y-1.5">
        {entry.drivers.map((driver) => (
          <Link
            key={driver.driverId}
            to={`/drivers/${driver.driverId}`}
            className="flex items-center gap-2 rounded-lg px-1 py-1 transition-colors hover:bg-[var(--bg-card-hover)]"
          >
            <Avatar src={driver.avatarUrl} name={driver.fullName || driver.nickName} size="xs" />
            <span className="min-w-0 flex-1 truncate text-xs font-medium">
              {driver.fullName || driver.nickName}
            </span>
            <CountryFlag code={driver.country} />
            <span className="font-display text-xs font-bold">{driver.rating}</span>
          </Link>
        ))}
      </div>
    </div>
  )
}
