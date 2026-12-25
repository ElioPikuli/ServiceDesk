import { useState } from 'react'
import { Link, NavLink, Outlet } from 'react-router'
import { Button } from '../components/Button'
import { ErrorAlert } from '../components/Feedback'
import { Layout } from '../components/Layout'
import { t } from '../i18n'
import { paths } from '../paths'
import { useSession } from '../session/session'

export function StaffLayout() {
  const { session } = useSession()
  const [logOutError, setLogOutError] = useState<unknown>(null)

  return (
    <Layout
      home={paths.tickets}
      wide
      header={session && <StaffHeader onLogOutError={setLogOutError} />}
    >
      <ErrorAlert error={logOutError} />
      <Outlet />
    </Layout>
  )
}

function StaffHeader({ onLogOutError }: { onLogOutError: (error: unknown) => void }) {
  const { session, logOut } = useSession()
  const [busy, setBusy] = useState(false)

  async function handleLogOut() {
    setBusy(true)
    onLogOutError(null)
    try {
      await logOut()
    } catch (error) {
      onLogOutError(error)
      setBusy(false)
    }
  }

  return (
    <>
      {!session?.mustChangePassword && (
        <nav className="nav" aria-label={t.staff.navigation}>
          <NavLink to={paths.tickets} end>
            {t.pages.tickets}
          </NavLink>
          {session?.role === 'Admin' && <NavLink to={paths.users}>{t.pages.users}</NavLink>}
        </nav>
      )}
      <div className="header-user">
        <Link to={paths.changePassword} title={t.pages.changePassword}>
          <bdi>{session?.name}</bdi>
        </Link>
        <Button variant="secondary" busy={busy} onClick={() => void handleLogOut()}>
          {t.staff.logout}
        </Button>
      </div>
    </>
  )
}
