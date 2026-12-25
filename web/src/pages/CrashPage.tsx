import { Button } from '../components/Button'
import { t } from '../i18n'

/** Shown when a page fails because of a bug. Uses as little as possible, so it cannot fail too. */
export function CrashPage() {
  return (
    <main className="main">
      <h1>{t.crash.title}</h1>
      <p>{t.crash.text}</p>
      <div className="button-row">
        <Button onClick={() => window.location.reload()}>{t.crash.reload}</Button>
      </div>
    </main>
  )
}
