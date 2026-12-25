import { ApiError } from '../api/client'
import { he } from './he'

/** The interface text in the current language. Hebrew is the only one for now. */
export const t = he

const dateTime = new Intl.DateTimeFormat('he-IL', {
  dateStyle: 'short',
  timeStyle: 'short',
  timeZone: 'Asia/Jerusalem',
})

/** Shows a time from the API in Israel time, wherever the reader is. */
export function formatDateTime(value: string): string {
  return dateTime.format(new Date(value))
}

/** Explains an error in words that suit any page. */
export function errorMessage(error: unknown): string {
  if (!(error instanceof ApiError)) return t.errors.server

  switch (error.status) {
    case 0:
      return t.errors.network
    case 400:
      return t.errors.invalid
    case 401:
      return t.errors.loggedOut
    case 403:
      return t.errors.forbidden
    case 404:
      return t.errors.notFound
    case 409:
      return t.errors.conflict
    case 413:
      return t.errors.tooLarge
    case 429:
      return t.errors.tooMany(Math.ceil((error.retryAfterSeconds ?? 60) / 60))
    default:
      return t.errors.server
  }
}
