import { useEffect, useRef, useState } from 'react'
import { Link, NavLink, useLocation, useNavigate } from 'react-router-dom'
import {
  Bell,
  ChevronDown,
  Flag,
  Gauge,
  LogIn,
  LogOut,
  Menu,
  Moon,
  Shield,
  Sun,
  User,
  Users,
  X,
} from 'lucide-react'
import { useAuth } from '@/context/AuthContext'
import { useTheme } from '@/context/ThemeContext'
import { notificationsApi } from '@/lib/api'
import { cn } from '@/lib/utils'
import { Avatar } from '@/components/ui/Avatar'
import { Button } from '@/components/ui/Button'

const navLinks = [
  { to: '/', label: 'Главная', end: true },
  { to: '/races', label: 'Гонки' },
  { to: '/teams', label: 'Команды' },
  { to: '/drivers', label: 'Пилоты' },
]

function Logo() {
  return (
    <Link to="/" className="group flex min-w-0 items-center gap-2.5">
      <span className="relative flex h-9 w-9 shrink-0 items-center justify-center overflow-hidden rounded-xl bg-[var(--accent)] text-[var(--accent-ink)] shadow-[var(--glow)]">
        <Gauge className="h-5 w-5" strokeWidth={2.5} />
        <span className="absolute inset-x-0 bottom-0 h-1 bg-[var(--accent-ink)]/25" />
      </span>
      <span className="hidden min-w-0 leading-none min-[400px]:block">
        <span className="block truncate font-display text-base font-bold tracking-tight">
          ApexGrid
        </span>
        <span className="mt-1 block text-[9px] font-bold uppercase tracking-[0.24em] text-[var(--muted)]">
          sim racing
        </span>
      </span>
    </Link>
  )
}

export function Header() {
  const { user, isAuthenticated, loginWithSteam, logout } = useAuth()
  const { theme, toggleTheme } = useTheme()
  const location = useLocation()
  const navigate = useNavigate()

  const [mobileOpen, setMobileOpen] = useState(false)
  const [menuOpen, setMenuOpen] = useState(false)
  const [unread, setUnread] = useState(0)
  const menuRef = useRef<HTMLDivElement>(null)

  useEffect(() => {
    setMobileOpen(false)
    setMenuOpen(false)
  }, [location.pathname])

  useEffect(() => {
    if (!isAuthenticated) {
      setUnread(0)
      return
    }
    let active = true
    const load = () => {
      notificationsApi
        .unreadCount()
        .then((result) => {
          if (active) setUnread(result.count)
        })
        .catch(() => undefined)
    }
    load()
    const timer = window.setInterval(load, 45_000)
    return () => {
      active = false
      window.clearInterval(timer)
    }
  }, [isAuthenticated, location.pathname])

  useEffect(() => {
    const onClick = (event: MouseEvent) => {
      if (menuRef.current && !menuRef.current.contains(event.target as Node)) setMenuOpen(false)
    }
    document.addEventListener('mousedown', onClick)
    return () => document.removeEventListener('mousedown', onClick)
  }, [])

  const handleLogout = async () => {
    await logout()
    setMenuOpen(false)
    navigate('/')
  }

  const isAdmin = user?.role === 'Admin'

  return (
    <header className="sticky top-0 z-50 border-b border-[var(--border)] bg-[var(--header)] backdrop-blur-xl">
      <div className="container flex h-16 items-center justify-between gap-3">
        <Logo />

        <nav className="hidden items-center gap-1 lg:flex" aria-label="Основная навигация">
          {navLinks.map((link) => (
            <NavLink
              key={link.to}
              to={link.to}
              end={link.end}
              className={({ isActive }) =>
                cn(
                  'rounded-lg px-3.5 py-2 text-sm font-semibold transition-colors',
                  isActive
                    ? 'bg-[var(--accent-soft)] text-[var(--accent)]'
                    : 'text-[var(--text-secondary)] hover:bg-[var(--bg-card-hover)] hover:text-[var(--text)]'
                )
              }
            >
              {link.label}
            </NavLink>
          ))}
          {isAdmin && (
            <NavLink
              to="/admin"
              className={({ isActive }) =>
                cn(
                  'inline-flex items-center gap-1.5 rounded-lg px-3.5 py-2 text-sm font-semibold transition-colors',
                  isActive
                    ? 'bg-[var(--accent-soft)] text-[var(--accent)]'
                    : 'text-[var(--text-secondary)] hover:bg-[var(--bg-card-hover)] hover:text-[var(--text)]'
                )
              }
            >
              <Shield className="h-4 w-4" /> Админка
            </NavLink>
          )}
        </nav>

        <div className="flex shrink-0 items-center gap-1">
          <button
            onClick={toggleTheme}
            className="hidden h-9 w-9 items-center justify-center rounded-lg text-[var(--muted)] transition-colors hover:bg-[var(--bg-card-hover)] hover:text-[var(--text)] sm:flex"
            aria-label="Переключить тему"
          >
            {theme === 'dark' ? (
              <Sun className="h-[18px] w-[18px]" />
            ) : (
              <Moon className="h-[18px] w-[18px]" />
            )}
          </button>

          {isAuthenticated && (
            <Link
              to="/notifications"
              className="relative flex h-9 w-9 items-center justify-center rounded-lg text-[var(--muted)] transition-colors hover:bg-[var(--bg-card-hover)] hover:text-[var(--text)]"
              aria-label="Уведомления"
            >
              <Bell className="h-[18px] w-[18px]" />
              {unread > 0 && (
                <span className="absolute -right-0.5 -top-0.5 flex h-4 min-w-4 items-center justify-center rounded-full bg-[var(--accent)] px-1 text-[9px] font-bold text-[var(--accent-ink)]">
                  {unread > 99 ? '99+' : unread}
                </span>
              )}
            </Link>
          )}

          {isAuthenticated && user ? (
            <div className="relative" ref={menuRef}>
              <button
                onClick={() => setMenuOpen((open) => !open)}
                className="flex items-center gap-2 rounded-xl border border-transparent py-1 pl-1 pr-2 transition-colors hover:border-[var(--border)] hover:bg-[var(--bg-card-hover)]"
                aria-expanded={menuOpen}
                aria-label="Меню профиля"
              >
                <Avatar src={user.avatarUrl} name={user.nickName} size="sm" />
                <span className="hidden max-w-32 truncate text-sm font-semibold sm:block">
                  {user.nickName}
                </span>
                <ChevronDown className="hidden h-4 w-4 text-[var(--muted)] sm:block" />
              </button>

              {menuOpen && (
                <div className="absolute right-0 mt-2 w-60 overflow-hidden rounded-xl border border-[var(--border)] bg-[var(--bg-elev)] p-1.5 shadow-[var(--shadow-lg)]">
                  <div className="border-b border-[var(--border)] px-3 py-2.5">
                    <p className="truncate text-sm font-semibold">{user.nickName}</p>
                    <p className="text-xs text-[var(--muted)]">
                      {isAdmin ? 'Администратор' : 'Пилот'} · ID {user.userId}
                    </p>
                  </div>
                  <Link to="/profile" className="menu-item">
                    <User className="h-4 w-4" /> Мой профиль
                  </Link>
                  {isAdmin && (
                    <Link to="/admin" className="menu-item">
                      <Shield className="h-4 w-4" /> Админ-панель
                    </Link>
                  )}
                  <Link to="/invitations" className="menu-item">
                    <Users className="h-4 w-4" /> Приглашения
                  </Link>
                  <Link to="/notifications" className="menu-item">
                    <Bell className="h-4 w-4" /> Уведомления
                  </Link>
                  <Link to="/races" className="menu-item">
                    <Flag className="h-4 w-4" /> Гонки
                  </Link>
                  <button onClick={handleLogout} className="menu-item w-full text-[var(--danger)]">
                    <LogOut className="h-4 w-4" /> Выйти
                  </button>
                </div>
              )}
            </div>
          ) : (
            <Button
              size="sm"
              className="hidden sm:inline-flex"
              onClick={() => loginWithSteam(location.pathname)}
            >
              <LogIn className="h-4 w-4" />
              Войти через Steam
            </Button>
          )}

          <button
            onClick={() => setMobileOpen((open) => !open)}
            className="flex h-9 w-9 items-center justify-center rounded-lg text-[var(--text-secondary)] transition-colors hover:bg-[var(--bg-card-hover)] lg:hidden"
            aria-label="Меню"
            aria-expanded={mobileOpen}
          >
            {mobileOpen ? <X className="h-5 w-5" /> : <Menu className="h-5 w-5" />}
          </button>
        </div>
      </div>

      {mobileOpen && (
        <div className="max-h-[calc(100vh-4rem)] overflow-y-auto border-t border-[var(--border)] bg-[var(--bg-elev)] lg:hidden">
          <nav className="container flex flex-col gap-1 py-4">
            {navLinks.map((link) => (
              <NavLink
                key={link.to}
                to={link.to}
                end={link.end}
                className={({ isActive }) =>
                  cn(
                    'rounded-lg px-3 py-2.5 text-sm font-semibold',
                    isActive
                      ? 'bg-[var(--accent-soft)] text-[var(--accent)]'
                      : 'text-[var(--text-secondary)] hover:bg-[var(--bg-card-hover)]'
                  )
                }
              >
                {link.label}
              </NavLink>
            ))}
            {isAdmin && (
              <NavLink
                to="/admin"
                className={({ isActive }) =>
                  cn(
                    'inline-flex items-center gap-2 rounded-lg px-3 py-2.5 text-sm font-semibold',
                    isActive
                      ? 'bg-[var(--accent-soft)] text-[var(--accent)]'
                      : 'text-[var(--text-secondary)] hover:bg-[var(--bg-card-hover)]'
                  )
                }
              >
                <Shield className="h-4 w-4" /> Админ-панель
              </NavLink>
            )}
            {isAuthenticated ? (
              <>
                <NavLink
                  to="/profile"
                  className="rounded-lg px-3 py-2.5 text-sm font-semibold text-[var(--text-secondary)] hover:bg-[var(--bg-card-hover)]"
                >
                  Мой профиль
                </NavLink>
                <NavLink
                  to="/invitations"
                  className="rounded-lg px-3 py-2.5 text-sm font-semibold text-[var(--text-secondary)] hover:bg-[var(--bg-card-hover)]"
                >
                  Приглашения
                </NavLink>
                <button
                  onClick={handleLogout}
                  className="rounded-lg px-3 py-2.5 text-left text-sm font-semibold text-[var(--danger)] hover:bg-[var(--bg-card-hover)]"
                >
                  Выйти
                </button>
              </>
            ) : (
              <Button className="mt-2" onClick={() => loginWithSteam(location.pathname)}>
                <LogIn className="h-4 w-4" /> Войти через Steam
              </Button>
            )}
            <button
              onClick={toggleTheme}
              className="mt-1 flex items-center gap-2 rounded-lg px-3 py-2.5 text-left text-sm font-semibold text-[var(--text-secondary)] hover:bg-[var(--bg-card-hover)]"
            >
              {theme === 'dark' ? (
                <>
                  <Sun className="h-4 w-4" /> Светлая тема
                </>
              ) : (
                <>
                  <Moon className="h-4 w-4" /> Тёмная тема
                </>
              )}
            </button>
          </nav>
        </div>
      )}
    </header>
  )
}
