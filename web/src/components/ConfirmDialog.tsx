import { useEffect, useRef, type ReactNode } from 'react'
import { t } from '../i18n'
import { Button } from './Button'

interface Props {
  title: string
  /** What will happen, so the user can decide. */
  children: ReactNode
  confirm: string
  danger?: boolean
  busy?: boolean
  onConfirm: () => void
  onCancel: () => void
}

/** Asks before something that cannot be undone. Shown for as long as it is rendered. */
export function ConfirmDialog({ title, children, confirm, danger = false, busy, onConfirm, onCancel }: Props) {
  const dialog = useRef<HTMLDialogElement>(null)

  // The browser's own dialog keeps the keyboard inside it and closes on Escape.
  useEffect(() => {
    const element = dialog.current
    element?.showModal()
    return () => element?.close()
  }, [])

  return (
    <dialog
      ref={dialog}
      className="dialog"
      aria-label={title}
      onCancel={(event) => {
        event.preventDefault()
        if (!busy) onCancel()
      }}
    >
      <h2>{title}</h2>
      {children}
      <div className="button-row">
        <Button variant="secondary" disabled={busy} onClick={onCancel}>
          {t.common.cancel}
        </Button>
        <Button variant={danger ? 'danger' : 'primary'} busy={busy} onClick={onConfirm}>
          {confirm}
        </Button>
      </div>
    </dialog>
  )
}
