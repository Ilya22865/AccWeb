import { useState } from 'react'
import { useLocation } from 'react-router-dom'
import { Plus, Search, Shield, Users } from 'lucide-react'
import { teamsApi } from '@/lib/api'
import { useApi } from '@/hooks/useApi'
import { useDebouncedValue } from '@/hooks/useDebounce'
import { useAuth } from '@/context/AuthContext'
import { Button } from '@/components/ui/Button'
import { Input } from '@/components/ui/Input'
import { PageLoader } from '@/components/ui/Loading'
import { PageHeader } from '@/components/ui/SectionHeading'
import { Pagination } from '@/components/ui/Pagination'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorState } from '@/components/common/ErrorState'
import { TeamCard } from '@/components/common/TeamCard'
import { TeamFormModal } from '@/components/teams/TeamFormModal'

export function TeamsPage() {
  const { isAuthenticated, loginWithSteam } = useAuth()
  const location = useLocation()
  const [page, setPage] = useState(1)
  const [search, setSearch] = useState('')
  const [createOpen, setCreateOpen] = useState(false)
  const debounced = useDebouncedValue(search, 350)

  const teams = useApi(() => teamsApi.list(page, 12, debounced), [page, debounced])

  const items = teams.data?.items ?? []

  return (
    <div className="container py-8 sm:py-10">
      <PageHeader
        eyebrow="Составы"
        title="Команды"
        description="Составы, средний рейтинг и заявки на гонки. Один пилот — одна активная команда."
        action={
          <Button
            onClick={() =>
              isAuthenticated ? setCreateOpen(true) : loginWithSteam(location.pathname)
            }
          >
            <Plus className="h-4 w-4" />
            Создать команду
          </Button>
        }
      />

      <div className="mb-6 max-w-sm">
        <div className="relative">
          <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-[var(--muted)]" />
          <Input
            value={search}
            onChange={(event) => {
              setSearch(event.target.value)
              setPage(1)
            }}
            placeholder="Поиск по названию или тегу"
            className="pl-9"
          />
        </div>
      </div>

      {teams.loading ? (
        <PageLoader label="Загружаем команды…" />
      ) : teams.error ? (
        <ErrorState error={teams.error} onRetry={teams.reload} />
      ) : items.length === 0 ? (
        <EmptyState
          icon={Shield}
          title="Команд не найдено"
          description={
            debounced
              ? 'Попробуйте изменить запрос.'
              : 'Создайте первую команду и пригласите пилотов.'
          }
          action={
            <Button
              onClick={() =>
                isAuthenticated ? setCreateOpen(true) : loginWithSteam(location.pathname)
              }
            >
              <Users className="h-4 w-4" />
              Создать команду
            </Button>
          }
        />
      ) : (
        <>
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
            {items.map((team) => (
              <TeamCard key={team.id} team={team} />
            ))}
          </div>
          <Pagination
            page={teams.data?.page ?? page}
            totalPages={teams.data?.totalPages ?? 1}
            totalCount={teams.data?.totalCount}
            onChange={setPage}
          />
        </>
      )}

      <TeamFormModal
        open={createOpen}
        onClose={() => setCreateOpen(false)}
        onSaved={() => teams.reload()}
      />
    </div>
  )
}
