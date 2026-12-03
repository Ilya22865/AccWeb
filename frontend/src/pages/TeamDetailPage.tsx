import { useEffect, useMemo, useState } from 'react'
import { Link, useNavigate, useParams, useSearchParams } from 'react-router-dom'
import {
  ArrowLeft,
  Check,
  Crown,
  Flag,
  LogOut,
  Pencil,
  Plus,
  Settings,
  Shield,
  Trash2,
  Trophy,
  UserPlus,
  Users,
  X,
} from 'lucide-react'
import type { TeamEntryResponse } from '@/lib/types'
import { ApiError, driversApi, racesApi, teamsApi } from '@/lib/api'
import { formatDate, formatDateTime, invitationStatusMeta } from '@/lib/format'
import { useApi } from '@/hooks/useApi'
import { useAuth } from '@/context/AuthContext'
import { cn } from '@/lib/utils'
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
import { TeamFormModal } from '@/components/teams/TeamFormModal'
import { InviteDriverModal } from '@/components/teams/InviteDriverModal'
import { TeamEntryModal } from '@/components/teams/TeamEntryModal'

type Tab = 'members' | 'entries' | 'invitations'

type ConfirmState =
  | { type: 'delete-team' }
  | { type: 'leave' }
  | { type: 'remove-member'; driverId: number; name: string }
  | { type: 'delete-entry'; entryId: number; name: string }
  | null

export function TeamDetailPage() {
  const { teamId } = useParams()
  const id = Number(teamId)
  const navigate = useNavigate()
  const [searchParams, setSearchParams] = useSearchParams()
  const toast = useToast()
  const { isAuthenticated } = useAuth()

  const [tab, setTab] = useState<Tab>('members')
  const [editOpen, setEditOpen] = useState(false)
  const [inviteOpen, setInviteOpen] = useState(false)
  const [entryOpen, setEntryOpen] = useState(false)
  const [editingEntry, setEditingEntry] = useState<TeamEntryResponse | null>(null)
  const [confirmState, setConfirmState] = useState<ConfirmState>(null)
  const [confirmLoading, setConfirmLoading] = useState(false)
  const [transferOpen, setTransferOpen] = useState(false)
  const [transferDriverId, setTransferDriverId] = useState('')
  const [transferLoading, setTransferLoading] = useState(false)

  const team = useApi(() => teamsApi.byId(id), [id])
  const members = useApi(() => teamsApi.members(id, 1, 100), [id])
  const entries = useApi(() => teamsApi.entries(id), [id])
  const races = useApi(() => racesApi.list(1, 100, true), [])
  const me = useApi(
    async () => {
      if (!isAuthenticated) return null
      try {
        return await driversApi.me()
      } catch (error) {
        if (error instanceof ApiError && (error.status === 404 || error.status === 401)) return null
        throw error
      }
    },
    [isAuthenticated]
  )

  const isOwner = Boolean(team.data && me.data && team.data.ownerId === me.data.id)
  const isMember = Boolean(
    me.data && members.data?.items.some((member) => member.driverId === me.data?.id)
  )

  const sent = useApi(
    async () => {
      if (!isAuthenticated || !isOwner) return []
      try {
        return await teamsApi.sentInvitations(id)
      } catch (error) {
        if (error instanceof ApiError && (error.status === 401 || error.status === 403)) return []
        throw error
      }
    },
    [id, isAuthenticated, isOwner]
  )

  const raceMap = useMemo(() => {
    const map = new Map<number, { name: string; status: string; startsAt: string }>()
    races.data?.items.forEach((race) => {
      map.set(race.id, { name: race.name, status: race.status, startsAt: race.startsAt })
    })
    return map
  }, [races.data])

  const groupedEntries = useMemo(() => {
    const groups = new Map<number, TeamEntryResponse[]>()
    entries.data?.forEach((entry) => {
      const list = groups.get(entry.raceId) ?? []
      list.push(entry)
      groups.set(entry.raceId, list)
    })
    return [...groups.entries()].sort((a, b) => b[0] - a[0])
  }, [entries.data])

  const initialRaceId = Number(searchParams.get('entryRace')) || null

  useEffect(() => {
    if (initialRaceId && isOwner) {
      setEditingEntry(null)
      setEntryOpen(true)
    }
  }, [initialRaceId, isOwner])

  const closeEntryModal = () => {
    setEntryOpen(false)
    setEditingEntry(null)
    if (searchParams.has('entryRace')) {
      const next = new URLSearchParams(searchParams)
      next.delete('entryRace')
      setSearchParams(next, { replace: true })
    }
  }

  const openEntry = (entry?: TeamEntryResponse) => {
    setEditingEntry(entry ?? null)
    setEntryOpen(true)
  }

  const reloadAll = () => {
    team.reload()
    members.reload()
    entries.reload()
    sent.reload()
  }

  const executeConfirm = async () => {
    if (!confirmState) return
    setConfirmLoading(true)
    try {
      if (confirmState.type === 'delete-team') {
        await teamsApi.remove(id)
        toast.success('Команда удалена')
        navigate('/teams')
        return
      }
      if (confirmState.type === 'leave') {
        await teamsApi.leave(id)
        toast.success('Вы покинули команду')
        navigate('/teams')
        return
      }
      if (confirmState.type === 'remove-member') {
        await teamsApi.removeMember(id, confirmState.driverId)
        toast.success('Пилот исключён из команды')
        reloadAll()
      }
      if (confirmState.type === 'delete-entry') {
        await teamsApi.deleteEntry(id, confirmState.entryId)
        toast.success('Заявка удалена')
        entries.reload()
      }
      setConfirmState(null)
    } catch (caught) {
      toast.error('Ошибка', caught instanceof ApiError ? caught.message : 'Попробуйте ещё раз')
    } finally {
      setConfirmLoading(false)
    }
  }

  const transferOwnership = async () => {
    const driverId = Number(transferDriverId)
    if (!driverId) {
      toast.error('Выберите нового владельца')
      return
    }
    setTransferLoading(true)
    try {
      await teamsApi.transferOwnership(id, driverId)
      toast.success('Владение командой передано')
      setTransferOpen(false)
      setTransferDriverId('')
      reloadAll()
    } catch (caught) {
      toast.error('Ошибка', caught instanceof ApiError ? caught.message : 'Попробуйте ещё раз')
    } finally {
      setTransferLoading(false)
    }
  }

  const cancelInvitation = async (invitationId: number) => {
    try {
      await teamsApi.cancelInvitation(id, invitationId)
      toast.success('Приглашение отменено')
      sent.reload()
    } catch (caught) {
      toast.error('Ошибка', caught instanceof ApiError ? caught.message : 'Попробуйте ещё раз')
    }
  }

  if (team.loading) return <PageLoader label="Загружаем команду…" />
  if (team.error) {
    return (
      <div className="container py-10">
        <ErrorState error={team.error} onRetry={team.reload} title="Команда не найдена" />
      </div>
    )
  }
  if (!team.data) return null

  const data = team.data
  const owner = members.data?.items.find((member) => member.driverId === data.ownerId)
  const otherMembers = members.data?.items.filter((member) => member.driverId !== data.ownerId) ?? []

  const tabs: { key: Tab; label: string }[] = [
    { key: 'members', label: `Состав · ${members.data?.totalCount ?? 0}` },
    { key: 'entries', label: `Заявки · ${entries.data?.length ?? 0}` },
  ]
  if (isOwner) tabs.push({ key: 'invitations', label: 'Приглашения' })

  const confirmText = (() => {
    if (!confirmState) return ''
    if (confirmState.type === 'delete-team')
      return `Команда «${data.name}» будет удалена вместе с заявками и приглашениями. Это необратимо.`
    if (confirmState.type === 'leave') return 'Вы покинете команду. Вернуться можно только по новому приглашению.'
    if (confirmState.type === 'remove-member')
      return `Пилот ${confirmState.name} будет исключён из команды.`
    return `Заявка «${confirmState.name}» будет удалена.`
  })()

  return (
    <div className="container py-8 sm:py-10">
      <Link
        to="/teams"
        className="mb-5 inline-flex items-center gap-1.5 text-sm font-semibold text-[var(--muted)] transition-colors hover:text-[var(--text)]"
      >
        <ArrowLeft className="h-4 w-4" /> Все команды
      </Link>

      <div className="relative overflow-hidden rounded-2xl border border-[var(--border)] bg-[var(--bg-card)] p-5 sm:p-7">
        <div className="absolute inset-x-0 top-0 h-0.5 bg-gradient-to-r from-[var(--accent)] via-[var(--accent-2)] to-transparent" />
        <div className="flex flex-wrap items-center justify-between gap-5">
          <div className="flex min-w-0 items-center gap-4">
            <Avatar src={data.avatarUrl} name={data.name} size="xl" />
            <div className="min-w-0">
              <div className="flex flex-wrap items-center gap-2">
                <Badge tone="accent">[{data.tag}]</Badge>
                {isOwner && (
                  <Badge tone="warning">
                    <Crown className="h-3 w-3" /> Владелец
                  </Badge>
                )}
              </div>
              <h1 className="mt-2 break-words text-3xl font-bold sm:text-4xl">{data.name}</h1>
              {owner && (
                <Link
                  to={`/drivers/${owner.driverId}`}
                  className="mt-1 inline-flex items-center gap-1.5 text-sm text-[var(--muted)] hover:text-[var(--accent)]"
                >
                  Владелец: {owner.fullName || owner.nickName}
                </Link>
              )}
            </div>
          </div>

          <div className="grid grid-cols-3 gap-2 sm:gap-3">
            <Stat label="Рейтинг" value={Math.round(data.averageRating)} icon={Trophy} />
            <Stat label="Гонок" value={data.racesCount} icon={Flag} />
            <Stat label="Пилоты" value={members.data?.totalCount ?? '—'} icon={Users} />
          </div>
        </div>
      </div>

      <div className="mt-6 grid gap-6 lg:grid-cols-[1fr_320px]">
        <div>
          <div className="mb-4 flex flex-wrap gap-1.5">
            {tabs.map((item) => (
              <button
                key={item.key}
                onClick={() => setTab(item.key)}
                className={cn(
                  'rounded-lg px-3.5 py-2 text-sm font-semibold transition-colors',
                  tab === item.key
                    ? 'bg-[var(--accent)] text-[var(--accent-ink)]'
                    : 'bg-[var(--bg-card)] text-[var(--text-secondary)] hover:bg-[var(--bg-card-hover)]'
                )}
              >
                {item.label}
              </button>
            ))}
          </div>

          {tab === 'members' && (
            <Card padding="none">
              <div className="flex items-center justify-between border-b border-[var(--border)] px-5 py-4">
                <h2 className="flex items-center gap-2 text-lg font-semibold">
                  <Users className="h-5 w-5 text-[var(--accent)]" /> Состав
                </h2>
                {isOwner && (
                  <Button size="sm" variant="secondary" onClick={() => setInviteOpen(true)}>
                    <UserPlus className="h-4 w-4" /> Пригласить
                  </Button>
                )}
              </div>
              {members.loading ? (
                <p className="py-10 text-center text-sm text-[var(--muted)]">Загружаем состав…</p>
              ) : (members.data?.items.length ?? 0) === 0 ? (
                <EmptyState
                  icon={Users}
                  title="В команде пока никого нет"
                  description="Пригласите пилотов — они появятся здесь после принятия приглашения."
                  className="m-4 border-0"
                />
              ) : (
                <div className="divide-y divide-[var(--border)]">
                  {members.data?.items.map((member) => (
                    <div key={member.id} className="flex flex-wrap items-center gap-3 px-4 py-3.5 sm:px-5">
                      <Avatar
                        src={member.avatarUrl}
                        name={member.fullName || member.nickName}
                        size="sm"
                      />
                      <div className="min-w-0 flex-1">
                        <Link
                          to={`/drivers/${member.driverId}`}
                          className="flex items-center gap-1.5 truncate text-sm font-semibold hover:text-[var(--accent)]"
                        >
                          {member.fullName || member.nickName}
                          <CountryFlag code={member.country} />
                        </Link>
                        <p className="truncate text-xs text-[var(--muted)]">
                          @{member.nickName} · с {formatDate(member.joinedAt)}
                        </p>
                      </div>
                      <div className="flex items-center gap-2">
                        <span className="font-display text-sm font-bold">{member.rating}</span>
                        {member.role === 'Owner' ? (
                          <Badge tone="warning">
                            <Crown className="h-3 w-3" /> Владелец
                          </Badge>
                        ) : (
                          <Badge tone="muted">Пилот</Badge>
                        )}
                      </div>
                      {isOwner && member.role !== 'Owner' && (
                        <div className="flex items-center gap-1">
                          <Button
                            size="sm"
                            variant="ghost"
                            onClick={() => {
                              setTransferDriverId(String(member.driverId))
                              setTransferOpen(true)
                            }}
                          >
                            <Crown className="h-3.5 w-3.5" />
                            <span className="hidden sm:inline">Передать</span>
                          </Button>
                          <Button
                            size="sm"
                            variant="ghost"
                            className="text-[var(--danger)]"
                            onClick={() =>
                              setConfirmState({
                                type: 'remove-member',
                                driverId: member.driverId,
                                name: member.fullName || member.nickName,
                              })
                            }
                          >
                            <X className="h-3.5 w-3.5" />
                            <span className="hidden sm:inline">Исключить</span>
                          </Button>
                        </div>
                      )}
                    </div>
                  ))}
                </div>
              )}
            </Card>
          )}

          {tab === 'entries' && (
            <div className="space-y-4">
              <div className="flex items-center justify-between">
                <h2 className="flex items-center gap-2 text-lg font-semibold">
                  <Flag className="h-5 w-5 text-[var(--accent)]" /> Заявки на гонки
                </h2>
                {isOwner && (
                  <Button size="sm" onClick={() => openEntry()}>
                    <Plus className="h-4 w-4" /> Заявить машину
                  </Button>
                )}
              </div>

              {entries.loading ? (
                <Card>
                  <p className="py-6 text-center text-sm text-[var(--muted)]">Загружаем заявки…</p>
                </Card>
              ) : groupedEntries.length === 0 ? (
                <EmptyState
                  icon={Flag}
                  title="Заявок пока нет"
                  description={
                    isOwner
                      ? 'Заявите до двух машин на гонку с открытой регистрацией.'
                      : 'Владелец команды ещё не заявил машины на гонки.'
                  }
                  action={
                    isOwner ? (
                      <Button onClick={() => openEntry()}>
                        <Plus className="h-4 w-4" /> Заявить машину
                      </Button>
                    ) : undefined
                  }
                />
              ) : (
                groupedEntries.map(([raceId, raceEntries]) => {
                  const race = raceMap.get(raceId)
                  const canEdit = race?.status === 'Scheduled' || race?.status === 'RegistrationClosed'
                  return (
                    <Card key={raceId} padding="sm">
                      <div className="mb-3 flex flex-wrap items-center justify-between gap-2 px-1">
                        <Link
                          to={`/races/${raceId}`}
                          className="text-sm font-semibold hover:text-[var(--accent)]"
                        >
                          {race ? `#${raceId} · ${race.name}` : `Гонка #${raceId}`}
                        </Link>
                        <span className="text-xs text-[var(--muted)]">
                          {race ? formatDateTime(race.startsAt) : ''}
                        </span>
                      </div>
                      <div className="grid gap-3 sm:grid-cols-2">
                        {raceEntries.map((entry) => (
                          <div
                            key={entry.id}
                            className="rounded-xl border border-[var(--border)] bg-[var(--bg-input)]/40 p-3"
                          >
                            <div className="flex items-start justify-between gap-2">
                              <div>
                                <p className="text-sm font-semibold">{entry.name}</p>
                                <p className="text-[10px] uppercase tracking-wide text-[var(--muted)]">
                                  Слот {entry.slot}
                                  {entry.carNumber ? ` · #${entry.carNumber}` : ''}
                                </p>
                              </div>
                              {isOwner && canEdit && (
                                <div className="flex items-center gap-1">
                                  <button
                                    onClick={() => openEntry(entry)}
                                    className="rounded-md p-1.5 text-[var(--muted)] hover:bg-[var(--bg-card-hover)] hover:text-[var(--text)]"
                                    aria-label="Изменить заявку"
                                  >
                                    <Pencil className="h-3.5 w-3.5" />
                                  </button>
                                  <button
                                    onClick={() =>
                                      setConfirmState({
                                        type: 'delete-entry',
                                        entryId: entry.id,
                                        name: entry.name,
                                      })
                                    }
                                    className="rounded-md p-1.5 text-[var(--muted)] hover:bg-[var(--danger-soft)] hover:text-[var(--danger)]"
                                    aria-label="Удалить заявку"
                                  >
                                    <Trash2 className="h-3.5 w-3.5" />
                                  </button>
                                </div>
                              )}
                            </div>
                            <div className="mt-2 space-y-1">
                              {entry.drivers.map((driver) => (
                                <Link
                                  key={driver.driverId}
                                  to={`/drivers/${driver.driverId}`}
                                  className="flex items-center gap-2 rounded-lg px-1 py-0.5 hover:bg-[var(--bg-card-hover)]"
                                >
                                  <Avatar
                                    src={driver.avatarUrl}
                                    name={driver.fullName || driver.nickName}
                                    size="xs"
                                  />
                                  <span className="min-w-0 flex-1 truncate text-xs">
                                    {driver.fullName || driver.nickName}
                                  </span>
                                  <span className="font-display text-[10px] font-bold">
                                    {driver.rating}
                                  </span>
                                </Link>
                              ))}
                            </div>
                          </div>
                        ))}
                      </div>
                    </Card>
                  )
                })
              )}
            </div>
          )}

          {tab === 'invitations' && isOwner && (
            <Card padding="none">
              <div className="flex flex-wrap items-center justify-between gap-2 border-b border-[var(--border)] px-5 py-4">
                <h2 className="flex items-center gap-2 text-lg font-semibold">
                  <UserPlus className="h-5 w-5 text-[var(--accent)]" /> Отправленные приглашения
                </h2>
                <Button size="sm" variant="secondary" onClick={() => setInviteOpen(true)}>
                  <Plus className="h-4 w-4" /> Пригласить
                </Button>
              </div>
              {sent.loading ? (
                <p className="py-10 text-center text-sm text-[var(--muted)]">Загружаем…</p>
              ) : (sent.data?.length ?? 0) === 0 ? (
                <EmptyState
                  icon={UserPlus}
                  title="Приглашений пока нет"
                  description="Пригласите пилота — он получит уведомление и сможет вступить в команду."
                  className="m-4 border-0"
                />
              ) : (
                <div className="divide-y divide-[var(--border)]">
                  {sent.data?.map((invitation) => {
                    const meta = invitationStatusMeta[invitation.status]
                    return (
                      <div key={invitation.id} className="flex flex-wrap items-center gap-3 px-5 py-3.5">
                        <div className="min-w-0 flex-1">
                          <Link
                            to={`/drivers/${invitation.invitedDriverId}`}
                            className="text-sm font-semibold hover:text-[var(--accent)]"
                          >
                            {invitation.invitedNickName}
                          </Link>
                          <p className="text-xs text-[var(--muted)]">
                            Отправлено {formatDate(invitation.createdAt)}
                            {invitation.expiresAt
                              ? ` · до ${formatDate(invitation.expiresAt)}`
                              : ''}
                          </p>
                        </div>
                        <Badge tone={meta.tone}>{meta.label}</Badge>
                        {invitation.status === 'Invited' && (
                          <Button
                            size="sm"
                            variant="ghost"
                            className="text-[var(--danger)]"
                            onClick={() => cancelInvitation(invitation.id)}
                          >
                            Отменить
                          </Button>
                        )}
                      </div>
                    )
                  })}
                </div>
              )}
            </Card>
          )}
        </div>

        <div className="space-y-4">
          <Card>
            <h3 className="flex items-center gap-2 text-sm font-bold uppercase tracking-wide text-[var(--muted)]">
              <Shield className="h-4 w-4" /> О команде
            </h3>
            <dl className="mt-4 space-y-3 text-sm">
              <div className="flex items-center justify-between gap-3">
                <dt className="text-[var(--muted)]">Тег</dt>
                <dd className="font-mono font-bold text-[var(--accent)]">[{data.tag}]</dd>
              </div>
              <div className="flex items-center justify-between gap-3">
                <dt className="text-[var(--muted)]">Средний Elo</dt>
                <dd className="font-display font-bold">{Math.round(data.averageRating)}</dd>
              </div>
              <div className="flex items-center justify-between gap-3">
                <dt className="text-[var(--muted)]">Гонок</dt>
                <dd>{data.racesCount}</dd>
              </div>
              <div className="flex items-center justify-between gap-3">
                <dt className="text-[var(--muted)]">Участников</dt>
                <dd>{members.data?.totalCount ?? '—'}</dd>
              </div>
              <div className="flex items-center justify-between gap-3">
                <dt className="text-[var(--muted)]">Заявок</dt>
                <dd>{entries.data?.length ?? 0}</dd>
              </div>
            </dl>
          </Card>

          {(isOwner || isMember) && (
            <Card>
              <h3 className="flex items-center gap-2 text-sm font-bold uppercase tracking-wide text-[var(--muted)]">
                <Settings className="h-4 w-4" /> Управление
              </h3>
              <div className="mt-4 space-y-2">
                {isOwner && (
                  <>
                    <Button variant="secondary" className="w-full justify-start" onClick={() => setEditOpen(true)}>
                      <Pencil className="h-4 w-4" /> Настройки команды
                    </Button>
                    <Button variant="secondary" className="w-full justify-start" onClick={() => setInviteOpen(true)}>
                      <UserPlus className="h-4 w-4" /> Пригласить пилота
                    </Button>
                    <Button variant="secondary" className="w-full justify-start" onClick={() => openEntry()}>
                      <Flag className="h-4 w-4" /> Заявить машину
                    </Button>
                    <Button
                      variant="danger"
                      className="w-full justify-start"
                      onClick={() => setConfirmState({ type: 'delete-team' })}
                    >
                      <Trash2 className="h-4 w-4" /> Удалить команду
                    </Button>
                  </>
                )}
                {isMember && !isOwner && (
                  <Button
                    variant="danger"
                    className="w-full justify-start"
                    onClick={() => setConfirmState({ type: 'leave' })}
                  >
                    <LogOut className="h-4 w-4" /> Покинуть команду
                  </Button>
                )}
              </div>
            </Card>
          )}

          {!isAuthenticated && (
            <Card>
              <p className="text-sm text-[var(--muted)]">
                Войдите через Steam, чтобы вступить в команду или управлять своей.
              </p>
            </Card>
          )}
        </div>
      </div>

      <TeamFormModal
        open={editOpen}
        onClose={() => setEditOpen(false)}
        team={data}
        onSaved={() => team.reload()}
      />

      <InviteDriverModal
        open={inviteOpen}
        onClose={() => setInviteOpen(false)}
        teamId={id}
        memberIds={members.data?.items.map((member) => member.driverId) ?? []}
        onInvited={() => sent.reload()}
      />

      <TeamEntryModal
        open={entryOpen}
        onClose={closeEntryModal}
        teamId={id}
        members={members.data?.items ?? []}
        initialRaceId={initialRaceId}
        entry={editingEntry}
        onSaved={() => {
          entries.reload()
          team.reload()
        }}
      />

      <Modal
        open={Boolean(confirmState)}
        onClose={() => setConfirmState(null)}
        title="Подтвердите действие"
        footer={
          <>
            <Button variant="ghost" onClick={() => setConfirmState(null)}>
              Отмена
            </Button>
            <Button variant="danger" loading={confirmLoading} onClick={executeConfirm}>
              Подтвердить
            </Button>
          </>
        }
      >
        <p className="text-sm text-[var(--text-secondary)]">{confirmText}</p>
      </Modal>

      <Modal
        open={transferOpen}
        onClose={() => setTransferOpen(false)}
        title="Передать владение"
        description="Новый владелец получит полные права. Вы станете обычным участником."
        footer={
          <>
            <Button variant="ghost" onClick={() => setTransferOpen(false)}>
              Отмена
            </Button>
            <Button loading={transferLoading} onClick={transferOwnership}>
              <Check className="h-4 w-4" /> Передать
            </Button>
          </>
        }
      >
        <div className="space-y-1.5">
          {otherMembers.length === 0 ? (
            <p className="text-sm text-[var(--muted)]">
              В команде нет других участников — передать владение некому.
            </p>
          ) : (
            otherMembers.map((member) => (
              <label
                key={member.id}
                className={cn(
                  'flex cursor-pointer items-center gap-3 rounded-xl border px-3 py-2.5 transition-colors',
                  transferDriverId === String(member.driverId)
                    ? 'border-[var(--accent)]/40 bg-[var(--accent-soft)]'
                    : 'border-[var(--border)] hover:bg-[var(--bg-card-hover)]'
                )}
              >
                <input
                  type="radio"
                  name="new-owner"
                  value={member.driverId}
                  checked={transferDriverId === String(member.driverId)}
                  onChange={(event) => setTransferDriverId(event.target.value)}
                  className="h-4 w-4 accent-[var(--accent)]"
                />
                <Avatar src={member.avatarUrl} name={member.fullName || member.nickName} size="xs" />
                <span className="min-w-0 flex-1 truncate text-sm font-medium">
                  {member.fullName || member.nickName}
                </span>
                <span className="font-display text-xs font-bold">{member.rating}</span>
              </label>
            ))
          )}
        </div>
      </Modal>
    </div>
  )
}

function Stat({
  label,
  value,
  icon: Icon,
}: {
  label: string
  value: string | number
  icon: typeof Trophy
}) {
  return (
    <div className="min-w-0 rounded-xl border border-[var(--border)] bg-[var(--bg-input)]/60 px-2 py-2 text-center sm:px-3 sm:py-2.5">
      <Icon className="mx-auto h-3.5 w-3.5 text-[var(--muted)]" />
      <p className="mt-1 font-display text-lg font-bold leading-none">{value}</p>
      <p className="mt-1 text-[10px] uppercase tracking-wide text-[var(--muted)]">{label}</p>
    </div>
  )
}
