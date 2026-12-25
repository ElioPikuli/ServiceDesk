import { useState } from 'react'
import { api } from '../../../api/client'
import { Button } from '../../../components/Button'
import { ConfirmDialog } from '../../../components/ConfirmDialog'
import { CopyField } from '../../../components/CopyField'
import { ErrorAlert } from '../../../components/Feedback'
import { useAction } from '../../../hooks/useAction'
import { t } from '../../../i18n'
import { customerTicketPath } from '../../../paths'
import { changeTicket, type TicketPart } from './changeTicket'

export function CustomerCard({ ticket, reload }: TicketPart) {
  const [asking, setAsking] = useState(false)
  const [link, setLink] = useState<string>()
  const { busy, error, run } = useAction()

  async function replaceLink() {
    await run(async () => {
      const { token } = await changeTicket(
        () => api.post<{ token: string }>(`/api/tickets/${ticket.id}/link`, { version: ticket.version }),
        reload,
      )
      setLink(window.location.origin + customerTicketPath(token))
      await reload()
    })
    setAsking(false)
  }

  return (
    <section className="card">
      <h2>{t.ticket.customer}</h2>
      <dl className="details">
        <dt>{t.newTicket.name}</dt>
        <dd>
          <bdi>{ticket.customerName}</bdi>
        </dd>
        <dt>{t.newTicket.phone}</dt>
        <dd>
          <a href={`tel:${ticket.phone.replace(/[^\d+]/g, '')}`} dir="ltr">
            {ticket.phone}
          </a>
        </dd>
        <dt>{t.newTicket.email}</dt>
        <dd>
          <a href={`mailto:${encodeURIComponent(ticket.email)}`} dir="ltr">
            {ticket.email}
          </a>
        </dd>
      </dl>
      {link ? (
        <CopyField label={t.ticket.newLink} value={link} copy={t.ticketSent.copy} copied={t.ticket.linkCopied} />
      ) : (
        ticket.status !== 'Closed' && (
          <Button variant="secondary" onClick={() => setAsking(true)}>
            {t.ticket.replaceLink}
          </Button>
        )
      )}
      <ErrorAlert error={error} texts={{ 409: t.ticket.changedMeanwhile }} />
      {asking && (
        <ConfirmDialog
          title={t.ticket.replaceLink}
          confirm={t.ticket.replaceLinkConfirm}
          busy={busy}
          onConfirm={() => void replaceLink()}
          onCancel={() => setAsking(false)}
        >
          <p>{t.ticket.replaceLinkText}</p>
        </ConfirmDialog>
      )}
    </section>
  )
}
