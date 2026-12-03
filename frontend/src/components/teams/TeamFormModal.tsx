import { useEffect, useState } from 'react'
import type { TeamResponse } from '@/lib/types'
import { ApiError, teamsApi } from '@/lib/api'
import { useToast } from '@/components/ui/Toast'
import { Modal } from '@/components/ui/Modal'
import { Button } from '@/components/ui/Button'
import { Field, Input } from '@/components/ui/Input'

interface TeamFormModalProps {
  open: boolean
  onClose: () => void
  team?: TeamResponse | null
  onSaved: (team: TeamResponse) => void
}

export function TeamFormModal({ open, onClose, team, onSaved }: TeamFormModalProps) {
  const toast = useToast()
  const [name, setName] = useState('')
  const [tag, setTag] = useState('')
  const [avatarUrl, setAvatarUrl] = useState('')
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    if (!open) return
    setName(team?.name ?? '')
    setTag(team?.tag ?? '')
    setAvatarUrl(team?.avatarUrl ?? '')
    setError(null)
  }, [open, team])

  const submit = async () => {
    setError(null)
    if (!name.trim()) {
      setError('Укажите название команды')
      return
    }
    if (!/^[A-Za-z]{3}$/.test(tag.trim())) {
      setError('Тег — ровно 3 латинские буквы, например RWR')
      return
    }

    setSaving(true)
    try {
      const saved = team
        ? await teamsApi.update(team.id, {
            name: name.trim(),
            tag: tag.trim().toUpperCase(),
            avatarUrl: avatarUrl.trim() || null,
          })
        : await teamsApi.create({ name: name.trim(), tag: tag.trim().toUpperCase() })
      toast.success(team ? 'Команда обновлена' : 'Команда создана')
      onSaved(saved)
      onClose()
    } catch (caught) {
      const message = caught instanceof ApiError ? caught.message : 'Не удалось сохранить команду'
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
      title={team ? 'Настройки команды' : 'Новая команда'}
      description={
        team ? `Команда #${team.id}` : 'Вы станете владельцем команды и сможете приглашать пилотов.'
      }
      footer={
        <>
          <Button variant="ghost" onClick={onClose}>
            Отмена
          </Button>
          <Button onClick={submit} loading={saving}>
            {team ? 'Сохранить' : 'Создать команду'}
          </Button>
        </>
      }
    >
      <div className="space-y-4">
        <Field label="Название" htmlFor="team-name">
          <Input
            id="team-name"
            value={name}
            onChange={(event) => setName(event.target.value)}
            placeholder="Round Wheel Racing"
            maxLength={40}
          />
        </Field>
        <Field label="Тег" htmlFor="team-tag" hint="3 латинские буквы, уникальный">
          <Input
            id="team-tag"
            value={tag}
            onChange={(event) => setTag(event.target.value.toUpperCase())}
            placeholder="RWR"
            maxLength={3}
            className="font-mono uppercase tracking-[0.3em]"
          />
        </Field>
        {team && (
          <Field label="Ссылка на аватар" htmlFor="team-avatar" hint="Необязательно">
            <Input
              id="team-avatar"
              value={avatarUrl}
              onChange={(event) => setAvatarUrl(event.target.value)}
              placeholder="https://…"
              type="url"
            />
          </Field>
        )}

        {error && (
          <p className="rounded-lg bg-[var(--danger-soft)] px-3 py-2 text-sm text-[var(--danger)]">
            {error}
          </p>
        )}
      </div>
    </Modal>
  )
}
