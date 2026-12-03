import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useRef,
  useState,
  type ReactNode,
} from 'react'
import { authApi, refreshSession } from '@/lib/api'
import {
  clearSession,
  decodeToken,
  getAccessToken,
  getRefreshToken,
  getSessionUser,
  setSession,
  subscribeSession,
  type SessionUser,
} from '@/lib/session'
import type { LoginResponse } from '@/lib/types'

interface AuthContextValue {
  user: SessionUser | null
  isAuthenticated: boolean
  initializing: boolean
  loginWithSteam: (returnTo?: string) => void
  completeSteamLogin: (code: string) => Promise<LoginResponse>
  logout: () => Promise<void>
  logoutAll: () => Promise<void>
}

const AuthContext = createContext<AuthContextValue | null>(null)

const RETURN_KEY = 'accweb.returnTo'

function tokenExpired(token: string | null): boolean {
  const payload = decodeToken(token)
  const exp = payload?.exp
  if (typeof exp !== 'number') return false
  return exp * 1000 <= Date.now() + 5_000
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<SessionUser | null>(() => getSessionUser())
  const [initializing, setInitializing] = useState(true)
  // В StrictMode эффект запускается дважды. Refresh-токен одноразовый,
  // поэтому повторный запрос с тем же токеном недопустим.
  const restoreStarted = useRef(false)

  useEffect(() => {
    const unsubscribe = subscribeSession(() => setUser(getSessionUser()))
    return unsubscribe
  }, [])

  useEffect(() => {
    // Повторный запуск в StrictMode не должен тратить одноразовый refresh-токен.
    if (restoreStarted.current) return
    restoreStarted.current = true

    async function restore() {
      const access = getAccessToken()
      const refresh = getRefreshToken()
      if (!refresh) {
        setInitializing(false)
        return
      }
      if (!access || tokenExpired(access)) {
        const refreshed = await refreshSession()
        if (!refreshed) clearSession()
      }
      setInitializing(false)
    }

    void restore()
  }, [])

  const loginWithSteam = useCallback((returnTo?: string) => {
    if (returnTo) sessionStorage.setItem(RETURN_KEY, returnTo)
    window.location.assign(authApi.steamLoginUrl())
  }, [])

  const completeSteamLogin = useCallback(async (code: string) => {
    const login = await authApi.exchange(code)
    setSession(login)
    return login
  }, [])

  const logout = useCallback(async () => {
    const refresh = getRefreshToken()
    try {
      if (refresh) await authApi.logout(refresh)
    } finally {
      clearSession()
    }
  }, [])

  const logoutAll = useCallback(async () => {
    try {
      await authApi.logoutAll()
    } finally {
      clearSession()
    }
  }, [])

  const value = useMemo<AuthContextValue>(
    () => ({
      user,
      isAuthenticated: Boolean(user),
      initializing,
      loginWithSteam,
      completeSteamLogin,
      logout,
      logoutAll,
    }),
    [user, initializing, loginWithSteam, completeSteamLogin, logout, logoutAll]
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext)
  if (!context) throw new Error('useAuth must be used inside AuthProvider')
  return context
}

export function consumeReturnPath(): string {
  const path = sessionStorage.getItem(RETURN_KEY)
  sessionStorage.removeItem(RETURN_KEY)
  return path && path.startsWith('/') ? path : '/'
}
