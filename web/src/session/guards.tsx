import { Navigate, Outlet, useLocation } from 'react-router'
import { Page } from '../components/Page'
import { t } from '../i18n'
import { paths } from '../paths'
import { useSession } from './session'

// These only decide what to show. The API checks every request by itself.

/** Sends visitors to the login page, and users with a temporary password to replace it. */
export function RequireLogin() {
  const { session, choseToLeave } = useSession()
  const location = useLocation()

  if (!session) {
    const from = choseToLeave ? undefined : location.pathname + location.search
    return <Navigate to={paths.login} replace state={{ from }} />
  }
  if (session.mustChangePassword && location.pathname !== paths.changePassword) {
    return <Navigate to={paths.changePassword} replace />
  }
  return <Outlet />
}

export function RequireAdmin() {
  const { session } = useSession()

  if (session?.role !== 'Admin') {
    return (
      <Page title={t.forbidden.title}>
        <p>{t.forbidden.text}</p>
      </Page>
    )
  }
  return <Outlet />
}
