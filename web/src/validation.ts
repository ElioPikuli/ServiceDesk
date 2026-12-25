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

// The same patterns as ContactFormats in the API.
const phonePattern = /^[ (]*0(?:[ ()-]*[0-9]){9} *$/
const emailPattern =
  /^[A-Za-z0-9!#$%&'*+/=?^_`{|}~-]+(?:\.[A-Za-z0-9!#$%&'*+/=?^_`{|}~-]+)*@(?:[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?\.)+[A-Za-z][A-Za-z0-9-]{0,61}[A-Za-z0-9]$/

/** An Israeli number: exactly 10 digits, starting with 0. */
export function checkPhone(value: string): string | undefined {
  return checkText(value, limits.phone) ?? (phonePattern.test(cleanPhone(value)) ? undefined : t.fieldErrors.phone)
}

export function checkEmail(value: string): string | undefined {
  return checkText(value, limits.email) ?? (emailPattern.test(cleanContact(value)) ? undefined : t.fieldErrors.email)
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

/** Also writes an Israeli number with a country code the local way: +972 50… becomes 050… */
export function cleanPhone(value: string): string {
  return cleanContact(value).replace(/^(?:\+|00)972[ -]*(?:\(0\)|0)?[ -]*/, '0')
}
