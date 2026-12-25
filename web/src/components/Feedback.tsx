import type { ReactNode } from 'react'
import { ApiError } from '../api/client'
import { errorMessage, t } from '../i18n'
import { Button } from './Button'

export function Alert({ kind, children }: { kind: 'error' | 'success' | 'info'; children: ReactNode }) {
  return (
    <div className={`alert alert-${kind}`} role={kind === 'error' ? 'alert' : 'status'}>
      {children}
    </div>
  )
}

interface ErrorAlertProps {
  /** Nothing is shown for null. */
  error: unknown
  /** Better words for some HTTP statuses, where the page knows what they mean. */
  texts?: Partial<Record<number, string>>
  onRetry?: () => void
}

/** Explains an error in Hebrew and, when it makes sense, offers to try again. */
export function ErrorAlert({ error, texts, onRetry }: ErrorAlertProps) {
  if (error === null) return null
  const special = error instanceof ApiError ? texts?.[error.status] : undefined

  return (
    <Alert kind="error">
      <p>{special ?? errorMessage(error)}</p>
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
