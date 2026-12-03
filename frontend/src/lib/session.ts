import type { LoginResponse, UserRole } from '@/lib/types'

export interface SessionUser {
  userId: number
  nickName: string
  avatarUrl: string | null
  role: UserRole
}

const ACCESS_KEY = 'accweb.session.access'
const REFRESH_KEY = 'accweb.session.refresh'
const USER_KEY = 'accweb.session.user'

type Listener = () => void
const listeners = new Set<Listener>()

function emit() {
  listeners.forEach((listener) => listener())
}

export function subscribeSession(listener: Listener): () => void {
  listeners.add(listener)
  return () => listeners.delete(listener)
}

export function getAccessToken(): string | null {
  return localStorage.getItem(ACCESS_KEY)
}

export function getRefreshToken(): string | null {
  return localStorage.getItem(REFRESH_KEY)
}

export function getSessionUser(): SessionUser | null {
  const raw = localStorage.getItem(USER_KEY)
  if (!raw) return null
  try {
    return JSON.parse(raw) as SessionUser
  } catch {
    return null
  }
}

export function setSession(login: LoginResponse): void {
  localStorage.setItem(ACCESS_KEY, login.token)
  localStorage.setItem(REFRESH_KEY, login.refreshToken)
  localStorage.setItem(
    USER_KEY,
    JSON.stringify({
      userId: login.userId,
      nickName: login.nickName,
      avatarUrl: login.avatarUrl,
      role: login.role,
    } satisfies SessionUser)
  )
  emit()
}

export function updateTokens(accessToken: string, refreshToken: string): void {
  localStorage.setItem(ACCESS_KEY, accessToken)
  localStorage.setItem(REFRESH_KEY, refreshToken)
  emit()
}

export function clearSession(): void {
  localStorage.removeItem(ACCESS_KEY)
  localStorage.removeItem(REFRESH_KEY)
  localStorage.removeItem(USER_KEY)
  emit()
}

/** Достаёт id/роль из JWT, если профиль в localStorage потерян. */
export function decodeToken(token: string | null): Record<string, unknown> | null {
  if (!token) return null
  const part = token.split('.')[1]
  if (!part) return null
  try {
    const base64 = part.replace(/-/g, '+').replace(/_/g, '/')
    const padded = base64 + '='.repeat((4 - (base64.length % 4)) % 4)
    const bytes = Uint8Array.from(atob(padded), (char) => char.charCodeAt(0))
    return JSON.parse(new TextDecoder().decode(bytes)) as Record<string, unknown>
  } catch {
    return null
  }
}

export function sessionUserId(): number | null {
  const user = getSessionUser()
  if (user) return user.userId
  const payload = decodeToken(getAccessToken())
  const raw = payload?.nameid ?? payload?.sub
  const parsed = typeof raw === 'string' ? Number(raw) : raw
  return typeof parsed === 'number' && Number.isFinite(parsed) ? parsed : null
}
