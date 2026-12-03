import type { DriverRank, RaceStatus, TeamInvitationStatus } from '@/lib/types'

const regionNames = (() => {
  try {
    return new Intl.DisplayNames(['ru'], { type: 'region' })
  } catch {
    return null
  }
})()

export function countryName(code: string | null | undefined): string {
  if (!code) return ''
  const upper = code.toUpperCase()
  try {
    const localized = regionNames?.of(upper)
    return localized && localized !== upper ? localized : upper
  } catch {
    return upper
  }
}

export function flagEmoji(code: string | null | undefined): string {
  if (!/^[A-Za-z]{2}$/.test(code ?? '')) return ''
  return (code ?? '')
    .toUpperCase()
    .replace(/[A-Z]/g, (char) => String.fromCodePoint(0x1f1e6 + char.charCodeAt(0) - 65))
}

export function flagUrl(code: string | null | undefined): string | null {
  if (!/^[A-Za-z]{2}$/.test(code ?? '')) return null
  return `https://flagcdn.com/w40/${(code ?? '').toLowerCase()}.png`
}

export function initials(name: string | null | undefined): string {
  if (!name) return '?'
  return name
    .split(/\s+/)
    .filter(Boolean)
    .slice(0, 2)
    .map((part) => part[0]?.toUpperCase() ?? '')
    .join('')
}

export function formatDate(value: string | Date): string {
  const date = typeof value === 'string' ? new Date(value) : value
  if (Number.isNaN(date.getTime())) return '—'
  return new Intl.DateTimeFormat('ru-RU', {
    day: 'numeric',
    month: 'long',
    year: 'numeric',
  }).format(date)
}

export function formatDateTime(value: string | Date): string {
  const date = typeof value === 'string' ? new Date(value) : value
  if (Number.isNaN(date.getTime())) return '—'
  return new Intl.DateTimeFormat('ru-RU', {
    day: 'numeric',
    month: 'short',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  }).format(date)
}

export function formatTime(value: string | Date): string {
  const date = typeof value === 'string' ? new Date(value) : value
  if (Number.isNaN(date.getTime())) return '—'
  return new Intl.DateTimeFormat('ru-RU', {
    hour: '2-digit',
    minute: '2-digit',
  }).format(date)
}

export function timeUntil(value: string | Date): string {
  const date = typeof value === 'string' ? new Date(value) : value
  const diff = date.getTime() - Date.now()
  if (Number.isNaN(diff)) return ''
  if (diff <= 0) return 'уже началась'
  const minutes = Math.floor(diff / 60000)
  const days = Math.floor(minutes / 1440)
  const hours = Math.floor((minutes % 1440) / 60)
  if (days > 0) return `через ${days} ${plural(days, 'день', 'дня', 'дней')}`
  if (hours > 0) return `через ${hours} ${plural(hours, 'час', 'часа', 'часов')}`
  return `через ${Math.max(1, minutes)} ${plural(minutes, 'минуту', 'минуты', 'минут')}`
}

export function timeAgo(value: string | Date): string {
  const date = typeof value === 'string' ? new Date(value) : value
  const diff = Date.now() - date.getTime()
  if (Number.isNaN(diff)) return ''
  if (diff < 60_000) return 'только что'
  const minutes = Math.floor(diff / 60_000)
  if (minutes < 60) return `${minutes} ${plural(minutes, 'минуту', 'минуты', 'минут')} назад`
  const hours = Math.floor(minutes / 60)
  if (hours < 24) return `${hours} ${plural(hours, 'час', 'часа', 'часов')} назад`
  const days = Math.floor(hours / 24)
  if (days < 30) return `${days} ${plural(days, 'день', 'дня', 'дней')} назад`
  return formatDate(date)
}

export function plural(count: number, one: string, few: string, many: string): string {
  const abs = Math.abs(count) % 100
  const last = abs % 10
  if (abs > 10 && abs < 20) return many
  if (last > 1 && last < 5) return few
  if (last === 1) return one
  return many
}

export function formatLap(ms: number | null | undefined): string {
  if (!ms || ms <= 0) return '—'
  const totalSeconds = ms / 1000
  const minutes = Math.floor(totalSeconds / 60)
  const seconds = totalSeconds - minutes * 60
  if (minutes === 0) return `${seconds.toFixed(3)} с`
  return `${minutes}:${seconds.toFixed(3).padStart(6, '0')}`
}

export function signed(value: number): string {
  return value > 0 ? `+${value}` : String(value)
}

export interface StatusMeta {
  label: string
  tone: 'accent' | 'info' | 'warning' | 'danger' | 'success' | 'muted'
}

export const raceStatusMeta: Record<RaceStatus, StatusMeta> = {
  Scheduled: { label: 'Регистрация открыта', tone: 'success' },
  RegistrationClosed: { label: 'Заявки закрыты', tone: 'warning' },
  InProgress: { label: 'Идёт гонка', tone: 'accent' },
  Finished: { label: 'Завершена', tone: 'info' },
  Cancelled: { label: 'Отменена', tone: 'danger' },
}

export const invitationStatusMeta: Record<TeamInvitationStatus, StatusMeta> = {
  Invited: { label: 'Ожидает ответа', tone: 'warning' },
  Accepted: { label: 'Принято', tone: 'success' },
  Rejected: { label: 'Отклонено', tone: 'danger' },
  Cancelled: { label: 'Отменено', tone: 'muted' },
  Expired: { label: 'Истекло', tone: 'muted' },
}

export const rankMeta: Record<DriverRank, { label: string; tone: string }> = {
  Rookie: { label: 'Новичок', tone: 'var(--muted)' },
  Iron: { label: 'Iron', tone: '#b9c2cc' },
  Bronze: { label: 'Bronze', tone: '#d59a63' },
  Silver: { label: 'Silver', tone: '#d8e0e8' },
  Gold: { label: 'Gold', tone: '#f4c95d' },
}

export function positionLabel(position: number): string {
  return `${position}-е место`
}

/** ISO → значение для <input type="datetime-local"> в локальной зоне. */
export function toDateTimeLocal(value: string | Date): string {
  const date = typeof value === 'string' ? new Date(value) : value
  if (Number.isNaN(date.getTime())) return ''
  const pad = (part: number) => String(part).padStart(2, '0')
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(
    date.getHours()
  )}:${pad(date.getMinutes())}`
}

/** Значение datetime-local → ISO UTC. */
export function fromDateTimeLocal(value: string): string {
  const date = new Date(value)
  return Number.isNaN(date.getTime()) ? '' : date.toISOString()
}
