import { Alert } from '../components/Feedback'
import { Page } from '../components/Page'
import { t } from '../i18n'

/** Holds the place of a page that is not built yet. */
export function PlaceholderPage({ title }: { title: string }) {
  return (
    <Page title={title}>
      <Alert kind="info">{t.common.underConstruction}</Alert>
    </Page>
  )
}
