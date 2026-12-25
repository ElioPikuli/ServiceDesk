import { Navigate, useLocation } from 'react-router'
import type { OpenTicketResponse } from '../../api/types'
import { ButtonLink } from '../../components/ButtonLink'
import { CopyField } from '../../components/CopyField'
import { Page } from '../../components/Page'
import { t } from '../../i18n'
import { customerTicketPath, paths } from '../../paths'

export function TicketSentPage() {
  // Kept by the browser for this tab, so reloading the page still shows the link.
  const ticket = useLocation().state as OpenTicketResponse | null

  if (!ticket?.token) return <Navigate to={paths.newTicket} replace />

  const path = customerTicketPath(ticket.token)
  const link = window.location.origin + path

  return (
    <Page title={t.pages.ticketSent}>
      <p className="ticket-number">{t.ticketSent.number(ticket.number)}</p>
      <section className="card">
        <h2>{t.ticketSent.keepLink}</h2>
        <p>{t.ticketSent.why}</p>
        <CopyField label={t.ticketSent.link} value={link} copy={t.ticketSent.copy} copied={t.ticketSent.copied}>
          <ButtonLink to={path} variant="secondary">
            {t.ticketSent.open}
          </ButtonLink>
        </CopyField>
      </section>
      <p>{t.ticketSent.lost}</p>
    </Page>
  )
}
