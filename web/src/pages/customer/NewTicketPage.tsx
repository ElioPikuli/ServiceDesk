import { useEffect, useRef, useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router'
import { api, ApiError } from '../../api/client'
import type { OpenTicketRequest, OpenTicketResponse, TicketCategory } from '../../api/types'
import { Button } from '../../components/Button'
import { ErrorAlert } from '../../components/Feedback'
import { SelectField, TextAreaField, TextField } from '../../components/Field'
import { Page } from '../../components/Page'
import { t } from '../../i18n'
import { paths } from '../../paths'
import { checkEmail, checkPhone, checkText, cleanContact, limits } from '../../validation'

type FieldName = keyof OpenTicketRequest
type Values = Record<FieldName, string>
type Errors = Partial<Record<FieldName, string>>

const emptyForm: Values = { customerName: '', phone: '', email: '', category: '', subject: '', description: '' }

const checks: Record<FieldName, (value: string) => string | undefined> = {
  customerName: (value) => checkText(value, limits.customerName),
  phone: checkPhone,
  email: checkEmail,
  category: (value) => (value ? undefined : t.fieldErrors.choose),
  subject: (value) => checkText(value, limits.subject),
  description: (value) => checkText(value, limits.description),
}
const fieldNames = Object.keys(checks) as FieldName[]

export function NewTicketPage() {
  const navigate = useNavigate()
  const form = useRef<HTMLFormElement>(null)
  const [values, setValues] = useState(emptyForm)
  const [errors, setErrors] = useState<Errors>({})
  const [sendError, setSendError] = useState<unknown>(null)
  const [busy, setBusy] = useState(false)
  const [refusals, setRefusals] = useState(0)

  // After a refused attempt, go to the first field that needs attention.
  useEffect(() => {
    if (refusals > 0) form.current?.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus()
  }, [refusals])

  function refuse(found: Errors) {
    setErrors(found)
    setRefusals((count) => count + 1)
  }

  function change(name: FieldName, value: string) {
    setValues({ ...values, [name]: value })
    // A field is first checked on sending. After that, its error goes away as soon as it is fixed.
    if (errors[name]) setErrors({ ...errors, [name]: checks[name](value) })
  }

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setSendError(null)

    const found: Errors = {}
    for (const name of fieldNames) found[name] = checks[name](values[name])
    if (Object.values(found).some(Boolean)) {
      refuse(found)
      return
    }

    setBusy(true)
    try {
      const request: OpenTicketRequest = {
        customerName: values.customerName.trim(),
        phone: cleanContact(values.phone),
        email: cleanContact(values.email),
        category: values.category as TicketCategory,
        subject: values.subject.trim(),
        description: values.description.trim(),
      }
      const response = await api.post<OpenTicketResponse>('/api/public/tickets', request)
      // Replaces the form in the browser's history, so "back" cannot send it twice.
      // The token travels outside the address, where it would be easier to see.
      await navigate(paths.ticketSent, { replace: true, state: response })
    } catch (error) {
      setSendError(error)
      if (error instanceof ApiError) {
        const refused = fieldNames.filter((name) => error.fields.includes(name))
        if (refused.length > 0) refuse(Object.fromEntries(refused.map((name) => [name, t.fieldErrors.invalid])))
      }
      setBusy(false)
    }
  }

  /** What every field on this form has in common. */
  function field(name: FieldName) {
    return {
      name,
      required: true,
      value: values[name],
      error: errors[name],
      onChange: (event: { target: { value: string } }) => change(name, event.target.value),
    }
  }

  return (
    <Page title={t.pages.newTicket}>
      <p>{t.newTicket.intro}</p>
      {/* noValidate: our own messages replace the browser's, which follow the browser's language. */}
      <form ref={form} className="form" noValidate onSubmit={(event) => void handleSubmit(event)}>
        <TextField {...field('customerName')} label={t.newTicket.name} autoComplete="name" />
        <TextField
          {...field('phone')}
          label={t.newTicket.phone}
          hint={t.newTicket.phoneHint}
          type="tel"
          autoComplete="tel"
        />
        <TextField {...field('email')} label={t.newTicket.email} type="email" autoComplete="email" />
        <SelectField {...field('category')} label={t.newTicket.category}>
          <option value="">{t.newTicket.chooseCategory}</option>
          {Object.entries(t.category).map(([value, name]) => (
            <option key={value} value={value}>
              {name}
            </option>
          ))}
        </SelectField>
        <TextField {...field('subject')} label={t.newTicket.subject} hint={t.newTicket.subjectHint} autoComplete="off" />
        <TextAreaField {...field('description')} label={t.newTicket.description} />
        {sendError !== null && <ErrorAlert error={sendError} />}
        <div className="button-row">
          <Button type="submit" busy={busy}>
            {busy ? t.newTicket.sending : t.newTicket.send}
          </Button>
        </div>
      </form>
    </Page>
  )
}
