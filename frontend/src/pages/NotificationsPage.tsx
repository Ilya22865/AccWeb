import { useState } from 'react'
import { Link } from 'react-router-dom'
import {
  Bell,
  BellRing,
  CheckCheck,
  Flag,
  MailOpen,
  Shield,
  Trophy,
  UserCheck,
  UserX,
} from 'lucide-react'
import type { NotificationResponse, NotificationType } from '@/lib/types'
import { notificationsApi } from '@/lib/api'
import { timeAgo } from '@/lib/format'
import { useApi } from '@/hooks/useApi'
import { cn } from '@/lib/utils'
import { useToast } from '@/components/ui/Toast'
import { Button } from '@/components/ui/Button'
import { Badge } from '@/components/ui/Badge'
import { PageLoader } from '@/components/ui/Loading'
import { PageHeader } from '@/components/ui/SectionHeading'
import { Pagination } from '@/components/ui/Pagination'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorState } from '@/components/common/ErrorState'

const typeMeta: Record<
  NotificationType,
  { icon: typeof Bell; tone: 'accent' | 'success' | 'warning' | 'danger' | 'info' | 'muted' }
> = {
  InvitationReceived: { icon: MailOpen, tone: 'warning' },
  InvitationAccepted: { icon: UserCheck, tone: 'success' },
  InvitationRejected: { icon: UserX, tone: 'danger' },
  EntryConfirmed: { icon: Flag, tone: 'accent' },
  RaceFinished: { icon: Trophy, tone: 'info' },
  RaceCancelled: { icon: Shield, tone: 'danger' },
}

export function NotificationsPage() {
  const toast = useToast()
  const [page, setPage] = useState(1)
  const [unreadOnly, setUnreadOnly] = useState(false)

  const notifications = useApi(
    () => notificationsApi.list(unreadOnly, page, 20),
    [page, unreadOnly]
  )
  const unread = useApi(() => notificationsApi.unreadCount(), [])

  const markRead = async (notification: NotificationResponse) => {
    if (notification.isRead) return
    try {
      await notificationsApi.markRead(notification.id)
      notifications.setData(
        notifications.data
          ? {
              ...notifications.data,
              items: notifications.data.items.map((item) =>
                item.id === notification.id ? { ...item, isRead: true } : item
              ),
            }
          : null
      )
      unread.reload()
    } catch {
      toast.error('Не удалось отметить уведомление')
    }
  }

  const markAll = async () => {
    try {
      await notificationsApi.markAllRead()
      notifications.reload()
      unread.reload()
      toast.success('Все уведомления прочитаны')
    } catch {
      toast.error('Не удалось отметить уведомления')
    }
  }

  return (
    <div className="container py-8 sm:py-10">
      <PageHeader
        eyebrow="Аккаунт"
        title="Уведомления"
        description="Приглашения в команды, подтверждения заявок и результаты гонок."
        action={
          <div className="flex items-center gap-2">
            <Badge tone={unread.data?.count ? 'accent' : 'muted'}>
              <BellRing className="h-3 w-3" />
              {unread.data?.count ?? 0} новых
            </Badge>
            <Button variant="secondary" size="sm" onClick={markAll}>
              <CheckCheck className="h-4 w-4" /> Прочитать все
            </Button>
          </div>
        }
      />

      <div className="mb-6 flex flex-wrap items-center gap-2">
        <Button
          variant={unreadOnly ? 'secondary' : 'soft'}
          size="sm"
          onClick={() => {
            setUnreadOnly(false)
            setPage(1)
          }}
        >
          Все
        </Button>
        <Button
          variant={unreadOnly ? 'soft' : 'secondary'}
          size="sm"
          onClick={() => {
            setUnreadOnly(true)
            setPage(1)
          }}
        >
          Только непрочитанные
        </Button>
      </div>

      {notifications.loading ? (
        <PageLoader label="Загружаем уведомления…" />
      ) : notifications.error ? (
        <ErrorState error={notifications.error} onRetry={notifications.reload} />
      ) : (notifications.data?.items.length ?? 0) === 0 ? (
        <EmptyState
          icon={Bell}
          title="Уведомлений нет"
          description={
            unreadOnly
              ? 'Все уведомления прочитаны.'
              : 'Здесь появятся приглашения в команды и новости гонок.'
          }
        />
      ) : (
        <>
          <div className="space-y-2">
            {notifications.data?.items.map((notification) => {
              const meta = typeMeta[notification.type]
              const Icon = meta.icon
              const link = notification.raceId
                ? `/races/${notification.raceId}`
                : notification.teamId
                  ? `/teams/${notification.teamId}`
                  : null

              const content = (
                <div
                  className={cn(
                    'flex items-start gap-3 rounded-2xl border p-4 transition-colors',
                    notification.isRead
                      ? 'border-[var(--border)] bg-[var(--bg-card)]'
                      : 'border-[var(--accent)]/25 bg-[var(--accent-soft)]'
                  )}
                >
                  <div className="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-[var(--bg-elev)]">
                    <Icon className="h-5 w-5 text-[var(--accent)]" />
                  </div>
                  <div className="min-w-0 flex-1">
                    <div className="flex flex-wrap items-center gap-2">
                      <p className="text-sm font-semibold">{notification.title}</p>
                      {!notification.isRead && <Badge tone="accent">Новое</Badge>}
                    </div>
                    {notification.body && (
                      <p className="mt-1 text-sm text-[var(--text-secondary)]">
                        {notification.body}
                      </p>
                    )}
                    <p className="mt-1.5 text-xs text-[var(--muted)]">
                      {timeAgo(notification.createdAt)}
                    </p>
                  </div>
                  {!notification.isRead && (
                    <button
                      onClick={(event) => {
                        event.preventDefault()
                        event.stopPropagation()
                        void markRead(notification)
                      }}
                      className="rounded-lg p-2 text-[var(--muted)] transition-colors hover:bg-[var(--bg-card-hover)] hover:text-[var(--accent)]"
                      aria-label="Отметить прочитанным"
                    >
                      <CheckCheck className="h-4 w-4" />
                    </button>
                  )}
                </div>
              )

              return link ? (
                <Link
                  key={notification.id}
                  to={link}
                  onClick={() => void markRead(notification)}
                  className="block"
                >
                  {content}
                </Link>
              ) : (
                <div key={notification.id} onClick={() => void markRead(notification)}>
                  {content}
                </div>
              )
            })}
          </div>

          <Pagination
            page={notifications.data?.page ?? page}
            totalPages={notifications.data?.totalPages ?? 1}
            totalCount={notifications.data?.totalCount}
            onChange={setPage}
          />
        </>
      )}
    </div>
  )
}
