import { useLocation } from 'react-router-dom'
import { ShieldAlert } from 'lucide-react'
import { useAuth } from '@/context/AuthContext'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { PageLoader } from '@/components/ui/Loading'

/** Пускает только администраторов; остальным показывает понятный отказ. */
export function RequireAdmin({ children }: { children: React.ReactNode }) {
  const { user, isAuthenticated, initializing, loginWithSteam } = useAuth()
  const location = useLocation()

  if (initializing) return <PageLoader label="Проверяем права…" />

  if (!isAuthenticated) {
    return (
      <div className="container flex min-h-[60vh] items-center justify-center py-16">
        <Card className="w-full max-w-md text-center" padding="lg">
          <div className="mx-auto mb-5 flex h-14 w-14 items-center justify-center rounded-2xl bg-[var(--accent-soft)] text-[var(--accent)]">
            <ShieldAlert className="h-7 w-7" />
          </div>
          <h1 className="text-xl font-bold">Нужен вход через Steam</h1>
          <p className="mt-2 text-sm text-[var(--muted)]">
            Админ-панель доступна только администраторам платформы.
          </p>
          <Button
            className="mt-6 w-full"
            onClick={() => loginWithSteam(location.pathname + location.search)}
          >
            Войти через Steam
          </Button>
        </Card>
      </div>
    )
  }

  if (user?.role !== 'Admin') {
    return (
      <div className="container flex min-h-[60vh] items-center justify-center py-16">
        <Card className="w-full max-w-md text-center" padding="lg">
          <div className="mx-auto mb-5 flex h-14 w-14 items-center justify-center rounded-2xl bg-[var(--danger-soft)] text-[var(--danger)]">
            <ShieldAlert className="h-7 w-7" />
          </div>
          <h1 className="text-xl font-bold">Недостаточно прав</h1>
          <p className="mt-2 text-sm text-[var(--muted)]">
            Этот раздел доступен только администраторам. Если вам нужен доступ, попросите
            владельца платформы добавить ваш SteamID в <code>ADMIN_STEAM_IDS</code>.
          </p>
        </Card>
      </div>
    )
  }

  return <>{children}</>
}
