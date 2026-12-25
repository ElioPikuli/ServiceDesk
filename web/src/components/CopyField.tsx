import { useState } from 'react'
import { t } from '../i18n'
import { Button } from './Button'
import { Alert } from './Feedback'
import { TextField } from './Field'

/** A value to copy, such as a private link. It can also be selected by hand. */
export function CopyField({
  label,
  value,
  copy,
  copied,
  children,
}: {
  label: string
  value: string
  copy: string
  copied: string
  /** More buttons for the same row. */
  children?: React.ReactNode
}) {
  const [result, setResult] = useState<'none' | 'done' | 'failed'>('none')

  async function handleCopy() {
    try {
      await navigator.clipboard.writeText(value)
      setResult('done')
    } catch {
      setResult('failed')
    }
  }

  return (
    <>
      <TextField label={label} dir="ltr" value={value} readOnly required onFocus={(event) => event.target.select()} />
      <div className="button-row">
        <Button onClick={() => void handleCopy()}>{copy}</Button>
        {children}
      </div>
      {result === 'done' && <Alert kind="success">{copied}</Alert>}
      {result === 'failed' && <Alert kind="error">{t.common.copyFailed}</Alert>}
    </>
  )
}
