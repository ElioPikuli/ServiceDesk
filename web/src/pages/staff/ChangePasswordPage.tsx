import { useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router'
import { api, ApiError } from '../../api/client'
import type { StaffSession } from '../../api/types'
import { Button } from '../../components/Button'
import { Alert, ErrorAlert } from '../../components/Feedback'
import { TextField } from '../../components/Field'
import { Page } from '../../components/Page'
import { useAction } from '../../hooks/useAction'
import { t } from '../../i18n'
import { paths } from '../../paths'
import { useSession } from '../../session/session'
import { checkNewPassword } from '../../validation'

interface Errors {
  current?: string
  next?: string
  repeat?: string
}

export function ChangePasswordPage() {
  const { session, update } = useSession()
  const navigate = useNavigate()
  const [current, setCurrent] = useState('')
  const [next, setNext] = useState('')
  const [repeat, setRepeat] = useState('')
  const [errors, setErrors] = useState<Errors>({})
  const { busy, error, run, clearError } = useAction()

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    clearError()
    const found: Errors = {
      current: current ? undefined : t.fieldErrors.required,
      next: checkNewPassword(next) ?? (next === current ? t.changePassword.same : undefined),
      repeat: repeat === next ? undefined : t.changePassword.different,
    }
    setErrors(found)
    if (found.current || found.next || found.repeat) return

    await run(async () => {
      try {
        update(await api.post<StaffSession>('/api/auth/password', { currentPassword: current, newPassword: next }))
        await navigate(paths.tickets)
      } catch (failure) {
        if (failure instanceof ApiError && failure.fields.includes('currentPassword')) {
          setErrors({ current: t.changePassword.wrong })
          return
        }
        throw failure
      }
    })
  }

  return (
    <Page title={t.pages.changePassword}>
      <form className="form narrow" noValidate onSubmit={(event) => void handleSubmit(event)}>
        {session?.mustChangePassword && <Alert kind="info">{t.changePassword.temporary}</Alert>}
        {/* Tells password managers whose password this is. */}
        <input type="text" autoComplete="username" value={session?.email ?? ''} readOnly hidden />
        <TextField
          label={t.changePassword.current}
          type="password"
          autoComplete="current-password"
          required
          value={current}
          error={errors.current}
          onChange={(event) => setCurrent(event.target.value)}
        />
        <TextField
          label={t.changePassword.next}
          hint={t.changePassword.rule}
          type="password"
          autoComplete="new-password"
          required
          value={next}
          error={errors.next}
          onChange={(event) => setNext(event.target.value)}
        />
        <TextField
          label={t.changePassword.repeat}
          type="password"
          autoComplete="new-password"
          required
          value={repeat}
          error={errors.repeat}
          onChange={(event) => setRepeat(event.target.value)}
        />
        <ErrorAlert error={error} />
        <div className="button-row">
          <Button type="submit" busy={busy}>
            {t.changePassword.submit}
          </Button>
        </div>
        <p className="field-hint">{t.changePassword.note}</p>
      </form>
    </Page>
  )
}
