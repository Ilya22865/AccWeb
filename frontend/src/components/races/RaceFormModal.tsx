import { useEffect, useState } from 'react'
import type { RaceResponse } from '@/lib/types'
import { racesApi, ApiError } from '@/lib/api'
import { fromDateTimeLocal, toDateTimeLocal } from '@/lib/format'
import { useToast } from '@/components/ui/Toast'
import { Modal } from '@/components/ui/Modal'
import { Button } from '@/components/ui/Button'
import { Field, Input, Textarea } from '@/components/ui/Input'

interface RaceFormModalProps {
  open: boolean
  onClose: () => void
  race?: RaceResponse | null
  onSaved: (race: RaceResponse) => void
}

function defaultStart(): string {
  const date = new Date(Date.now() + 24 * 60 * 60 * 1000)
  date.setMinutes(0, 0, 0)
  return toDateTimeLocal(date)
}

export function RaceFormModal({ open, onClose, race, onSaved }: RaceFormModalProps) {
  const toast = useToast()
  const [name, setName] = useState('')
  const [track, setTrack] = useState('')
  const [startsAt, setStartsAt] = useState(defaultStart())
  const [laps, setLaps] = useState('0')
  const [description, setDescription] = useState('')
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    if (!open) return
    setName(race?.name ?? '')
    setTrack(race?.track ?? '')
    setStartsAt(race ? toDateTimeLocal(race.startsAt) : defaultStart())
    setLaps(String(race?.laps ?? 0))
    setDescription(race?.description ?? '')
    setError(null)
  }, [open, race])

  const submit = async () => {
    setError(null)
    if (!name.trim()) {
      setError('Укажите название гонки')
      return
    }
    if (!startsAt) {
      setError('Укажите дату и время старта')
      return
    }
    const parsedLaps = Number(laps)
    if (!Number.isFinite(parsedLaps) || parsedLaps < 0 || parsedLaps > 1000) {
      setError('Круги должны быть от 0 до 1000')
      return
    }

    const payload = {
      name: name.trim(),
      track: track.trim() || null,
      startsAt: fromDateTimeLocal(startsAt),
      laps: parsedLaps,
      description: description.trim() || null,
    }

    setSaving(true)
    try {
      const saved = race
        ? await racesApi.update(race.id, payload)
        : await racesApi.create(payload)
      toast.success(race ? 'Гонка обновлена' : 'Гонка создана')
      onSaved(saved)
      onClose()
    } catch (caught) {
      const message = caught instanceof ApiError ? caught.message : 'Не удалось сохранить гонку'
      setError(message)
      toast.error('Ошибка сохранения', message)
    } finally {
      setSaving(false)
    }
  }

  return (
    <Modal
      open={open}
      onClose={onClose}
      title={race ? 'Редактировать гонку' : 'Новая гонка'}
      description={race ? `Гонка #${race.id}` : 'Заполните расписание и параметры заезда.'}
      footer={
        <>
          <Button variant="ghost" onClick={onClose}>
            Отмена
          </Button>
          <Button onClick={submit} loading={saving}>
            {race ? 'Сохранить' : 'Создать гонку'}
          </Button>
        </>
      }
    >
      <div className="space-y-4">
        <Field label="Название" htmlFor="race-name">
          <Input
            id="race-name"
            value={name}
            onChange={(event) => setName(event.target.value)}
            placeholder="Например, GT3 Sprint — этап 3"
            maxLength={80}
          />
        </Field>

        <div className="grid gap-4 sm:grid-cols-2">
          <Field label="Трасса" htmlFor="race-track">
            <Input
              id="race-track"
              value={track}
              onChange={(event) => setTrack(event.target.value)}
              placeholder="Spa-Francorchamps"
              maxLength={80}
            />
          </Field>
          <Field label="Круги" htmlFor="race-laps" hint="0 — дистанция не указана">
            <Input
              id="race-laps"
              type="number"
              min={0}
              max={1000}
              value={laps}
              onChange={(event) => setLaps(event.target.value)}
            />
          </Field>
        </div>

        <Field label="Старт" htmlFor="race-start">
          <Input
            id="race-start"
            type="datetime-local"
            value={startsAt}
            onChange={(event) => setStartsAt(event.target.value)}
          />
        </Field>

        <Field label="Описание" htmlFor="race-description" hint="До 500 символов">
          <Textarea
            id="race-description"
            value={description}
            onChange={(event) => setDescription(event.target.value)}
            placeholder="Регламент, длина круга, ссылка на сервер…"
            maxLength={500}
          />
        </Field>

        {error && (
          <p className="rounded-lg bg-[var(--danger-soft)] px-3 py-2 text-sm text-[var(--danger)]">
            {error}
          </p>
        )}
      </div>
    </Modal>
  )
}
