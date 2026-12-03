import { AlertTriangle, RotateCcw } from 'lucide-react'
import type { ApiError } from '@/lib/api'
import { Button } from '@/components/ui/Button'

export function ErrorState({
  error,
  onRetry,
  title = 'Не удалось загрузить данные',
}: {
  error: ApiError | null
  onRetry?: () => void
  title?: string
}) {
  return (
    <div className="flex flex-col items-center justify-center rounded-2xl border border-dashed border-[var(--border-strong)] bg-[var(--bg-elev)]/40 px-6 py-14 text-center">
      <div className="mb-4 flex h-14 w-14 items-center justify-center rounded-2xl bg-[var(--danger-soft)] text-[var(--danger)]">
        <AlertTriangle className="h-6 w-6" />
      </div>
      <h3 className="text-base font-semibold">{title}</h3>
      <p className="mt-1.5 max-w-md text-sm text-[var(--muted)]">
        {error?.message ?? 'Попробуйте обновить страницу.'}
      </p>
      {onRetry && (
        <Button variant="secondary" size="sm" className="mt-5" onClick={onRetry}>
          <RotateCcw className="h-4 w-4" />
          Повторить
        </Button>
      )}
    </div>
  )
}
