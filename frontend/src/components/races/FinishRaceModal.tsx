import { useEffect, useMemo, useState } from 'react'
import { Plus, Trash2 } from 'lucide-react'
import type { RaceResponse, TeamEntryResponse } from '@/lib/types'
import { ApiError, racesApi } from '@/lib/api'
import { useToast } from '@/components/ui/Toast'
import { Modal } from '@/components/ui/Modal'
import { Button } from '@/components/ui/Button'
import { Field, Input } from '@/components/ui/Input'

interface FinishRaceModalProps {
  open: boolean
  onClose: () => void
  race: RaceResponse
  entries: TeamEntryResponse[]
  onFinished: () => void
}

interface ResultRow {
  key: string
  authUserId: string
  teamId: string
  label: string
  position: string
  bestLap: string
}

let rowCounter = 0

function fromEntries(entries: TeamEntryResponse[]): ResultRow[] {
  const rows = entries.flatMap((entry) =>
    entry.drivers.map((driver) => ({
      key: `entry-${entry.id}-${driver.driverId}`,
      authUserId: String(driver.authUserId),
      teamId: String(entry.teamId),
      label: `${driver.fullName || driver.nickName} · ${entry.teamName} [${entry.teamTag}]`,
      position: '',
      bestLap: '',
    }))
  )
  return rows.map((row, index) => ({ ...row, position: String(index + 1) }))
}

function blankRow(): ResultRow {
  rowCounter += 1
  return {
    key: `manual-${rowCounter}`,
    authUserId: '',
    teamId: '',
    label: '',
    position: '',
    bestLap: '',
  }
}

export function FinishRaceModal({
  open,
  onClose,
  race,
  entries,
  onFinished,
}: FinishRaceModalProps) {
  const toast = useToast()
  const [rows, setRows] = useState<ResultRow[]>([])
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const hasEntries = entries.length > 0

  useEffect(() => {
    if (!open) return
    const initial = fromEntries(entries)
    setRows(initial.length > 0 ? initial : [blankRow()])
    setError(null)
  }, [open, entries])

  const updateRow = (key: string, patch: Partial<ResultRow>) => {
    setRows((current) => current.map((row) => (row.key === key ? { ...row, ...patch } : row)))
  }

  const removeRow = (key: string) => {
    setRows((current) => current.filter((row) => row.key !== key))
  }

  const addRow = () => setRows((current) => [...current, blankRow()])

  const positions = useMemo(() => rows.map((row) => Number(row.position)), [rows])

  const submit = async () => {
    setError(null)
    if (rows.length === 0) {
      setError('Добавьте хотя бы одного участника')
      return
    }

    const parsed = rows.map((row) => ({
      authUserId: Number(row.authUserId),
      teamId: Number(row.teamId),
      position: Number(row.position),
      bestLapMs: row.bestLap.trim()
        ? Math.round(Number(row.bestLap) * 1000)
        : null,
    }))

    if (parsed.some((row) => !Number.isInteger(row.authUserId) || row.authUserId <= 0)) {
      setError('У каждого участника должен быть корректный Auth User ID')
      return
    }
    if (parsed.some((row) => !Number.isInteger(row.teamId) || row.teamId <= 0)) {
      setError('У каждого участника должен быть корректный ID команды')
      return
    }
    if (parsed.some((row) => !Number.isInteger(row.position) || row.position <= 0)) {
      setError('Позиции должны быть положительными числами')
      return
    }
    const sorted = [...parsed].map((row) => row.position).sort((a, b) => a - b)
    if (new Set(sorted).size !== sorted.length) {
      setError('Позиции не должны повторяться')
      return
    }
    if (sorted.some((position, index) => position !== index + 1)) {
      setError('Позиции должны идти подряд: 1, 2, 3 … без пропусков')
      return
    }
    if (parsed.some((row) => row.bestLapMs !== null && (!Number.isFinite(row.bestLapMs) || row.bestLapMs <= 0))) {
      setError('Лучший круг указывается в секундах, например 92.451')
      return
    }

    setSaving(true)
    try {
      await racesApi.finish(race.id, { results: parsed })
      toast.success('Гонка завершена', 'Результаты сохранены, рейтинг Elo пересчитан.')
      onFinished()
      onClose()
    } catch (caught) {
      const message = caught instanceof ApiError ? caught.message : 'Не удалось завершить гонку'
      setError(message)
      toast.error('Ошибка', message)
    } finally {
      setSaving(false)
    }
  }

  return (
    <Modal
      open={open}
      onClose={onClose}
      size="xl"
      title="Завершить гонку"
      description={
        hasEntries
          ? 'Проверьте порядок финиша и укажите лучшие круги. Позиции идут подряд с 1.'
          : 'У гонки нет заявок — добавьте участников вручную по Auth User ID и ID команды.'
      }
      footer={
        <>
          <Button variant="ghost" onClick={onClose}>
            Отмена
          </Button>
          <Button onClick={submit} loading={saving}>
            Завершить гонку
          </Button>
        </>
      }
    >
      <div className="space-y-3">
        {rows.map((row, index) => (
          <div
            key={row.key}
            className="rounded-xl border border-[var(--border)] bg-[var(--bg-card)] p-3"
          >
            <div className="flex items-center justify-between gap-2">
              <p className="text-sm font-semibold">
                {row.label || `Участник ${index + 1}`}
              </p>
              {rows.length > 1 && (
                <button
                  onClick={() => removeRow(row.key)}
                  className="rounded-md p-1 text-[var(--muted)] hover:bg-[var(--danger-soft)] hover:text-[var(--danger)]"
                  aria-label="Удалить участника"
                >
                  <Trash2 className="h-4 w-4" />
                </button>
              )}
            </div>
            <div className="mt-3 grid grid-cols-2 gap-2 sm:grid-cols-4">
              <Field label="Место">
                <Input
                  type="number"
                  min={1}
                  value={row.position}
                  onChange={(event) => updateRow(row.key, { position: event.target.value })}
                />
              </Field>
              <Field label="Auth User ID">
                <Input
                  type="number"
                  min={1}
                  value={row.authUserId}
                  onChange={(event) => updateRow(row.key, { authUserId: event.target.value })}
                />
              </Field>
              <Field label="Team ID">
                <Input
                  type="number"
                  min={1}
                  value={row.teamId}
                  onChange={(event) => updateRow(row.key, { teamId: event.target.value })}
                />
              </Field>
              <Field label="Лучший круг, с">
                <Input
                  type="number"
                  step="0.001"
                  min={0}
                  placeholder="92.451"
                  value={row.bestLap}
                  onChange={(event) => updateRow(row.key, { bestLap: event.target.value })}
                />
              </Field>
            </div>
          </div>
        ))}

        <Button variant="secondary" size="sm" onClick={addRow}>
          <Plus className="h-4 w-4" />
          Добавить участника
        </Button>

        <p className="text-xs text-[var(--muted)]">
          Всего участников: {rows.length}. Уникальных позиций:{' '}
          {new Set(positions.filter((position) => position > 0)).size}.
        </p>

        {error && (
          <p className="rounded-lg bg-[var(--danger-soft)] px-3 py-2 text-sm text-[var(--danger)]">
            {error}
          </p>
        )}
      </div>
    </Modal>
  )
}
