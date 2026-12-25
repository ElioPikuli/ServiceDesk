import { useState } from 'react'
import { api } from '../../../api/client'
import type { TicketDetails } from '../../../api/types'
import { Button } from '../../../components/Button'
import { Alert, ErrorAlert } from '../../../components/Feedback'
import { TextAreaField } from '../../../components/Field'
import { useAction } from '../../../hooks/useAction'
import { t } from '../../../i18n'
import { checkText, limits } from '../../../validation'
import { changeTicket, type TicketPart } from './changeTicket'
import { useDraft } from './drafts'

interface Props extends TicketPart {
  userId: string
  /** True if messages arrived after the user opened the page. */
  hasNews: boolean
}

export function ReplyBox({ ticket, userId, hasNews, onChanged, reload }: Props) {
  const [draft, setDraft] = useDraft(userId, ticket.id)
  const [fieldError, setFieldError] = useState<string>()
  const [sent, setSent] = useState<string>()
  const { busy, error, run, clearError } = useAction()
  const closed = ticket.status === 'Closed'
  const { body, isInternal } = draft

  if (closed && !body) return <Alert kind="info">{t.ticket.closed}</Alert>

  async function send(waitForCustomer: boolean) {
    const found = checkText(body, limits.messageBody)
    setFieldError(found)
    setSent(undefined)
    clearError()
    if (found) return

    const succeeded = await run(async () => {
      const request = { version: ticket.version, body: body.trim(), isInternal, waitForCustomer }
      onChanged(
        await changeTicket(() => api.post<TicketDetails>(`/api/tickets/${ticket.id}/messages`, request), reload),
      )
    })
    if (succeeded) {
      setSent(isInternal ? t.ticket.noteSaved : t.ticket.replySent)
      setDraft({ body: '', isInternal: false })
    }
  }

  function choose(internal: boolean) {
    setDraft({ body, isInternal: internal })
    setSent(undefined)
  }

  const sendAndWait = (
    <Button key="wait" variant={ticket.status === 'Resolved' ? 'secondary' : 'primary'} busy={busy} onClick={() => void send(true)}>
      {t.ticket.sendAndWait}
    </Button>
  )
  const sendOnly = (
    <Button key="only" variant={ticket.status === 'Resolved' ? 'primary' : 'secondary'} busy={busy} onClick={() => void send(false)}>
      {t.ticket.sendOnly}
    </Button>
  )

  return (
    <section className={`card reply-box ${isInternal ? 'reply-box-note' : ''}`} aria-label={t.ticket.write}>
      <fieldset className="choice">
        <legend className="visually-hidden">{t.ticket.write}</legend>
        <label>
          <input type="radio" name="kind" checked={!isInternal} disabled={busy} onChange={() => choose(false)} />
          {t.ticket.toCustomer}
        </label>
        <label>
          <input type="radio" name="kind" checked={isInternal} disabled={busy} onChange={() => choose(true)} />
          {t.ticket.note}
        </label>
      </fieldset>
      <TextAreaField
        label={isInternal ? t.ticket.noteText : t.ticket.replyText}
        hint={isInternal ? t.ticket.noteHint : t.ticket.replyHint}
        required
        value={body}
        error={fieldError}
        readOnly={closed || busy}
        onChange={(event) => {
          setDraft({ body: event.target.value, isInternal })
          setSent(undefined)
          if (fieldError) setFieldError(checkText(event.target.value, limits.messageBody))
        }}
      />
      {closed ? (
        <Alert kind="error">{t.ticket.closedWhileWriting}</Alert>
      ) : (
        <>
          <ErrorAlert error={error} texts={{ 409: t.ticket.changedMeanwhile }} />
          {hasNews && error === null && <Alert kind="info">{t.ticket.news}</Alert>}
          {sent && <Alert kind="success">{sent}</Alert>}
          <div className="button-row">
            {isInternal ? (
              <Button busy={busy} onClick={() => void send(false)}>
                {t.ticket.saveNote}
              </Button>
            ) : ticket.status === 'WaitingForCustomer' ? (
              // Already waiting, so both buttons would do the same.
              <Button busy={busy} onClick={() => void send(false)}>
                {t.ticket.send}
              </Button>
            ) : ticket.status === 'Resolved' ? (
              // Waiting would reopen a finished ticket, so it is not the first choice here.
              [sendOnly, sendAndWait]
            ) : (
              [sendAndWait, sendOnly]
            )}
          </div>
        </>
      )}
    </section>
  )
}
