import type { RaceStatus } from '@/lib/types'
import { raceStatusMeta } from '@/lib/format'
import { Badge } from '@/components/ui/Badge'

export function RaceStatusBadge({ status }: { status: RaceStatus }) {
  const meta = raceStatusMeta[status]
  return (
    <Badge tone={meta.tone} dot>
      {meta.label}
    </Badge>
  )
}
