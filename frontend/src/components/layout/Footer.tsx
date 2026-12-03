import { Link } from 'react-router-dom'
import { Gauge, MessageCircle, Code2 } from 'lucide-react'

const columns = [
  {
    title: 'Платформа',
    links: [
      { to: '/races', label: 'Гонки' },
      { to: '/teams', label: 'Команды' },
      { to: '/drivers', label: 'Пилоты' },
    ],
  },
  {
    title: 'Аккаунт',
    links: [
      { to: '/profile', label: 'Профиль' },
      { to: '/notifications', label: 'Уведомления' },
      { to: '/invitations', label: 'Приглашения' },
    ],
  },
]

export function Footer() {
  return (
    <footer className="mt-16 border-t border-[var(--border)] bg-[var(--bg-elev)]">
      <div className="container grid gap-10 py-12 md:grid-cols-[1.4fr_1fr_1fr]">
        <div>
          <Link to="/" className="flex items-center gap-2.5">
            <span className="flex h-9 w-9 items-center justify-center rounded-xl bg-[var(--accent)] text-[var(--accent-ink)]">
              <Gauge className="h-5 w-5" strokeWidth={2.5} />
            </span>
            <span className="font-display text-base font-bold">ApexGrid</span>
          </Link>
          <p className="mt-4 max-w-sm text-sm leading-relaxed text-[var(--muted)]">
            Платформа любительского симрейсинга: гонки, команды, заявки, результаты и
            рейтинг Elo в одном месте.
          </p>
          <div className="mt-5 flex items-center gap-2">
            <a
              href="https://github.com"
              target="_blank"
              rel="noreferrer"
              className="flex h-9 w-9 items-center justify-center rounded-lg border border-[var(--border)] text-[var(--muted)] transition-colors hover:border-[var(--border-strong)] hover:text-[var(--text)]"
              aria-label="GitHub"
            >
              <Code2 className="h-4 w-4" />
            </a>
            <a
              href="https://t.me"
              target="_blank"
              rel="noreferrer"
              className="flex h-9 w-9 items-center justify-center rounded-lg border border-[var(--border)] text-[var(--muted)] transition-colors hover:border-[var(--border-strong)] hover:text-[var(--text)]"
              aria-label="Telegram"
            >
              <MessageCircle className="h-4 w-4" />
            </a>
          </div>
        </div>

        {columns.map((column) => (
          <div key={column.title}>
            <h3 className="text-[11px] font-bold uppercase tracking-[0.18em] text-[var(--muted)]">
              {column.title}
            </h3>
            <ul className="mt-4 space-y-2.5">
              {column.links.map((link) => (
                <li key={link.to}>
                  <Link
                    to={link.to}
                    className="text-sm text-[var(--text-secondary)] transition-colors hover:text-[var(--accent)]"
                  >
                    {link.label}
                  </Link>
                </li>
              ))}
            </ul>
          </div>
        ))}
      </div>

      <div className="border-t border-[var(--border)]">
        <div className="container flex flex-wrap items-center justify-between gap-3 py-5 text-xs text-[var(--muted)]">
          <p>© {new Date().getFullYear()} ApexGrid. Все права защищены.</p>
          <p>Steam OpenID · Elo · Kafka · .NET</p>
        </div>
      </div>
    </footer>
  )
}
