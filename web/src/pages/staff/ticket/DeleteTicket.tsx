import { useState } from 'react'
import { api } from '../../../api/client'
import type { TicketDetails } from '../../../api/types'
import { Button } from '../../../components/Button'
import { ConfirmDialog } from '../../../components/ConfirmDialog'
import { ErrorAlert } from '../../../components/Feedback'
import { useAction } from '../../../hooks/useAction'
import { t } from '../../../i18n'

export function DeleteTicket({ ticket, onDeleted }: { ticket: TicketDetails; onDeleted: () => void }) {
  const [asking, setAsking] = useState(false)
  const { busy, error, run } = useAction()

  async function handleDelete() {
    if (await run(() => api.delete(`/api/tickets/${ticket.id}`))) onDeleted()
    else setAsking(false)
  }

  return (
    <section className="stack">
      <Button variant="danger" onClick={() => setAsking(true)}>
        {t.ticket.delete}
      </Button>
      <ErrorAlert error={error} />
      {asking && (
        <ConfirmDialog
          title={t.ticket.deleteTitle(ticket.number)}
          confirm={t.ticket.deleteConfirm}
          danger
          busy={busy}
          onConfirm={() => void handleDelete()}
          onCancel={() => setAsking(false)}
        >
          <p>{t.ticket.deleteText}</p>
        </ConfirmDialog>
      )}
    </section>
  )
}
