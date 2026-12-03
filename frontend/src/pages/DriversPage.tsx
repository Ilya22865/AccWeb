import { useState } from 'react'
import { Search, Trophy, Users } from 'lucide-react'
import { driversApi } from '@/lib/api'
import { useApi } from '@/hooks/useApi'
import { useDebouncedValue } from '@/hooks/useDebounce'
import { Input } from '@/components/ui/Input'
import { PageLoader } from '@/components/ui/Loading'
import { PageHeader } from '@/components/ui/SectionHeading'
import { Pagination } from '@/components/ui/Pagination'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorState } from '@/components/common/ErrorState'
import { DriverCard } from '@/components/common/DriverCard'

export function DriversPage() {
  const [page, setPage] = useState(1)
  const [search, setSearch] = useState('')
  const debounced = useDebouncedValue(search, 350)

  const drivers = useApi(() => driversApi.list(page, 18, debounced), [page, debounced])

  return (
    <div className="container py-8 sm:py-10">
      <PageHeader
        eyebrow="Рейтинг"
        title="Пилоты"
        description="Все участники платформы, отсортированные по рейтингу Elo. Найдите пилота по нику или имени."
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
            placeholder="Ник или имя пилота"
            className="pl-9"
          />
        </div>
      </div>

      {drivers.loading ? (
        <PageLoader label="Загружаем пилотов…" />
      ) : drivers.error ? (
        <ErrorState error={drivers.error} onRetry={drivers.reload} />
      ) : (drivers.data?.items.length ?? 0) === 0 ? (
        <EmptyState
          icon={Trophy}
          title="Пилотов не найдено"
          description={
            debounced
              ? 'Попробуйте изменить запрос.'
              : 'Как только участники войдут через Steam, они появятся в рейтинге.'
          }
        />
      ) : (
        <>
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
            {drivers.data?.items.map((driver) => (
              <DriverCard key={driver.id} driver={driver} />
            ))}
          </div>
          <Pagination
            page={drivers.data?.page ?? page}
            totalPages={drivers.data?.totalPages ?? 1}
            totalCount={drivers.data?.totalCount}
            onChange={setPage}
          />
        </>
      )}

      <div className="mt-10 flex items-center gap-2 text-xs text-[var(--muted)]">
        <Users className="h-3.5 w-3.5" />
        Рейтинг пересчитывается автоматически после каждой завершённой гонки.
      </div>
    </div>
  )
}
