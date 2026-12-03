import { useEffect } from 'react'
import { Link, Navigate, useLocation } from 'react-router-dom'
import { ArrowRight, CheckCircle2, Gauge, ShieldCheck, Trophy, Users } from 'lucide-react'
import { useAuth } from '@/context/AuthContext'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'

const features = [
  { icon: Trophy, title: 'Рейтинг Elo', text: 'Прозрачный пересчёт после каждой гонки.' },
  { icon: Users, title: 'Команды', text: 'Приглашения, состав и заявки на гонки.' },
  { icon: Gauge, title: 'Календарь', text: 'Статусы регистрации и результаты.' },
]

export function LoginPage() {
  const { isAuthenticated, loginWithSteam } = useAuth()
  const location = useLocation()
  const returnTo =
    new URLSearchParams(location.search).get('returnTo') ?? undefined

  useEffect(() => {
    document.title = 'Вход — ApexGrid'
  }, [])

  if (isAuthenticated) return <Navigate to={returnTo ?? '/'} replace />

  return (
    <div className="container flex min-h-[70vh] items-center justify-center py-12">
      <div className="grid w-full max-w-4xl gap-6 lg:grid-cols-[1.1fr_0.9fr]">
        <Card padding="lg" className="relative overflow-hidden">
          <div className="hero-glow -right-10 -top-10 h-40 w-40 bg-[var(--accent)]/15" />
          <div className="relative">
            <span className="inline-flex items-center gap-2 rounded-full border border-[var(--accent)]/25 bg-[var(--accent-soft)] px-3 py-1.5 text-[11px] font-bold uppercase tracking-[0.14em] text-[var(--accent)]">
              <ShieldCheck className="h-3.5 w-3.5" /> Steam OpenID
            </span>
            <h1 className="mt-5 text-3xl font-bold sm:text-4xl">Вход в ApexGrid</h1>
            <p className="mt-3 text-sm leading-relaxed text-[var(--text-secondary)]">
              Авторизация проходит через Steam. Мы получаем только публичный профиль — ник и
              аватар. Пароль остаётся на стороне Steam.
            </p>

            <Button
              size="lg"
              className="mt-7 w-full"
              onClick={() => loginWithSteam(returnTo)}
            >
              <SteamIcon className="h-5 w-5" />
              Войти через Steam
              <ArrowRight className="h-4 w-4" />
            </Button>

            <p className="mt-4 text-xs leading-relaxed text-[var(--muted)]">
              Продолжая, вы соглашаетесь с правилами платформы. Профиль пилота создаётся
              автоматически после первого входа.
            </p>
          </div>
        </Card>

        <div className="space-y-3">
          {features.map((feature) => (
            <div
              key={feature.title}
              className="flex items-start gap-3 rounded-2xl border border-[var(--border)] bg-[var(--bg-card)] p-4"
            >
              <div className="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-[var(--accent-soft)] text-[var(--accent)]">
                <feature.icon className="h-5 w-5" />
              </div>
              <div>
                <p className="font-semibold">{feature.title}</p>
                <p className="mt-0.5 text-sm text-[var(--muted)]">{feature.text}</p>
              </div>
            </div>
          ))}
          <div className="flex items-center gap-2 rounded-2xl border border-[var(--border)] bg-[var(--bg-card)] p-4 text-sm text-[var(--muted)]">
            <CheckCircle2 className="h-4 w-4 shrink-0 text-[var(--accent)]" />
            Никаких паролей и форм регистрации.
          </div>
          <Link
            to="/"
            className="block rounded-2xl border border-[var(--border)] bg-[var(--bg-card)] p-4 text-sm font-semibold text-[var(--text-secondary)] transition-colors hover:border-[var(--border-strong)] hover:text-[var(--text)]"
          >
            ← Вернуться на главную
          </Link>
        </div>
      </div>
    </div>
  )
}

function SteamIcon({ className }: { className?: string }) {
  return (
    <svg viewBox="0 0 24 24" fill="currentColor" className={className} aria-hidden="true">
      <path d="M11.979 0C5.678 0 .511 4.86 0 11.019l6.453 2.67a3.35 3.35 0 0 1 1.907-.596c.112 0 .223.006.333.017l2.87-4.157v-.058a4.478 4.478 0 1 1 4.478 4.478h-.103l-4.1 2.927c0 .093.006.187.006.281a3.365 3.365 0 0 1-6.616 1.043L0 15.576V12a12 12 0 1 0 11.979-12Zm0 2.16a9.84 9.84 0 1 1-6.415 17.31l2.186.906a3.36 3.36 0 0 0 4.902 1.335 3.36 3.36 0 0 0 1.397-3.987l2.62-1.85a4.48 4.48 0 0 0 4.666-4.456 4.478 4.478 0 0 0-4.478-4.478 4.478 4.478 0 0 0-4.478 4.478c0 .28.026.556.076.822l-2.926 4.09a3.36 3.36 0 0 0-3.32 2.947l-1.696-.703A9.84 9.84 0 0 1 11.98 2.16Zm.002 3.322a3.359 3.359 0 0 0-3.358 3.358 3.359 3.359 0 0 0 3.358 3.358 3.359 3.359 0 0 0 3.358-3.358 3.359 3.359 0 0 0-3.358-3.358Zm0 1.44a1.918 1.918 0 1 1 0 3.836 1.918 1.918 0 0 1 0-3.836Z" />
    </svg>
  )
}
