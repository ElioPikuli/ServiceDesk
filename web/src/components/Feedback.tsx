import type { ReactNode } from 'react'
import { errorMessage, t } from '../i18n'
import { Button } from './Button'

export function Alert({ kind, children }: { kind: 'error' | 'success' | 'info'; children: ReactNode }) {
  return (
    <div className={`alert alert-${kind}`} role={kind === 'error' ? 'alert' : 'status'}>
      {children}
    </div>
  )
}

/** Explains an error in Hebrew and, when it makes sense, offers to try again. */
export function ErrorAlert({ error, onRetry }: { error: unknown; onRetry?: () => void }) {
  return (
    <Alert kind="error">
      <p>{errorMessage(error)}</p>
      {onRetry && (
        <Button variant="secondary" onClick={onRetry}>
          {t.common.tryAgain}
        </Button>
      )}
    </Alert>
  )
}

export function Loading() {
  return (
    <p className="loading" role="status">
      {t.common.loading}
    </p>
  )
}
