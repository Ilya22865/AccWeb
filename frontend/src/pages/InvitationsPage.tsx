import { useState } from 'react'
import { Link } from 'react-router-dom'
import { Check, Clock, Mail, Shield, X } from 'lucide-react'
import type { MyInvitationResponse } from '@/lib/types'
import { ApiError, teamsApi } from '@/lib/api'
import { timeAgo } from '@/lib/format'
import { useApi } from '@/hooks/useApi'
import { useToast } from '@/components/ui/Toast'
import { Avatar } from '@/components/ui/Avatar'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { PageLoader } from '@/components/ui/Loading'
import { PageHeader } from '@/components/ui/SectionHeading'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorState } from '@/components/common/ErrorState'

export function InvitationsPage() {
  const toast = useToast()
  const [processing, setProcessing] = useState<number | null>(null)

  const invitations = useApi(() => teamsApi.invitations(), [])

  const respond = async (invitation: MyInvitationResponse, accept: boolean) => {
    setProcessing(invitation.id)
    try {
      await teamsApi.respondInvitation(invitation.id, accept ? 'Accepted' : 'Rejected')
      toast.success(accept ? 'Вы вступили в команду' : 'Приглашение отклонено')
      invitations.reload()
    } catch (caught) {
      toast.error('Ошибка', caught instanceof ApiError ? caught.message : 'Попробуйте ещё раз')
    } finally {
      setProcessing(null)
    }
  }

  return (
    <div className="container py-8 sm:py-10">
      <PageHeader
        eyebrow="Команды"
        title="Приглашения"
        description="Вас пригласили в команду. Принять можно только одно приглашение — затем вы уже будете в составе."
      />

      {invitations.loading ? (
        <PageLoader label="Загружаем приглашения…" />
      ) : invitations.error ? (
        <ErrorState error={invitations.error} onRetry={invitations.reload} />
      ) : (invitations.data?.length ?? 0) === 0 ? (
        <EmptyState
          icon={Mail}
          title="Приглашений нет"
          description="Когда владелец команды пригласит вас, приглашение появится здесь и в уведомлениях."
          action={
            <Link to="/teams">
              <Button variant="secondary">
                <Shield className="h-4 w-4" /> Смотреть команды
              </Button>
            </Link>
          }
        />
      ) : (
        <div className="grid gap-3 lg:grid-cols-2">
          {invitations.data?.map((invitation) => (
            <Card key={invitation.id} className="flex flex-col">
              <div className="flex items-center gap-3">
                <Avatar
                  src={invitation.teamAvatarUrl}
                  name={invitation.teamName}
                  size="lg"
                />
                <div className="min-w-0 flex-1">
                  <p className="font-mono text-[10px] font-bold uppercase tracking-[0.16em] text-[var(--accent)]">
                    [{invitation.teamTag}]
                  </p>
                  <h3 className="truncate text-lg font-semibold">{invitation.teamName}</h3>
                  <p className="text-xs text-[var(--muted)]">
                    Пригласил{' '}
                    <Link
                      to={`/drivers/${invitation.invitedByDriverId}`}
                      className="font-semibold hover:text-[var(--accent)]"
                    >
                      {invitation.invitedByNickName}
                    </Link>
                  </p>
                </div>
              </div>

              <div className="mt-4 flex flex-wrap items-center gap-x-4 gap-y-1 text-xs text-[var(--muted)]">
                <span className="inline-flex items-center gap-1.5">
                  <Clock className="h-3.5 w-3.5" /> {timeAgo(invitation.createdAt)}
                </span>
                {invitation.expiresAt && (
                  <span className="inline-flex items-center gap-1.5">
                    Действует до {new Date(invitation.expiresAt).toLocaleDateString('ru-RU')}
                  </span>
                )}
              </div>

              <div className="mt-5 flex gap-2">
                <Button
                  className="flex-1"
                  loading={processing === invitation.id}
                  onClick={() => respond(invitation, true)}
                >
                  <Check className="h-4 w-4" /> Принять
                </Button>
                <Button
                  variant="secondary"
                  className="flex-1"
                  disabled={processing === invitation.id}
                  onClick={() => respond(invitation, false)}
                >
                  <X className="h-4 w-4" /> Отклонить
                </Button>
              </div>
            </Card>
          ))}
        </div>
      )}
    </div>
  )
}
