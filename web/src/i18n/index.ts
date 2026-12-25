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

/** Shows how long ago something happened, such as "לפני 3 ימים". */
export function formatAgo(value: string): string {
  const minutes = Math.max(1, Math.floor((Date.now() - new Date(value).getTime()) / 60_000))
  if (minutes < 60) return t.ago.minutes(minutes)
  if (minutes < 24 * 60) return t.ago.hours(Math.floor(minutes / 60))
  return t.ago.days(Math.floor(minutes / (24 * 60)))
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
