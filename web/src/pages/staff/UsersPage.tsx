import { useState, type FormEvent } from 'react'
import { Link } from 'react-router'
import { api, ApiError } from '../../api/client'
import type { UserDetails, UserRole } from '../../api/types'
import { Button } from '../../components/Button'
import { ConfirmDialog } from '../../components/ConfirmDialog'
import { CopyField } from '../../components/CopyField'
import { ErrorAlert, Loading } from '../../components/Feedback'
import { SelectField, TextField } from '../../components/Field'
import { Page } from '../../components/Page'
import { useAction } from '../../hooks/useAction'
import { useApi } from '../../hooks/useApi'
import { t } from '../../i18n'
import { paths } from '../../paths'
import { useSession } from '../../session/session'
import { checkEmail, checkText, cleanContact, limits } from '../../validation'

/** A password that the server shows only once. */
interface NewPassword {
  name: string
  password: string
}

export function UsersPage() {
  const { data: users, error, reload } = useApi<UserDetails[]>('/api/users')
  const [adding, setAdding] = useState(false)
  const [newPassword, setNewPassword] = useState<NewPassword | null>(null)

  async function handlePassword(created: NewPassword) {
    setNewPassword(created)
    setAdding(false)
    await reload()
  }

  return (
    <Page title={t.pages.users}>
      {newPassword && (
        <section className="card">
          <h2>{t.users.passwordTitle(newPassword.name)}</h2>
          <p>{t.users.passwordText}</p>
          {/* The key forgets that the previous password was copied. */}
          <CopyField
            key={newPassword.password}
            label={t.users.temporaryPassword}
            value={newPassword.password}
            copy={t.users.copyPassword}
            copied={t.users.passwordCopied}
          >
            <Button variant="secondary" onClick={() => setNewPassword(null)}>
              {t.users.passwordDone}
            </Button>
          </CopyField>
        </section>
      )}
      {adding ? (
        <AddUser onAdded={handlePassword} onCancel={() => setAdding(false)} />
      ) : (
        <div className="button-row">
          <Button onClick={() => setAdding(true)}>{t.users.add}</Button>
        </div>
      )}
      <ErrorAlert error={error} onRetry={() => void reload()} />
      {users ? (
        <ul className="user-list">
          {users.map((user) => (
            <li key={user.id} className="card">
              <User user={user} onChanged={reload} onPassword={handlePassword} />
            </li>
          ))}
        </ul>
      ) : (
        error === null && <Loading />
      )}
    </Page>
  )
}

function AddUser({ onAdded, onCancel }: { onAdded: (created: NewPassword) => Promise<void>; onCancel: () => void }) {
  const [name, setName] = useState('')
  const [email, setEmail] = useState('')
  const [role, setRole] = useState<UserRole>('Agent')
  const [errors, setErrors] = useState<{ name?: string; email?: string }>({})
  const { busy, error, run, clearError } = useAction()

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    clearError()
    const found = { name: checkText(name, limits.userName), email: checkEmail(email) }
    setErrors(found)
    if (found.name || found.email) return

    await run(async () => {
      try {
        const request = { name: name.trim(), email: cleanContact(email), role }
        const created = await api.post<{ user: UserDetails; temporaryPassword: string }>('/api/users', request)
        await onAdded({ name: created.user.name, password: created.temporaryPassword })
      } catch (failure) {
        if (failure instanceof ApiError && failure.fields.includes('email')) setErrors({ email: t.users.emailTaken })
        else throw failure
      }
    })
  }

  return (
    <form className="card" noValidate onSubmit={(event) => void handleSubmit(event)}>
      <h2>{t.users.add}</h2>
      <TextField
        label={t.newTicket.name}
        required
        autoComplete="off"
        value={name}
        error={errors.name}
        onChange={(event) => setName(event.target.value)}
      />
      <TextField
        label={t.newTicket.email}
        type="email"
        required
        autoComplete="off"
        value={email}
        error={errors.email}
        onChange={(event) => setEmail(event.target.value)}
      />
      <RoleField value={role} onChange={setRole} />
      <ErrorAlert error={error} />
      <div className="button-row">
        <Button type="submit" busy={busy}>
          {t.users.create}
        </Button>
        <Button variant="secondary" disabled={busy} onClick={onCancel}>
          {t.common.cancel}
        </Button>
      </div>
    </form>
  )
}

interface UserProps {
  user: UserDetails
  onChanged: () => Promise<void>
  onPassword: (created: NewPassword) => Promise<void>
}

function User({ user, onChanged, onPassword }: UserProps) {
  const { session } = useSession()
  const [mode, setMode] = useState<'view' | 'edit' | 'disable' | 'reset'>('view')
  const { busy, error, run } = useAction()
  const isMe = user.id === session?.id

  async function setActive(active: boolean) {
    await run(async () => {
      await api.patch(`/api/users/${user.id}`, { active })
      await onChanged()
    })
    setMode('view')
  }

  async function resetPassword() {
    await run(async () => {
      const { temporaryPassword } = await api.post<{ temporaryPassword: string }>(`/api/users/${user.id}/password-reset`)
      await onPassword({ name: user.name, password: temporaryPassword })
    })
    setMode('view')
  }

  if (mode === 'edit') return <EditUser user={user} isMe={isMe} onChanged={onChanged} onDone={() => setMode('view')} />

  return (
    <>
      <div>
        <h2>
          <bdi>{user.name}</bdi>
        </h2>
        <p className="muted">
          <bdi dir="ltr">{user.email}</bdi>
        </p>
        <p>
          <span className="label label-new">{t.role[user.role]}</span>{' '}
          {!user.active && <span className="label label-high">{t.users.disabled}</span>}{' '}
          {user.active && user.mustChangePassword && <span className="label label-inprogress">{t.users.temporary}</span>}
        </p>
      </div>
      <ErrorAlert error={error} texts={{ 409: t.users.lastAdmin }} />
      <div className="button-row">
        <Button variant="secondary" disabled={busy} onClick={() => setMode('edit')}>
          {t.users.edit}
        </Button>
        {isMe ? (
          <Link className="button button-secondary" to={paths.changePassword}>
            {t.pages.changePassword}
          </Link>
        ) : user.active ? (
          <>
            <Button variant="secondary" disabled={busy} onClick={() => setMode('reset')}>
              {t.users.reset}
            </Button>
            <Button variant="secondary" disabled={busy} onClick={() => setMode('disable')}>
              {t.users.disable}
            </Button>
          </>
        ) : (
          <Button variant="secondary" busy={busy} onClick={() => void setActive(true)}>
            {t.users.enable}
          </Button>
        )}
      </div>
      {mode === 'disable' && (
        <ConfirmDialog
          title={t.users.disableTitle(user.name)}
          confirm={t.users.disable}
          danger
          busy={busy}
          onConfirm={() => void setActive(false)}
          onCancel={() => setMode('view')}
        >
          <p>{t.users.disableText}</p>
        </ConfirmDialog>
      )}
      {mode === 'reset' && (
        <ConfirmDialog
          title={t.users.resetTitle(user.name)}
          confirm={t.users.reset}
          busy={busy}
          onConfirm={() => void resetPassword()}
          onCancel={() => setMode('view')}
        >
          <p>{t.users.resetText}</p>
        </ConfirmDialog>
      )}
    </>
  )
}

interface EditUserProps {
  user: UserDetails
  isMe: boolean
  onChanged: () => Promise<void>
  onDone: () => void
}

function EditUser({ user, isMe, onChanged, onDone }: EditUserProps) {
  const { session, update } = useSession()
  const [name, setName] = useState(user.name)
  const [role, setRole] = useState(user.role)
  const [nameError, setNameError] = useState<string>()
  const { busy, error, run } = useAction()

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    const found = checkText(name, limits.userName)
    setNameError(found)
    if (found) return

    const succeeded = await run(async () => {
      const saved = await api.patch<UserDetails>(`/api/users/${user.id}`, { name: name.trim(), role })
      if (isMe && session) update({ ...session, name: saved.name })
      await onChanged()
    })
    if (succeeded) onDone()
  }

  return (
    <form className="form" noValidate onSubmit={(event) => void handleSubmit(event)}>
      <TextField
        label={t.newTicket.name}
        required
        autoComplete="off"
        value={name}
        error={nameError}
        onChange={(event) => setName(event.target.value)}
      />
      {/* Admins cannot take away their own role by mistake. Another admin can. */}
      {!isMe && <RoleField value={role} onChange={setRole} />}
      <ErrorAlert error={error} texts={{ 409: t.users.lastAdmin }} />
      <div className="button-row">
        <Button type="submit" busy={busy}>
          {t.users.save}
        </Button>
        <Button variant="secondary" disabled={busy} onClick={onDone}>
          {t.common.cancel}
        </Button>
      </div>
    </form>
  )
}

function RoleField({ value, onChange }: { value: UserRole; onChange: (role: UserRole) => void }) {
  return (
    <SelectField
      label={t.users.role}
      hint={t.users.roleHint}
      required
      value={value}
      onChange={(event) => onChange(event.target.value as UserRole)}
    >
      <option value="Agent">{t.role.Agent}</option>
      <option value="Admin">{t.role.Admin}</option>
    </SelectField>
  )
}
