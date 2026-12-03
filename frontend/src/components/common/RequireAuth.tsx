import { useLocation } from 'react-router-dom'
import { LogIn, ShieldCheck } from 'lucide-react'
import { useAuth } from '@/context/AuthContext'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { PageLoader } from '@/components/ui/Loading'

export function RequireAuth({ children }: { children: React.ReactNode }) {
  const { isAuthenticated, initializing, loginWithSteam } = useAuth()
  const location = useLocation()

  if (initializing) return <PageLoader label="Проверяем сессию…" />

  if (!isAuthenticated) {
    return (
      <div className="container flex min-h-[60vh] items-center justify-center py-16">
        <Card className="w-full max-w-md text-center" padding="lg">
          <div className="mx-auto mb-5 flex h-14 w-14 items-center justify-center rounded-2xl bg-[var(--accent-soft)] text-[var(--accent)]">
            <ShieldCheck className="h-7 w-7" />
          </div>
          <h1 className="text-xl font-bold">Нужен вход через Steam</h1>
          <p className="mt-2 text-sm text-[var(--muted)]">
            Чтобы открыть эту страницу, войдите в аккаунт. Мы используем Steam OpenID — пароль
            остаётся на стороне Steam.
          </p>
          <Button
            className="mt-6 w-full"
            onClick={() => loginWithSteam(location.pathname + location.search)}
          >
            <LogIn className="h-4 w-4" />
            Войти через Steam
          </Button>
        </Card>
      </div>
    )
  }

  return <>{children}</>
}
