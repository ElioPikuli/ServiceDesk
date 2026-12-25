import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react'
import { useParams } from 'react-router'
import { api, ApiError } from '../../api/client'
import type { AuthorType, PublicTicket } from '../../api/types'
import { Button } from '../../components/Button'
import { ButtonLink } from '../../components/ButtonLink'
import { Alert, ErrorAlert, Loading } from '../../components/Feedback'
import { TextAreaField } from '../../components/Field'
import { StatusLabel } from '../../components/Labels'
import { Page } from '../../components/Page'
import { formatDateTime, t } from '../../i18n'
import { paths } from '../../paths'
import { checkText, limits } from '../../validation'

export function CustomerTicketPage() {
  const { token = '' } = useParams()
  // The key starts a fresh page if the address changes to another ticket.
  return <CustomerTicket key={token} url={`/api/public/tickets/${encodeURIComponent(token)}`} />
}

function CustomerTicket({ url }: { url: string }) {
  const [ticket, setTicket] = useState<PublicTicket | null>(null)
  const [loadError, setLoadError] = useState<unknown>(null)
  /** Counts the answers shown, so a slow older answer never replaces a newer one. */
  const shown = useRef(0)

  const show = useCallback((latest: PublicTicket) => {
    shown.current += 1
    setTicket(latest)
    setLoadError(null)
  }, [])

  const load = useCallback(
    (signal?: AbortSignal) => {
      const before = shown.current
      return api.get<PublicTicket>(url, signal).then(
        (latest) => {
          if (shown.current === before) show(latest)
        },
        (error: unknown) => {
          if (!signal?.aborted) setLoadError(error)
        },
      )
    },
    [url, show],
  )

  useEffect(() => {
    const controller = new AbortController()
    void load(controller.signal)

    // No message tells the customer about an answer, so a tab they come back to must be up to date.
    const refresh = () => {
      if (document.visibilityState === 'visible') void load(controller.signal)
    }
    document.addEventListener('visibilitychange', refresh)
    return () => {
      controller.abort()
      document.removeEventListener('visibilitychange', refresh)
    }
  }, [load])

  if (!ticket) {
    return (
      <Page title={t.pages.customerTicket}>
        {loadError === null ? <Loading /> : <LoadFailure error={loadError} onRetry={() => void load()} />}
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
      {loadError !== null && <ErrorAlert error={loadError} onRetry={() => void load()} />}
      <section className="conversation" aria-label={t.customerTicket.conversation}>
        <Message author="Customer" body={ticket.description} createdAt={ticket.createdAt} />
        {ticket.messages.map((message, index) => (
          <Message key={index} author={message.authorType} body={message.body} createdAt={message.createdAt} />
        ))}
      </section>
      <Reply url={url} closed={ticket.status === 'Closed'} onSent={show} onRefused={load} />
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

function Message({ author, body, createdAt }: { author: AuthorType; body: string; createdAt: string }) {
  return (
    <article className={`message message-${author.toLowerCase()}`}>
      <header>
        <strong>{author === 'Customer' ? t.customerTicket.you : t.customerTicket.team}</strong>{' '}
        <time dateTime={createdAt}>{formatDateTime(createdAt)}</time>
      </header>
      <p className="user-text" dir="auto">
        {body}
      </p>
    </article>
  )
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
          {sendError !== null && <ErrorAlert error={sendError} />}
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
