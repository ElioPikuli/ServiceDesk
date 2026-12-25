import { useState, type FormEvent } from 'react'
import { Navigate, useLocation } from 'react-router'
import { Button } from '../../components/Button'
import { ErrorAlert } from '../../components/Feedback'
import { TextField } from '../../components/Field'
import { Page } from '../../components/Page'
import { useAction } from '../../hooks/useAction'
import { t } from '../../i18n'
import { paths } from '../../paths'
import { useSession } from '../../session/session'

export function LoginPage() {
  const { session, logIn } = useSession()
  const location = useLocation()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [submitted, setSubmitted] = useState(false)
  const { busy, error, run } = useAction()

  if (session) {
    const from = (location.state as { from?: string } | null)?.from
    return <Navigate to={from ?? paths.tickets} replace />
  }

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setSubmitted(true)
    if (!email.trim() || !password) return
    // After a wrong password, only the password has to be typed again.
    if (!(await run(() => logIn(email.trim(), password)))) setPassword('')
  }

  return (
    <Page title={t.pages.login}>
      <form className="form narrow" noValidate onSubmit={(event) => void handleSubmit(event)}>
        <TextField
          label={t.login.email}
          type="email"
          autoComplete="username"
          required
          value={email}
          error={submitted && !email.trim() ? t.fieldErrors.required : undefined}
          onChange={(event) => setEmail(event.target.value)}
        />
        <TextField
          label={t.login.password}
          type="password"
          autoComplete="current-password"
          required
          value={password}
          error={submitted && !busy && error === null && !password ? t.fieldErrors.required : undefined}
          onChange={(event) => setPassword(event.target.value)}
        />
        <ErrorAlert error={error} texts={{ 401: t.login.refused }} />
        <div className="button-row">
          <Button type="submit" busy={busy}>
            {t.login.submit}
          </Button>
        </div>
        <p className="field-hint">{t.login.forgot}</p>
      </form>
    </Page>
  )
}
