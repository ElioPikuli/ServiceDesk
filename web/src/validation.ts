import { t } from './i18n'

// The API checks everything again. These checks only explain a mistake sooner and in Hebrew.

/** The same limits as TicketLimits in the API. */
export const limits = {
  customerName: 100,
  phone: 30,
  email: 254,
  subject: 200,
  description: 5000,
  messageBody: 5000,
  userName: 100,
}

/** The same limits as PasswordRules in the API. */
const password = { min: 12, max: 128 }

/** Returns what is wrong with a text, or undefined if it is fine. */
export function checkText(value: string, limit: number): string | undefined {
  const length = value.trim().length
  if (length === 0) return t.fieldErrors.required
  if (length > limit) return t.fieldErrors.tooLong(limit, length)
}

export function checkPhone(value: string): string | undefined {
  return (
    checkText(value, limits.phone) ??
    (/^\+?[0-9(][0-9 ()-]{6,}[0-9]$/.test(cleanContact(value)) ? undefined : t.fieldErrors.phone)
  )
}

export function checkEmail(value: string): string | undefined {
  return (
    checkText(value, limits.email) ??
    (/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(cleanContact(value)) ? undefined : t.fieldErrors.email)
  )
}

export function checkNewPassword(value: string): string | undefined {
  if (!value) return t.fieldErrors.required
  if (value.length < password.min) return t.fieldErrors.passwordTooShort(password.min)
  if (value.length > password.max) return t.fieldErrors.tooLong(password.max, value.length)
}

/**
 * Tidies a phone number or email that was pasted. Phones often add invisible direction marks
 * to copied numbers, and Hebrew keyboards type a different dash.
 */
export function cleanContact(value: string): string {
  return value
    .replace(/[\u200e\u200f\u202a-\u202e\u2066-\u2069]/g, '')
    .replace(/[\u05be\u2010-\u2015]/g, '-')
    .trim()
}
