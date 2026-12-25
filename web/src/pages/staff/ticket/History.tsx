import type { HistoryEntry, TicketPriority, TicketStatus } from '../../../api/types'
import { formatDateTime, t } from '../../../i18n'

export function History({ entries }: { entries: HistoryEntry[] }) {
  return (
    <details className="card">
      <summary>{t.history.title(entries.length)}</summary>
      {entries.length === 0 ? (
        <p>{t.history.empty}</p>
      ) : (
        <ol className="history">
          {entries.map((entry, index) => (
            <li key={index}>
              <p>{describe(entry)}</p>
              <p className="muted">
                <bdi>{entry.actor?.name ?? t.history.customer}</bdi>, {formatDateTime(entry.createdAt)}
              </p>
            </li>
          ))}
        </ol>
      )}
    </details>
  )
}

function describe({ type, oldValue, newValue }: HistoryEntry): string {
  switch (type) {
    case 'StatusChanged':
      return t.history.status(t.status[oldValue as TicketStatus], t.status[newValue as TicketStatus])
    case 'PriorityChanged':
      return t.history.priority(t.priority[oldValue as TicketPriority], t.priority[newValue as TicketPriority])
    case 'AssigneeChanged':
      return t.history.assignee(oldValue, newValue)
    case 'LinkReplaced':
      return t.history.link
  }
}
