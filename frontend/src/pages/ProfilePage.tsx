import { useEffect, useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import {
  AlertTriangle,
  CalendarDays,
  Check,
  Flag,
  Gauge,
  LogOut,
  Pencil,
  RefreshCw,
  Shield,
  Trophy,
  Users,
} from 'lucide-react'
import type { ProfileResponse, TeamResponse } from '@/lib/types'
import { ApiError, driversApi, teamsApi } from '@/lib/api'
import { formatDate, positionLabel, rankMeta, signed } from '@/lib/format'
import { useApi } from '@/hooks/useApi'
import { useAuth } from '@/context/AuthContext'
import { useToast } from '@/components/ui/Toast'
import { Avatar } from '@/components/ui/Avatar'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { Field, Input } from '@/components/ui/Input'
import { PageLoader, Skeleton } from '@/components/ui/Loading'
import { StatCard } from '@/components/ui/StatCard'
import { EmptyState } from '@/components/ui/EmptyState'
import { RankPill } from '@/components/common/DriverCard'

export function ProfilePage() {
  const { user, logoutAll } = useAuth()
  const toast = useToast()

  const [editing, setEditing] = useState(false)
  const [fullName, setFullName] = useState('')
  const [country, setCountry] = useState('')
  const [saving, setSaving] = useState(false)
  const [formError, setFormError] = useState<string | null>(null)

  const profile = useApi(async () => {
    try {
      return await driversApi.me()
    } catch (error) {
      if (error instanceof ApiError && error.status === 404) return null
      throw error
    }
  }, [])

  const myTeam = useApi(async () => {
    try {
      return await teamsApi.my()
    } catch (error) {
      if (error instanceof ApiError && (error.status === 404 || error.status === 401)) return null
      throw error
    }
  }, [])

  const history = useApi(async () => {
    if (!profile.data) return null
    return driversApi.ratingHistory(profile.data.id, 1, 10)
  }, [profile.data?.id])

  useEffect(() => {
    if (profile.data) {
      setFullName(profile.data.fullName ?? '')
      setCountry(profile.data.country ?? '')
    }
  }, [profile.data])

  const applyProfile = (updated: ProfileResponse) => {
    profile.setData(updated)
    history.reload()
  }

  const save = async () => {
    setFormError(null)
    if (!/^[А-Яа-яA-Za-z]+\s[А-Яа-яA-Za-z]+$/.test(fullName.trim())) {
      setFormError('Укажите имя и фамилию через пробел, например «Иван Петров»')
      return
    }
    if (country && !/^[A-Za-z]{2}$/.test(country.trim())) {
      setFormError('Код страны — две латинские буквы, например RU')
      return
    }

    setSaving(true)
    try {
      const updated = await driversApi.updateMe({
        fullName: fullName.trim(),
        country: country.trim() ? country.trim().toUpperCase() : null,
      })
      applyProfile(updated)
      toast.success('Профиль сохранён')
      setEditing(false)
    } catch (caught) {
      const message = caught instanceof ApiError ? caught.message : 'Не удалось сохранить профиль'
      setFormError(message)
      toast.error('Ошибка', message)
    } finally {
      setSaving(false)
    }
  }

  const handleLogoutAll = async () => {
    await logoutAll()
    toast.success('Вы вышли на всех устройствах')
  }

  const rank = useMemo(
    () => (profile.data ? rankMeta[profile.data.rank] : null),
    [profile.data]
  )

  if (profile.loading) return <PageLoader label="Загружаем профиль…" />

  return (
    <div className="container py-8 sm:py-10">
      <div className="mb-8 border-b border-[var(--border)] pb-6">
        <p className="mb-1.5 text-[11px] font-bold uppercase tracking-[0.2em] text-[var(--accent)]">
          Аккаунт
        </p>
        <h1 className="text-2xl font-bold sm:text-3xl">Мой профиль</h1>
      </div>

      {profile.error ? (
        <Card className="flex items-start gap-3 border-[var(--danger)]/30 bg-[var(--danger-soft)]">
          <AlertTriangle className="mt-0.5 h-5 w-5 shrink-0 text-[var(--danger)]" />
          <div>
            <p className="font-semibold text-[var(--danger)]">Не удалось загрузить профиль</p>
            <p className="mt-1 text-sm text-[var(--text-secondary)]">{profile.error.message}</p>
            <Button variant="secondary" size="sm" className="mt-3" onClick={profile.reload}>
              <RefreshCw className="h-4 w-4" /> Повторить
            </Button>
          </div>
        </Card>
      ) : !profile.data ? (
        <Card className="text-center" padding="lg">
          <div className="mx-auto mb-4 flex h-14 w-14 items-center justify-center rounded-2xl bg-[var(--warning-soft)] text-[var(--warning)]">
            <RefreshCw className="h-6 w-6" />
          </div>
          <h2 className="text-lg font-semibold">Профиль ещё создаётся</h2>
          <p className="mx-auto mt-2 max-w-md text-sm text-[var(--muted)]">
            Steam-аккаунт привязан, но сервис пилотов ещё не получил событие регистрации.
            Обычно это занимает несколько секунд.
          </p>
          <div className="mt-5 flex justify-center gap-2">
            <Button variant="secondary" onClick={profile.reload}>
              <RefreshCw className="h-4 w-4" /> Обновить
            </Button>
            <Link to="/teams">
              <Button variant="ghost">
                <Users className="h-4 w-4" /> К командам
              </Button>
            </Link>
          </div>
        </Card>
      ) : (
        <>
          <div className="relative overflow-hidden rounded-2xl border border-[var(--border)] bg-[var(--bg-card)] p-5 sm:p-7">
            <div className="absolute inset-x-0 top-0 h-0.5 bg-gradient-to-r from-[var(--accent)] via-[var(--accent-2)] to-transparent" />
            <div className="flex flex-wrap items-center justify-between gap-5">
              <div className="flex min-w-0 items-center gap-4">
                <Avatar
                  src={profile.data.avatarUrl ?? user?.avatarUrl}
                  name={profile.data.fullName || profile.data.nickName}
                  size="xl"
                />
                <div className="min-w-0">
                  <div className="flex flex-wrap items-center gap-2">
                    <RankPill rank={profile.data.rank} />
                    {user?.role === 'Admin' && <Badge tone="info">Администратор</Badge>}
                  </div>
                  <h2 className="mt-2 break-words text-2xl font-bold sm:text-3xl">
                    {profile.data.fullName || profile.data.nickName}
                  </h2>
                  <p className="mt-1 truncate text-sm text-[var(--muted)]">
                    @{profile.data.nickName}
                  </p>
                </div>
              </div>

              <div className="flex flex-wrap items-center gap-2">
                <div className="rounded-2xl border border-[var(--border)] bg-[var(--bg-input)] px-5 py-3 text-center">
                  <p className="text-[10px] font-bold uppercase tracking-[0.16em] text-[var(--muted)]">
                    Elo
                  </p>
                  <p className="font-display text-3xl font-bold leading-none text-[var(--accent)]">
                    {profile.data.rating}
                  </p>
                </div>
                <Button variant="secondary" onClick={() => setEditing((value) => !value)}>
                  <Pencil className="h-4 w-4" />
                  {editing ? 'Свернуть' : 'Редактировать'}
                </Button>
              </div>
            </div>

            {editing && (
              <div className="mt-6 grid gap-4 border-t border-[var(--border)] pt-5 sm:grid-cols-2">
                <Field label="Имя и фамилия" htmlFor="profile-name" hint="Имя Фамилия">
                  <Input
                    id="profile-name"
                    value={fullName}
                    onChange={(event) => setFullName(event.target.value)}
                    placeholder="Иван Петров"
                  />
                </Field>
                <Field label="Страна" htmlFor="profile-country" hint="Код ISO, например RU или DE">
                  <Input
                    id="profile-country"
                    value={country}
                    onChange={(event) => setCountry(event.target.value.toUpperCase())}
                    placeholder="RU"
                    maxLength={2}
                    className="uppercase"
                  />
                </Field>
                {formError && (
                  <p className="rounded-lg bg-[var(--danger-soft)] px-3 py-2 text-sm text-[var(--danger)] sm:col-span-2">
                    {formError}
                  </p>
                )}
                <div className="flex gap-2 sm:col-span-2">
                  <Button onClick={save} loading={saving}>
                    <Check className="h-4 w-4" /> Сохранить
                  </Button>
                  <Button variant="ghost" onClick={() => setEditing(false)}>
                    Отмена
                  </Button>
                </div>
              </div>
            )}

            {rank && (
              <p className="mt-4 flex items-center gap-2 text-xs text-[var(--muted)]">
                <Shield className="h-3.5 w-3.5" />
                Текущий ранг: <span style={{ color: rank.tone }}>{rank.label}</span>
              </p>
            )}
          </div>

          <div className="mt-4 grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
            <StatCard label="Гонок" value={profile.data.racesCount} icon={Flag} />
            <StatCard label="Побед" value={profile.data.winsCount} icon={Trophy} />
            <StatCard label="Подиумов" value={profile.data.podiumsCount} icon={Trophy} />
            <StatCard label="Топ-10" value={profile.data.topTenCount} icon={Gauge} />
          </div>

          <div className="mt-6 grid gap-6 lg:grid-cols-[1fr_320px]">
            <Card padding="none">
              <div className="flex items-center justify-between border-b border-[var(--border)] px-5 py-4">
                <h2 className="flex items-center gap-2 text-lg font-semibold">
                  <CalendarDays className="h-5 w-5 text-[var(--accent)]" /> Последние гонки
                </h2>
                <Link
                  to={`/drivers/${profile.data.id}`}
                  className="text-xs font-semibold text-[var(--accent)] hover:underline"
                >
                  Весь профиль
                </Link>
              </div>
              {history.loading ? (
                <div className="space-y-2 p-4">
                  {Array.from({ length: 4 }).map((_, index) => (
                    <Skeleton key={index} className="h-12" />
                  ))}
                </div>
              ) : (history.data?.items.length ?? 0) === 0 ? (
                <EmptyState
                  icon={Trophy}
                  title="Ещё нет результатов"
                  description="Завершённые гонки появятся здесь с изменением Elo."
                  className="m-4 border-0"
                />
              ) : (
                <div className="divide-y divide-[var(--border)]">
                  {history.data?.items.map((item) => (
                    <div key={item.id} className="flex items-center gap-3 px-5 py-3">
                      <div className="flex h-9 w-9 items-center justify-center rounded-lg bg-[var(--bg-input)] font-display text-xs font-bold">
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
                      <span
                        className={`font-display text-sm font-bold ${
                          item.ratingDelta >= 0
                            ? 'text-[var(--success)]'
                            : 'text-[var(--danger)]'
                        }`}
                      >
                        {signed(item.ratingDelta)}
                      </span>
                    </div>
                  ))}
                </div>
              )}
            </Card>

            <div className="space-y-4">
              <Card>
                <h3 className="flex items-center gap-2 text-sm font-bold uppercase tracking-wide text-[var(--muted)]">
                  <Users className="h-4 w-4" /> Моя команда
                </h3>
                {myTeam.loading ? (
                  <Skeleton className="mt-4 h-20" />
                ) : myTeam.data ? (
                  <TeamSummary team={myTeam.data} />
                ) : (
                  <div className="mt-4">
                    <p className="text-sm text-[var(--muted)]">
                      Вы не состоите в команде. Создайте свою или примите приглашение.
                    </p>
                    <Link to="/teams">
                      <Button variant="secondary" size="sm" className="mt-3 w-full">
                        <Users className="h-4 w-4" /> К командам
                      </Button>
                    </Link>
                  </div>
                )}
              </Card>

              <Card>
                <h3 className="text-sm font-bold uppercase tracking-wide text-[var(--muted)]">
                  Безопасность
                </h3>
                <p className="mt-3 text-sm text-[var(--muted)]">
                  Вход выполняется через Steam OpenID. ApexGrid не хранит пароли.
                </p>
                <Button
                  variant="danger"
                  size="sm"
                  className="mt-4 w-full"
                  onClick={handleLogoutAll}
                >
                  <LogOut className="h-4 w-4" /> Выйти на всех устройствах
                </Button>
              </Card>
            </div>
          </div>
        </>
      )}
    </div>
  )
}

function TeamSummary({ team }: { team: TeamResponse }) {
  return (
    <Link
      to={`/teams/${team.id}`}
      className="mt-4 flex items-center gap-3 rounded-xl border border-[var(--border)] bg-[var(--bg-input)]/60 p-3 transition-colors hover:border-[var(--border-strong)]"
    >
      <Avatar src={team.avatarUrl} name={team.name} size="sm" />
      <div className="min-w-0 flex-1">
        <p className="truncate text-sm font-semibold">{team.name}</p>
        <p className="font-mono text-[10px] text-[var(--muted)]">
          [{team.tag}] · {Math.round(team.averageRating)} Elo
        </p>
      </div>
      <Flag className="h-4 w-4 text-[var(--muted)]" />
    </Link>
  )
}
