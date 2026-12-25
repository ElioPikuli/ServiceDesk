import { useState } from 'react'
import { Link, useLocation, useNavigate, useParams } from 'react-router'
import { ApiError } from '../../../api/client'
import type { StaffSession, TicketDetails } from '../../../api/types'
import { Alert, ErrorAlert, Loading } from '../../../components/Feedback'
import { PriorityLabel, StatusLabel } from '../../../components/Labels'
import { Message } from '../../../components/Message'
import { Page } from '../../../components/Page'
import { useApi } from '../../../hooks/useApi'
import { t } from '../../../i18n'
import { paths } from '../../../paths'
import { useSession } from '../../../session/session'
import type { TicketPart } from './changeTicket'
import { CustomerCard } from './CustomerCard'
import { DeleteTicket } from './DeleteTicket'
import { History } from './History'
import { ReplyBox } from './ReplyBox'
import { TicketProperties } from './TicketProperties'

export function TicketPage() {
  const { id = '' } = useParams()
  const { session } = useSession()
  // The key starts a fresh page for every ticket.
  return session && <LoadedTicket key={id} id={id} session={session} />
}

function LoadedTicket({ id, session }: { id: string; session: StaffSession }) {
  const { data: ticket, error, reload, replace } = useApi<TicketDetails>(`/api/tickets/${encodeURIComponent(id)}`)

  if (!ticket) {
    return (
      <Page title={t.pages.ticket}>
        <BackToList />
        {error === null ? (
          <Loading />
        ) : error instanceof ApiError && error.status === 404 ? (
          <Alert kind="error">{t.ticket.notFound}</Alert>
        ) : (
          <ErrorAlert error={error} onRetry={() => void reload()} />
        )}
      </Page>
    )
  }

  return <Ticket ticket={ticket} session={session} loadError={error} reload={reload} replace={replace} />
}

interface TicketProps {
  ticket: TicketDetails
  session: StaffSession
  loadError: unknown
  reload: () => Promise<void>
  replace: (ticket: TicketDetails) => void
}

function Ticket({ ticket, session, loadError, reload, replace }: TicketProps) {
  const navigate = useNavigate()
  const listPath = useListPath()
  /** How many messages the user has had a chance to read. */
  const [seen, setSeen] = useState(ticket.messages.length)

  const part: TicketPart = {
    ticket,
    reload,
    onChanged: (changed) => {
      setSeen(changed.messages.length)
      replace(changed)
    },
  }

  return (
    <Page title={t.ticket.title(ticket.number)}>
      <BackToList />
      <div className="ticket-summary">
        <h2 dir="auto">{ticket.subject}</h2>
        <p>
          <StatusLabel status={ticket.status} />{' '}
          {ticket.priority !== 'Normal' && <PriorityLabel priority={ticket.priority} />} {t.category[ticket.category]}
        </p>
      </div>
      <ErrorAlert error={loadError} onRetry={() => void reload()} />
      <div className="ticket-columns">
        <div className="ticket-main">
          <section className="conversation" aria-label={t.ticket.conversation}>
            <Message
              author={ticket.customerName}
              kind="customer"
              body={ticket.description}
              createdAt={ticket.createdAt}
            />
            {ticket.messages.map((message) => (
              <Message
                key={message.id}
                author={message.author?.name ?? ticket.customerName}
                kind={message.isInternal ? 'note' : message.authorType === 'Customer' ? 'customer' : 'agent'}
                tag={message.isInternal ? t.ticket.note : undefined}
                body={message.body}
                createdAt={message.createdAt}
              />
            ))}
          </section>
          <ReplyBox {...part} userId={session.id} hasNews={ticket.messages.length > seen} />
        </div>
        <div className="ticket-side">
          <TicketProperties {...part} />
          <CustomerCard {...part} />
          <History entries={ticket.history} />
          {session.role === 'Admin' && (
            <DeleteTicket ticket={ticket} onDeleted={() => void navigate(listPath, { replace: true })} />
          )}
        </div>
      </div>
    </Page>
  )
}

/** The list as the user left it, with its filters. */
function useListPath(): string {
  const state = useLocation().state as { list?: string } | null
  return paths.tickets + (state?.list ?? '')
}

function BackToList() {
  return (
    <p>
      <Link to={useListPath()}>{t.ticket.back}</Link>
    </p>
  )
}
