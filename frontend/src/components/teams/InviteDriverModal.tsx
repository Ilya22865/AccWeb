import { useState } from 'react'
import { Search, Send, UserPlus } from 'lucide-react'
import { ApiError, driversApi, teamsApi } from '@/lib/api'
import { useApi } from '@/hooks/useApi'
import { useDebouncedValue } from '@/hooks/useDebounce'
import { useToast } from '@/components/ui/Toast'
import { Modal } from '@/components/ui/Modal'
import { Button } from '@/components/ui/Button'
import { Input } from '@/components/ui/Input'
import { Avatar } from '@/components/ui/Avatar'
import { CountryFlag } from '@/components/ui/CountryFlag'
import { Skeleton } from '@/components/ui/Loading'
import { EmptyState } from '@/components/ui/EmptyState'

interface InviteDriverModalProps {
  open: boolean
  onClose: () => void
  teamId: number
  memberIds: number[]
  onInvited: () => void
}

export function InviteDriverModal({
  open,
  onClose,
  teamId,
  memberIds,
  onInvited,
}: InviteDriverModalProps) {
  const toast = useToast()
  const [search, setSearch] = useState('')
  const debounced = useDebouncedValue(search, 300)
  const [sending, setSending] = useState<number | null>(null)

  const drivers = useApi(() => driversApi.list(1, 20, debounced), [debounced, open])

  const invite = async (driverId: number) => {
    setSending(driverId)
    try {
      await teamsApi.sendInvitation(teamId, driverId)
      toast.success('Приглашение отправлено')
      onInvited()
    } catch (caught) {
      toast.error('Ошибка', caught instanceof ApiError ? caught.message : 'Не удалось пригласить')
    } finally {
      setSending(null)
    }
  }

  return (
    <Modal
      open={open}
      onClose={onClose}
      title="Пригласить пилота"
      description="Приглашение действует 7 дней. Пилот получит уведомление."
    >
      <div className="space-y-4">
        <div className="relative">
          <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-[var(--muted)]" />
          <Input
            value={search}
            onChange={(event) => setSearch(event.target.value)}
            placeholder="Ник или имя пилота"
            className="pl-9"
            autoFocus
          />
        </div>

        {drivers.loading ? (
          <div className="space-y-2">
            {Array.from({ length: 5 }).map((_, index) => (
              <Skeleton key={index} className="h-14" />
            ))}
          </div>
        ) : (drivers.data?.items.length ?? 0) === 0 ? (
          <EmptyState
            icon={UserPlus}
            title="Пилоты не найдены"
            description="Попробуйте другой запрос."
            className="py-8"
          />
        ) : (
          <div className="max-h-80 space-y-1 overflow-y-auto">
            {drivers.data?.items.map((driver) => {
              const alreadyMember = memberIds.includes(driver.id)
              return (
                <div
                  key={driver.id}
                  className="flex items-center gap-3 rounded-xl border border-transparent px-2 py-2 hover:border-[var(--border)] hover:bg-[var(--bg-card-hover)]"
                >
                  <Avatar
                    src={driver.avatarUrl}
                    name={driver.fullName || driver.nickName}
                    size="sm"
                  />
                  <div className="min-w-0 flex-1">
                    <p className="flex items-center gap-1.5 truncate text-sm font-semibold">
                      {driver.fullName || driver.nickName}
                      <CountryFlag code={driver.country} />
                    </p>
                    <p className="truncate text-xs text-[var(--muted)]">
                      @{driver.nickName} · {driver.rating} Elo
                    </p>
                  </div>
                  <Button
                    size="sm"
                    variant={alreadyMember ? 'ghost' : 'soft'}
                    disabled={alreadyMember}
                    loading={sending === driver.id}
                    onClick={() => invite(driver.id)}
                  >
                    {alreadyMember ? 'В команде' : <><Send className="h-3.5 w-3.5" /> Пригласить</>}
                  </Button>
                </div>
              )
            })}
          </div>
        )}
      </div>
    </Modal>
  )
}
