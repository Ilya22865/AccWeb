import { useEffect, useState } from 'react'
import type { TeamEntryResponse, TeamMemberResponse } from '@/lib/types'
import { ApiError, racesApi, teamsApi } from '@/lib/api'
import { useApi } from '@/hooks/useApi'
import { useToast } from '@/components/ui/Toast'
import { Modal } from '@/components/ui/Modal'
import { Button } from '@/components/ui/Button'
import { Field, Input, Select } from '@/components/ui/Input'
import { Avatar } from '@/components/ui/Avatar'
import { CountryFlag } from '@/components/ui/CountryFlag'
import { Skeleton } from '@/components/ui/Loading'

interface TeamEntryModalProps {
  open: boolean
  onClose: () => void
  teamId: number
  members: TeamMemberResponse[]
  initialRaceId?: number | null
  entry?: TeamEntryResponse | null
  onSaved: (entry: TeamEntryResponse) => void
}

export function TeamEntryModal({
  open,
  onClose,
  teamId,
  members,
  initialRaceId,
  entry,
  onSaved,
}: TeamEntryModalProps) {
  const toast = useToast()
  const [raceId, setRaceId] = useState('')
  const [slot, setSlot] = useState('')
  const [name, setName] = useState('')
  const [carNumber, setCarNumber] = useState('')
  const [driverIds, setDriverIds] = useState<number[]>([])
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const races = useApi(() => racesApi.list(1, 100, false), [open])

  useEffect(() => {
    if (!open) return
    setRaceId(String(entry?.raceId ?? initialRaceId ?? ''))
    setSlot(entry ? String(entry.slot) : '')
    setName(entry?.name ?? '')
    setCarNumber(entry?.carNumber ?? '')
    setDriverIds(entry?.drivers.map((driver) => driver.driverId) ?? [])
    setError(null)
  }, [open, entry, initialRaceId])

  const openRaces = (races.data?.items ?? []).filter(
    (race) => race.status === 'Scheduled' || race.id === entry?.raceId
  )

  const toggleDriver = (driverId: number) => {
    setDriverIds((current) =>
      current.includes(driverId)
        ? current.filter((id) => id !== driverId)
        : current.length >= 5
          ? current
          : [...current, driverId]
    )
  }

  const submit = async () => {
    setError(null)
    if (!raceId) {
      setError('Выберите гонку')
      return
    }
    if (driverIds.length < 1 || driverIds.length > 5) {
      setError('В машине должно быть от 1 до 5 пилотов')
      return
    }

    setSaving(true)
    try {
      const saved = entry
        ? await teamsApi.updateEntry(teamId, entry.id, {
            name: name.trim() || null,
            carNumber: carNumber.trim() || null,
            driverIds,
          })
        : await teamsApi.createEntry(teamId, {
            raceId: Number(raceId),
            slot: slot ? Number(slot) : null,
            name: name.trim() || null,
            carNumber: carNumber.trim() || null,
            driverIds,
          })
      toast.success(entry ? 'Заявка обновлена' : 'Заявка подана')
      onSaved(saved)
      onClose()
    } catch (caught) {
      const message = caught instanceof ApiError ? caught.message : 'Не удалось сохранить заявку'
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
      size="lg"
      title={entry ? 'Изменить заявку' : 'Заявить машину'}
      description={
        entry
          ? 'Менять состав можно, пока гонка не началась.'
          : 'На одну гонку команда может заявить до двух машин.'
      }
      footer={
        <>
          <Button variant="ghost" onClick={onClose}>
            Отмена
          </Button>
          <Button onClick={submit} loading={saving}>
            {entry ? 'Сохранить' : 'Подать заявку'}
          </Button>
        </>
      }
    >
      <div className="space-y-4">
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label="Гонка" htmlFor="entry-race">
            {races.loading ? (
              <Skeleton className="h-11 w-full" />
            ) : (
              <Select
                id="entry-race"
                value={raceId}
                onChange={(event) => setRaceId(event.target.value)}
                disabled={Boolean(entry)}
              >
                <option value="">Выберите гонку</option>
                {openRaces.map((race) => (
                  <option key={race.id} value={race.id}>
                    #{race.id} · {race.name}
                  </option>
                ))}
              </Select>
            )}
          </Field>
          <Field label="Слот машины" htmlFor="entry-slot" hint="Пусто — свободный слот автоматически">
            <Select
              id="entry-slot"
              value={slot}
              onChange={(event) => setSlot(event.target.value)}
              disabled={Boolean(entry)}
            >
              <option value="">Авто</option>
              <option value="1">Машина 1</option>
              <option value="2">Машина 2</option>
            </Select>
          </Field>
        </div>

        <div className="grid gap-4 sm:grid-cols-2">
          <Field label="Название машины" htmlFor="entry-name">
            <Input
              id="entry-name"
              value={name}
              onChange={(event) => setName(event.target.value)}
              placeholder="Car #1"
              maxLength={40}
            />
          </Field>
          <Field label="Номер" htmlFor="entry-number">
            <Input
              id="entry-number"
              value={carNumber}
              onChange={(event) => setCarNumber(event.target.value)}
              placeholder="77"
              maxLength={10}
            />
          </Field>
        </div>

        <Field label={`Экипаж · выбрано ${driverIds.length} из 5`}>
          <div className="max-h-64 space-y-1 overflow-y-auto rounded-xl border border-[var(--border)] p-2">
            {members.length === 0 ? (
              <p className="p-3 text-sm text-[var(--muted)]">В команде пока нет участников.</p>
            ) : (
              members.map((member) => {
                const checked = driverIds.includes(member.driverId)
                return (
                  <label
                    key={member.id}
                    className={`flex cursor-pointer items-center gap-3 rounded-lg border px-2.5 py-2 transition-colors ${
                      checked
                        ? 'border-[var(--accent)]/40 bg-[var(--accent-soft)]'
                        : 'border-transparent hover:bg-[var(--bg-card-hover)]'
                    }`}
                  >
                    <input
                      type="checkbox"
                      checked={checked}
                      onChange={() => toggleDriver(member.driverId)}
                      className="h-4 w-4 accent-[var(--accent)]"
                    />
                    <Avatar
                      src={member.avatarUrl}
                      name={member.fullName || member.nickName}
                      size="xs"
                    />
                    <span className="min-w-0 flex-1 truncate text-sm font-medium">
                      {member.fullName || member.nickName}
                      <CountryFlag code={member.country} className="ml-1.5" />
                    </span>
                    <span className="font-display text-xs font-bold">{member.rating}</span>
                  </label>
                )
              })
            )}
          </div>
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
