import {
  clearSession,
  getAccessToken,
  getRefreshToken,
  updateTokens,
} from '@/lib/session'
import type {
  CreateRaceRequest,
  CreateTeamEntryRequest,
  CreateTeamRequest,
  FinishRaceRequest,
  LoginResponse,
  MyInvitationResponse,
  NotificationResponse,
  PagedResponse,
  ProfileResponse,
  RaceResponse,
  RaceResultResponse,
  RaceStatus,
  RatingHistoryResponse,
  RatingResponse,
  RefreshTokenResponse,
  SentInvitationResponse,
  TeamEntryResponse,
  TeamInvitationStatus,
  TeamMemberResponse,
  TeamResponse,
  UpdateProfileRequest,
  UpdateRaceRequest,
  UpdateTeamEntryRequest,
  UpdateTeamRequest,
} from '@/lib/types'

const AUTH_BASE = (import.meta.env.VITE_AUTH_API_URL as string | undefined)?.replace(/\/$/, '') ?? ''
const DRIVER_BASE =
  (import.meta.env.VITE_DRIVER_API_URL as string | undefined)?.replace(/\/$/, '') ?? ''
const RACE_BASE =
  (import.meta.env.VITE_RACE_API_URL as string | undefined)?.replace(/\/$/, '') ?? ''

export type Service = 'auth' | 'drivers' | 'races'

function baseFor(service: Service): string {
  if (service === 'auth') return AUTH_BASE
  if (service === 'drivers') return DRIVER_BASE
  return RACE_BASE
}

export function apiUrl(service: Service, path: string): string {
  return `${baseFor(service)}${path}`
}

export class ApiError extends Error {
  readonly status: number

  constructor(status: number, message: string) {
    super(message)
    this.name = 'ApiError'
    this.status = status
  }
}

interface RequestOptions {
  method?: string
  body?: unknown
  auth?: boolean
  signal?: AbortSignal
}

let refreshPromise: Promise<boolean> | null = null

export async function refreshSession(): Promise<boolean> {
  const refreshToken = getRefreshToken()
  if (!refreshToken) return false

  if (!refreshPromise) {
    refreshPromise = (async () => {
      try {
        const response = await fetch(apiUrl('auth', '/api/auth/refresh'), {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          credentials: 'include',
          body: JSON.stringify({ refreshToken }),
        })
        if (!response.ok) return false
        const data = (await response.json()) as RefreshTokenResponse
        updateTokens(data.accessToken, data.refreshToken)
        return true
      } catch {
        return false
      } finally {
        refreshPromise = null
      }
    })()
  }

  return refreshPromise
}

async function parseError(response: Response): Promise<ApiError> {
  let message = `Ошибка ${response.status}`
  try {
    const text = await response.text()
    if (text) {
      try {
        const json = JSON.parse(text) as Record<string, unknown>
        const candidate = json.title ?? json.detail ?? json.message ?? json.error
        if (typeof candidate === 'string' && candidate.trim()) message = candidate
      } catch {
        message = text
      }
    }
  } catch {
    // ignore
  }

  if (response.status === 401) message = 'Нужно войти в аккаунт'
  if (response.status === 403) message = 'Недостаточно прав'
  if (response.status === 404) message = message || 'Не найдено'
  if (response.status === 429) message = 'Слишком много запросов, попробуйте позже'
  return new ApiError(response.status, message)
}

async function execute<T>(
  service: Service,
  path: string,
  options: RequestOptions,
  token: string | null
): Promise<T> {
  const headers: Record<string, string> = {}
  if (options.body !== undefined) headers['Content-Type'] = 'application/json'
  if (token) headers.Authorization = `Bearer ${token}`

  const response = await fetch(apiUrl(service, path), {
    method: options.method ?? 'GET',
    headers,
    credentials: 'include',
    body: options.body === undefined ? undefined : JSON.stringify(options.body),
    signal: options.signal,
  })

  if (response.status === 204) return undefined as T

  if (!response.ok) throw await parseError(response)

  const contentType = response.headers.get('content-type') ?? ''
  if (!contentType.includes('application/json')) {
    const text = await response.text()
    return text as T
  }

  return (await response.json()) as T
}

export async function api<T>(
  service: Service,
  path: string,
  options: RequestOptions = {}
): Promise<T> {
  const auth = options.auth ?? true
  const token = auth ? getAccessToken() : null

  try {
    return await execute<T>(service, path, options, token)
  } catch (error) {
    // auth:false запросы (exchange, refresh, logout) сюда не попадают,
    // поэтому 401 на защищённом эндпоинте всегда можно попробовать обновить.
    if (error instanceof ApiError && error.status === 401 && auth) {
      const refreshed = await refreshSession()
      if (refreshed) {
        return execute<T>(service, path, options, getAccessToken())
      }
      clearSession()
    }
    throw error
  }
}

function pageQuery(page: number, pageSize: number, extra?: Record<string, string | number | boolean | undefined>) {
  const params = new URLSearchParams({ page: String(page), pageSize: String(pageSize) })
  Object.entries(extra ?? {}).forEach(([key, value]) => {
    if (value !== undefined && value !== '') params.set(key, String(value))
  })
  return params.toString()
}

/* ---------- auth ---------- */

export const authApi = {
  steamLoginUrl: () => apiUrl('auth', '/api/auth/steam/login'),
  exchange: (code: string) =>
    api<LoginResponse>('auth', '/api/auth/steam/exchange', {
      method: 'POST',
      body: { code },
      auth: false,
    }),
  refresh: (refreshToken: string) =>
    api<RefreshTokenResponse>('auth', '/api/auth/refresh', {
      method: 'POST',
      body: { refreshToken },
      auth: false,
    }),
  logout: (refreshToken: string) =>
    api<void>('auth', '/api/auth/logout', {
      method: 'POST',
      body: { refreshToken },
      auth: false,
    }),
  logoutAll: () => api<void>('auth', '/api/auth/logout-all', { method: 'POST' }),
}

/* ---------- drivers ---------- */

export const driversApi = {
  me: () => api<ProfileResponse>('drivers', '/api/drivers/me'),
  byId: (id: number) => api<ProfileResponse>('drivers', `/api/drivers/${id}`, { auth: false }),
  list: (page = 1, pageSize = 20, search = '') =>
    api<PagedResponse<ProfileResponse>>(
      'drivers',
      `/api/drivers?${pageQuery(page, pageSize, { search })}`,
      { auth: false }
    ),
  updateMe: (request: UpdateProfileRequest) =>
    api<ProfileResponse>('drivers', '/api/drivers/me', { method: 'PUT', body: request }),
  rating: (driverId: number) =>
    api<RatingResponse>('drivers', `/api/drivers/${driverId}/driverRating`, { auth: false }),
  ratingHistory: (driverId: number, page = 1, pageSize = 20) =>
    api<PagedResponse<RatingHistoryResponse>>(
      'drivers',
      `/api/drivers/${driverId}/ratingHistory?${pageQuery(page, pageSize)}`,
      { auth: false }
    ),
}

/* ---------- teams ---------- */

export const teamsApi = {
  list: (page = 1, pageSize = 20, search = '') =>
    api<PagedResponse<TeamResponse>>(
      'drivers',
      `/api/teams?${pageQuery(page, pageSize, { search })}`,
      { auth: false }
    ),
  byId: (teamId: number) =>
    api<TeamResponse>('drivers', `/api/teams/${teamId}`, { auth: false }),
  my: () => api<TeamResponse>('drivers', '/api/teams/my'),
  create: (request: CreateTeamRequest) =>
    api<TeamResponse>('drivers', '/api/teams', { method: 'POST', body: request }),
  update: (teamId: number, request: UpdateTeamRequest) =>
    api<TeamResponse>('drivers', `/api/teams/${teamId}`, { method: 'PATCH', body: request }),
  remove: (teamId: number) =>
    api<void>('drivers', `/api/teams/${teamId}`, { method: 'DELETE' }),
  leave: (teamId: number) =>
    api<void>('drivers', `/api/teams/${teamId}/leave`, { method: 'PATCH' }),
  members: (teamId: number, page = 1, pageSize = 100) =>
    api<PagedResponse<TeamMemberResponse>>(
      'drivers',
      `/api/teams/${teamId}/members?${pageQuery(page, pageSize)}`,
      { auth: false }
    ),
  removeMember: (teamId: number, driverId: number) =>
    api<void>('drivers', `/api/teams/${teamId}/members/${driverId}`, { method: 'DELETE' }),
  transferOwnership: (teamId: number, newOwnerDriverId: number) =>
    api<TeamResponse>('drivers', `/api/teams/${teamId}/owner`, {
      method: 'PATCH',
      body: { newOwnerDriverId },
    }),
  invitations: () =>
    api<MyInvitationResponse[]>('drivers', '/api/teams/invitations'),
  sentInvitations: (teamId: number) =>
    api<SentInvitationResponse[]>('drivers', `/api/teams/${teamId}/invitations`),
  sendInvitation: (teamId: number, invitedDriverId: number) =>
    api<void>('drivers', `/api/teams/${teamId}/invitations`, {
      method: 'POST',
      body: { invitedDriverId },
    }),
  cancelInvitation: (teamId: number, invitationId: number) =>
    api<void>('drivers', `/api/teams/${teamId}/invitations/${invitationId}`, {
      method: 'DELETE',
    }),
  respondInvitation: (invitationId: number, status: TeamInvitationStatus) =>
    api<void>('drivers', `/api/teams/invitations/${invitationId}`, {
      method: 'PATCH',
      body: { status },
    }),
  entries: (teamId: number, raceId?: number) =>
    api<TeamEntryResponse[]>(
      'drivers',
      `/api/teams/${teamId}/entries${raceId ? `?raceId=${raceId}` : ''}`,
      { auth: false }
    ),
  entriesByRace: (raceId: number) =>
    api<TeamEntryResponse[]>('drivers', `/api/teams/entries?raceId=${raceId}`, { auth: false }),
  createEntry: (teamId: number, request: CreateTeamEntryRequest) =>
    api<TeamEntryResponse>('drivers', `/api/teams/${teamId}/entries`, {
      method: 'POST',
      body: request,
    }),
  updateEntry: (teamId: number, entryId: number, request: UpdateTeamEntryRequest) =>
    api<TeamEntryResponse>('drivers', `/api/teams/${teamId}/entries/${entryId}`, {
      method: 'PUT',
      body: request,
    }),
  deleteEntry: (teamId: number, entryId: number) =>
    api<void>('drivers', `/api/teams/${teamId}/entries/${entryId}`, { method: 'DELETE' }),
}

/* ---------- races ---------- */

export const racesApi = {
  list: (page = 1, pageSize = 20, includeCancelled = false, status?: RaceStatus) =>
    api<PagedResponse<RaceResponse>>(
      'races',
      `/api/races?${pageQuery(page, pageSize, { includeCancelled, status })}`,
      { auth: false }
    ),
  byId: (raceId: number) =>
    api<RaceResponse>('races', `/api/races/${raceId}`, { auth: false }),
  statuses: (ids: number[]) => {
    const query = ids.map((id) => `ids=${id}`).join('&')
    return api<Record<string, string>>('races', `/api/races/statuses?${query}`, { auth: false })
  },
  create: (request: CreateRaceRequest) =>
    api<RaceResponse>('races', '/api/races', { method: 'POST', body: request }),
  update: (raceId: number, request: UpdateRaceRequest) =>
    api<RaceResponse>('races', `/api/races/${raceId}`, { method: 'PUT', body: request }),
  remove: (raceId: number) =>
    api<void>('races', `/api/races/${raceId}`, { method: 'DELETE' }),
  results: (raceId: number) =>
    api<RaceResultResponse[]>('races', `/api/races/${raceId}/results`, { auth: false }),
  closeRegistration: (raceId: number) =>
    api<RaceResponse>('races', `/api/races/${raceId}/registration/close`, { method: 'POST' }),
  openRegistration: (raceId: number) =>
    api<RaceResponse>('races', `/api/races/${raceId}/registration/open`, { method: 'POST' }),
  start: (raceId: number) =>
    api<RaceResponse>('races', `/api/races/${raceId}/start`, { method: 'POST' }),
  cancel: (raceId: number) =>
    api<RaceResponse>('races', `/api/races/${raceId}/cancel`, { method: 'POST' }),
  finish: (raceId: number, request: FinishRaceRequest) =>
    api<RaceResponse>('races', `/api/races/${raceId}/finish`, {
      method: 'POST',
      body: request,
    }),
}

/* ---------- notifications ---------- */

export const notificationsApi = {
  list: (unreadOnly = false, page = 1, pageSize = 20) =>
    api<PagedResponse<NotificationResponse>>(
      'drivers',
      `/api/notifications?${pageQuery(page, pageSize, { unreadOnly })}`
    ),
  unreadCount: () => api<{ count: number }>('drivers', '/api/notifications/unread-count'),
  markRead: (id: number) =>
    api<void>('drivers', `/api/notifications/${id}/read`, { method: 'POST' }),
  markAllRead: () =>
    api<void>('drivers', '/api/notifications/read-all', { method: 'POST' }),
}
