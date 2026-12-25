import { useState } from 'react'
import { api } from '../../../api/client'
import type { StaffMember, TicketDetails, TicketPriority, TicketStatus } from '../../../api/types'
import { Button } from '../../../components/Button'
import { ConfirmDialog } from '../../../components/ConfirmDialog'
import { ErrorAlert } from '../../../components/Feedback'
import { SelectField } from '../../../components/Field'
import { useAction } from '../../../hooks/useAction'
import { useApi } from '../../../hooks/useApi'
import { t } from '../../../i18n'
import { changeTicket, type TicketPart } from './changeTicket'

interface Change {
  status?: TicketStatus
  priority?: TicketPriority
  assigneeId?: string | null
}

export function TicketProperties({ ticket, onChanged, reload }: TicketPart) {
  const { data: activeStaff } = useApi<StaffMember[]>('/api/users/assignees')
  const [askToClose, setAskToClose] = useState(false)
  const { busy, error, run } = useAction()
  const closed = ticket.status === 'Closed'

  async function change(values: Change) {
    await run(async () => {
      const request = { version: ticket.version, ...values }
      onChanged(await changeTicket(() => api.patch<TicketDetails>(`/api/tickets/${ticket.id}`, request), reload))
    })
    setAskToClose(false)
  }

  // A disabled agent is not in the list, but the ticket may still be assigned to them.
  const staff = activeStaff ?? []
  const { assignee } = ticket
  const options = assignee && !staff.some((member) => member.id === assignee.id) ? [assignee, ...staff] : staff

  return (
    <section className="card">
      <h2>{t.ticket.handling}</h2>
      <div className="stack">
        <p>
          <strong>{t.ticketList.status}:</strong> {t.status[ticket.status]}
        </p>
        {ticket.nextStatuses.map((status) => (
          <Button
            key={status}
            variant="secondary"
            busy={busy}
            onClick={() => (status === 'Closed' ? setAskToClose(true) : void change({ status }))}
          >
            {status === 'InProgress' && ticket.status !== 'New' ? t.ticket.reopen : t.ticket.moveTo[status]}
          </Button>
        ))}
      </div>
      <SelectField
        label={t.ticketList.priority}
        required
        value={ticket.priority}
        disabled={closed || busy}
        onChange={(event) => void change({ priority: event.target.value as TicketPriority })}
      >
        {Object.entries(t.priority).map(([value, name]) => (
          <option key={value} value={value}>
            {name}
          </option>
        ))}
      </SelectField>
      <SelectField
        label={t.ticketList.assignee}
        required
        value={assignee?.id ?? ''}
        disabled={closed || busy}
        onChange={(event) => void change({ assigneeId: event.target.value || null })}
      >
        <option value="">{t.ticketList.nobody}</option>
        {options.map((member) => (
          <option key={member.id} value={member.id}>
            {member.name}
          </option>
        ))}
      </SelectField>
      <ErrorAlert error={error} texts={{ 409: t.ticket.changedMeanwhile }} />
      {askToClose && (
        <ConfirmDialog
          title={t.ticket.closeTitle}
          confirm={t.ticket.moveTo.Closed}
          busy={busy}
          onConfirm={() => void change({ status: 'Closed' })}
          onCancel={() => setAskToClose(false)}
        >
          <p>{t.ticket.closeText}</p>
        </ConfirmDialog>
      )}
    </section>
  )
}
