import { useEffect, useRef, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { AlertTriangle, Loader2, ShieldCheck } from 'lucide-react'
import { ApiError } from '@/lib/api'
import { consumeReturnPath, useAuth } from '@/context/AuthContext'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'

export function AuthCallbackPage() {
  const { completeSteamLogin } = useAuth()
  const navigate = useNavigate()
  const started = useRef(false)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    if (started.current) return
    started.current = true

    const hash = new URLSearchParams(window.location.hash.replace(/^#/, ''))
    const code = hash.get('code')
    const hashError = hash.get('error')

    if (hashError) {
      setError(
        hashError === 'steam_validation_failed'
          ? 'Steam не подтвердил вход. Попробуйте ещё раз.'
          : 'Не удалось завершить вход через Steam.'
      )
      window.history.replaceState(null, '', window.location.pathname)
      return
    }

    if (!code) {
      setError('В ссылке нет кода авторизации.')
      return
    }

    window.history.replaceState(null, '', window.location.pathname)

    completeSteamLogin(code)
      .then(() => {
        navigate(consumeReturnPath(), { replace: true })
      })
      .catch((caught) => {
        setError(
          caught instanceof ApiError
            ? caught.message
            : 'Код входа истёк или уже использован. Попробуйте войти снова.'
        )
      })
  }, [completeSteamLogin, navigate])

  return (
    <div className="container flex min-h-[70vh] items-center justify-center py-12">
      <Card className="w-full max-w-md text-center" padding="lg">
        {error ? (
          <>
            <div className="mx-auto mb-5 flex h-14 w-14 items-center justify-center rounded-2xl bg-[var(--danger-soft)] text-[var(--danger)]">
              <AlertTriangle className="h-7 w-7" />
            </div>
            <h1 className="text-xl font-bold">Вход не завершён</h1>
            <p className="mt-2 text-sm text-[var(--muted)]">{error}</p>
            <div className="mt-6 flex flex-col gap-2">
              <Link to="/login">
                <Button className="w-full">Попробовать снова</Button>
              </Link>
              <Link to="/">
                <Button variant="ghost" className="w-full">
                  На главную
                </Button>
              </Link>
            </div>
          </>
        ) : (
          <>
            <div className="mx-auto mb-5 flex h-14 w-14 items-center justify-center rounded-2xl bg-[var(--accent-soft)] text-[var(--accent)]">
              <ShieldCheck className="h-7 w-7" />
            </div>
            <h1 className="text-xl font-bold">Завершаем вход</h1>
            <p className="mt-2 flex items-center justify-center gap-2 text-sm text-[var(--muted)]">
              <Loader2 className="h-4 w-4 animate-spin" />
              Обмениваем код на токены…
            </p>
          </>
        )}
      </Card>
    </div>
  )
}
