import { Link } from 'react-router'
import { Page } from '../components/Page'
import { t } from '../i18n'
import { paths } from '../paths'

export function NotFoundPage({ forStaff = false }: { forStaff?: boolean }) {
  return (
    <Page title={t.notFound.title}>
      <p>{t.notFound.text}</p>
      <p>
        {forStaff ? (
          <Link to={paths.tickets}>{t.notFound.staffHome}</Link>
        ) : (
          <Link to={paths.newTicket}>{t.notFound.home}</Link>
        )}
      </p>
    </Page>
  )
}
