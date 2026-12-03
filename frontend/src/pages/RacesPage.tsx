import { useState } from 'react'
import { useLocation } from 'react-router-dom'
import { Flag, Plus } from 'lucide-react'
import type { RaceStatus } from '@/lib/types'
import { racesApi } from '@/lib/api'
import { useApi } from '@/hooks/useApi'
import { useAuth } from '@/context/AuthContext'
import { cn } from '@/lib/utils'
import { Button } from '@/components/ui/Button'
import { PageLoader } from '@/components/ui/Loading'
import { PageHeader } from '@/components/ui/SectionHeading'
import { Pagination } from '@/components/ui/Pagination'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorState } from '@/components/common/ErrorState'
import { RaceCard } from '@/components/common/RaceCard'
import { RaceFormModal } from '@/components/races/RaceFormModal'

const filters: { key: RaceStatus | 'all'; label: string }[] = [
  { key: 'all', label: 'Все' },
  { key: 'Scheduled', label: 'Регистрация открыта' },
  { key: 'RegistrationClosed', label: 'Заявки закрыты' },
  { key: 'InProgress', label: 'Идут' },
  { key: 'Finished', label: 'Завершены' },
  { key: 'Cancelled', label: 'Отменены' },
]

export function RacesPage() {
  const { isAuthenticated, loginWithSteam } = useAuth()
  const location = useLocation()
  const [page, setPage] = useState(1)
  const [includeCancelled, setIncludeCancelled] = useState(false)
  const [status, setStatus] = useState<RaceStatus | 'all'>('all')
  const [createOpen, setCreateOpen] = useState(false)

  const races = useApi(
    () => racesApi.list(page, 12, includeCancelled, status === 'all' ? undefined : status),
    [page, includeCancelled, status]
  )

  const items = races.data?.items ?? []

  return (
    <div className="container py-8 sm:py-10">
      <PageHeader
        eyebrow="Календарь"
        title="Гонки"
        description="Расписание заездов, статусы регистрации и результаты. Создать гонку может любой авторизованный пилот, управляет ей создатель или администратор."
        action={
          <Button
            onClick={() =>
              isAuthenticated ? setCreateOpen(true) : loginWithSteam(location.pathname)
            }
          >
            <Plus className="h-4 w-4" />
            Создать гонку
          </Button>
        }
      />

      <div className="mb-6 flex flex-wrap items-center justify-between gap-3">
        <div className="no-scrollbar flex max-w-full items-center gap-1.5 overflow-x-auto">
          {filters.map((filter) => (
            <button
              key={filter.key}
              onClick={() => {
                setStatus(filter.key)
                setPage(1)
              }}
              className={cn(
                'shrink-0 rounded-lg px-3 py-2 text-xs font-semibold transition-colors',
                status === filter.key
                  ? 'bg-[var(--accent)] text-[var(--accent-ink)]'
                  : 'bg-[var(--bg-card)] text-[var(--text-secondary)] hover:bg-[var(--bg-card-hover)]'
              )}
            >
              {filter.label}
            </button>
          ))}
        </div>
        <label className="flex cursor-pointer items-center gap-2 text-sm text-[var(--text-secondary)]">
          <input
            type="checkbox"
            checked={includeCancelled}
            onChange={(event) => {
              setIncludeCancelled(event.target.checked)
              setPage(1)
            }}
            className="h-4 w-4 accent-[var(--accent)]"
          />
          Показывать отменённые
        </label>
      </div>

      {races.loading ? (
        <PageLoader label="Загружаем гонки…" />
      ) : races.error ? (
        <ErrorState error={races.error} onRetry={races.reload} />
      ) : items.length === 0 ? (
        <EmptyState
          icon={Flag}
          title="Гонок не найдено"
          description="Измените фильтр или создайте новую гонку — она сразу появится в календаре."
          action={
            <Button
              onClick={() =>
                isAuthenticated ? setCreateOpen(true) : loginWithSteam(location.pathname)
              }
            >
              <Plus className="h-4 w-4" />
              Создать гонку
            </Button>
          }
        />
      ) : (
        <>
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
            {items.map((race) => (
              <RaceCard key={race.id} race={race} />
            ))}
          </div>
          <Pagination
            page={races.data?.page ?? page}
            totalPages={races.data?.totalPages ?? 1}
            totalCount={races.data?.totalCount}
            onChange={setPage}
          />
        </>
      )}

      <RaceFormModal
        open={createOpen}
        onClose={() => setCreateOpen(false)}
        onSaved={() => races.reload()}
      />
    </div>
  )
}
