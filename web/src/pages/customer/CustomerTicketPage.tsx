import { useState, type FormEvent } from 'react'
import { useParams } from 'react-router'
import { api, ApiError } from '../../api/client'
import type { PublicTicket } from '../../api/types'
import { Button } from '../../components/Button'
import { ButtonLink } from '../../components/ButtonLink'
import { Alert, ErrorAlert, Loading } from '../../components/Feedback'
import { TextAreaField } from '../../components/Field'
import { StatusLabel } from '../../components/Labels'
import { Message } from '../../components/Message'
import { Page } from '../../components/Page'
import { useApi } from '../../hooks/useApi'
import { t } from '../../i18n'
import { paths } from '../../paths'
import { checkText, limits } from '../../validation'

export function CustomerTicketPage() {
  const { token = '' } = useParams()
  // The key starts a fresh page if the address changes to another ticket.
  return <CustomerTicket key={token} url={`/api/public/tickets/${encodeURIComponent(token)}`} />
}

function CustomerTicket({ url }: { url: string }) {
  // No message tells the customer about an answer, so a tab they come back to must be up to date.
  const { data: ticket, error, reload, replace } = useApi<PublicTicket>(url)

  if (!ticket) {
    return (
      <Page title={t.pages.customerTicket}>
        {error === null ? <Loading /> : <LoadFailure error={error} onRetry={() => void reload()} />}
      </Page>
    )
  }

  return (
    <Page title={t.customerTicket.title(ticket.number)}>
      <div className="ticket-summary">
        <h2 dir="auto">{ticket.subject}</h2>
        <p>
          <StatusLabel status={ticket.status} /> {t.customerTicket.explanation[ticket.status]}
        </p>
      </div>
      <ErrorAlert error={error} onRetry={() => void reload()} />
      <section className="conversation" aria-label={t.customerTicket.conversation}>
        <Message author={t.customerTicket.you} kind="customer" body={ticket.description} createdAt={ticket.createdAt} />
        {ticket.messages.map((message, index) => (
          <Message
            key={index}
            author={message.authorType === 'Customer' ? t.customerTicket.you : t.customerTicket.team}
            kind={message.authorType === 'Customer' ? 'customer' : 'agent'}
            body={message.body}
            createdAt={message.createdAt}
          />
        ))}
      </section>
      <Reply url={url} closed={ticket.status === 'Closed'} onSent={replace} onRefused={reload} />
    </Page>
  )
}

function LoadFailure({ error, onRetry }: { error: unknown; onRetry: () => void }) {
  if (error instanceof ApiError && error.status === 404) {
    return (
      <>
        <Alert kind="error">{t.customerTicket.badLink}</Alert>
        <OpenNewTicket />
      </>
    )
  }
  return <ErrorAlert error={error} onRetry={onRetry} />
}

interface ReplyProps {
  url: string
  closed: boolean
  onSent: (ticket: PublicTicket) => void
  /** Loads the ticket again after the server refused a reply because the ticket is closed. */
  onRefused: () => Promise<void>
}

function Reply({ url, closed, onSent, onRefused }: ReplyProps) {
  const [body, setBody] = useState('')
  const [fieldError, setFieldError] = useState<string>()
  const [sendError, setSendError] = useState<unknown>(null)
  const [busy, setBusy] = useState(false)
  const [sent, setSent] = useState(false)

  if (closed && !body) return <OpenNewTicket />

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    const found = checkText(body, limits.messageBody)
    setFieldError(found)
    setSendError(null)
    setSent(false)
    if (found) return

    setBusy(true)
    try {
      onSent(await api.post<PublicTicket>(`${url}/messages`, { body: body.trim() }))
      setBody('')
      setSent(true)
    } catch (error) {
      if (error instanceof ApiError && error.status === 409) await onRefused()
      else setSendError(error)
    } finally {
      setBusy(false)
    }
  }

  return (
    <form className="form" noValidate onSubmit={(event) => void handleSubmit(event)}>
      <TextAreaField
        label={t.customerTicket.reply}
        required
        value={body}
        error={fieldError}
        readOnly={closed}
        onChange={(event) => {
          setBody(event.target.value)
          setSent(false)
          if (fieldError) setFieldError(checkText(event.target.value, limits.messageBody))
        }}
      />
      {closed ? (
        <>
          <Alert kind="error">{t.customerTicket.closedWhileWriting}</Alert>
          <OpenNewTicket />
        </>
      ) : (
        <>
          <ErrorAlert error={sendError} />
          {sent && <Alert kind="success">{t.customerTicket.sent}</Alert>}
          <div className="button-row">
            <Button type="submit" busy={busy}>
              {busy ? t.customerTicket.sending : t.customerTicket.send}
            </Button>
          </div>
        </>
      )}
    </form>
  )
}

function OpenNewTicket() {
  return (
    <div className="button-row">
      <ButtonLink to={paths.newTicket} variant="secondary">
        {t.customerTicket.openNew}
      </ButtonLink>
    </div>
  )
}
