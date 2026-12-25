import { useId, type InputHTMLAttributes, type ReactNode, type SelectHTMLAttributes, type TextareaHTMLAttributes } from 'react'
import { t } from '../i18n'

interface FieldProps {
  label: string
  hint?: string
  /** Why the value was refused. */
  error?: string
}

/** What a control needs so that its label, hint and error are read out with it. */
interface ControlProps {
  id: string
  'aria-describedby': string | undefined
  'aria-invalid': true | undefined
}

export function TextField({ label, hint, error, ...input }: FieldProps & InputHTMLAttributes<HTMLInputElement>) {
  const isLatin = input.type === 'email' || input.type === 'tel' || input.type === 'password' || input.type === 'url'
  return (
    <Field label={label} hint={hint} error={error} required={input.required}>
      {(control) => <input dir={isLatin ? 'ltr' : 'auto'} {...input} {...control} />}
    </Field>
  )
}

export function TextAreaField({ label, hint, error, ...area }: FieldProps & TextareaHTMLAttributes<HTMLTextAreaElement>) {
  return (
    <Field label={label} hint={hint} error={error} required={area.required}>
      {(control) => <textarea dir="auto" {...area} {...control} />}
    </Field>
  )
}

export function SelectField({ label, hint, error, ...select }: FieldProps & SelectHTMLAttributes<HTMLSelectElement>) {
  return (
    <Field label={label} hint={hint} error={error} required={select.required}>
      {(control) => <select {...select} {...control} />}
    </Field>
  )
}

function Field({
  label,
  hint,
  error,
  required,
  children,
}: FieldProps & { required?: boolean; children: (control: ControlProps) => ReactNode }) {
  const id = useId()
  const hintId = `${id}-hint`
  const errorId = `${id}-error`
  const describedBy = [hint && hintId, error && errorId].filter(Boolean).join(' ')

  return (
    <div className="field">
      <label htmlFor={id}>
        {label} {!required && <span className="field-optional">({t.common.optional})</span>}
      </label>
      {hint && (
        <p id={hintId} className="field-hint">
          {hint}
        </p>
      )}
      {children({ id, 'aria-describedby': describedBy || undefined, 'aria-invalid': error ? true : undefined })}
      {error && (
        <p id={errorId} className="field-error">
          {error}
        </p>
      )}
    </div>
  )
}
