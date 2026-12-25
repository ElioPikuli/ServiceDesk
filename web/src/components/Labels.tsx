import type { TicketPriority, TicketStatus } from '../api/types'
import { t } from '../i18n'

export function StatusLabel({ status }: { status: TicketStatus }) {
  return <span className={`label label-${status.toLowerCase()}`}>{t.status[status]}</span>
}

export function PriorityLabel({ priority }: { priority: TicketPriority }) {
  return <span className={`label label-${priority.toLowerCase()}`}>{t.priorityLabel(t.priority[priority])}</span>
}
