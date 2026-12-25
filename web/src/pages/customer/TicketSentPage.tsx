import { useState } from 'react'
import { Navigate, useLocation } from 'react-router'
import type { OpenTicketResponse } from '../../api/types'
import { Button } from '../../components/Button'
import { ButtonLink } from '../../components/ButtonLink'
import { Alert } from '../../components/Feedback'
import { TextField } from '../../components/Field'
import { Page } from '../../components/Page'
import { t } from '../../i18n'
import { customerTicketPath, paths } from '../../paths'

export function TicketSentPage() {
  // Kept by the browser for this tab, so reloading the page still shows the link.
  const ticket = useLocation().state as OpenTicketResponse | null
  const [copy, setCopy] = useState<'none' | 'done' | 'failed'>('none')

  if (!ticket?.token) return <Navigate to={paths.newTicket} replace />

  const path = customerTicketPath(ticket.token)
  const link = window.location.origin + path

  async function handleCopy() {
    try {
      await navigator.clipboard.writeText(link)
      setCopy('done')
    } catch {
      setCopy('failed')
    }
  }

  return (
    <Page title={t.pages.ticketSent}>
      <p className="ticket-number">{t.ticketSent.number(ticket.number)}</p>
      <section className="card">
        <h2>{t.ticketSent.keepLink}</h2>
        <p>{t.ticketSent.why}</p>
        <TextField
          label={t.ticketSent.link}
          type="url"
          value={link}
          readOnly
          required
          onFocus={(event) => event.target.select()}
        />
        <div className="button-row">
          <Button onClick={() => void handleCopy()}>{t.ticketSent.copy}</Button>
          <ButtonLink to={path} variant="secondary">
            {t.ticketSent.open}
          </ButtonLink>
        </div>
        {copy === 'done' && <Alert kind="success">{t.ticketSent.copied}</Alert>}
        {copy === 'failed' && <Alert kind="error">{t.ticketSent.copyFailed}</Alert>}
      </section>
      <p>{t.ticketSent.lost}</p>
    </Page>
  )
}
