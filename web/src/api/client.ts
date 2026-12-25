const timeoutMs = 20_000

let csrfToken: string | null = null

/** Remembers the token of the logged-in user, which every change must carry. */
export function setCsrfToken(token: string | null) {
  csrfToken = token
}

let onLoggedOut: () => void = () => {}

/** Sets what happens when the server says that nobody is logged in, such as after 12 hours. */
export function setLoggedOutHandler(handler: () => void) {
  onLoggedOut = handler
}

/** Any answer that is not a success, including no answer at all. */
export class ApiError extends Error {
  /** The HTTP status, or 0 if the server could not be reached. */
  readonly status: number
  /** The names of the fields the server refused. */
  readonly fields: string[]
  /** How long to wait before trying again, if the server said so. */
  readonly retryAfterSeconds: number | null

  constructor(status: number, fields: string[] = [], retryAfterSeconds: number | null = null) {
    // Deliberately without the address, which can contain a customer's private token.
    super(`API error ${status}`)
    this.name = 'ApiError'
    this.status = status
    this.fields = fields
    this.retryAfterSeconds = retryAfterSeconds
  }
}

export const api = {
  get: <T>(path: string, signal?: AbortSignal) => send<T>('GET', path, undefined, signal),
  post: <T>(path: string, body?: unknown) => send<T>('POST', path, body),
  patch: <T>(path: string, body: unknown) => send<T>('PATCH', path, body),
  delete: (path: string) => send<void>('DELETE', path),
}

async function send<T>(method: string, path: string, body?: unknown, signal?: AbortSignal): Promise<T> {
  const headers: Record<string, string> = {}
  if (body !== undefined) headers['Content-Type'] = 'application/json'
  if (method !== 'GET' && csrfToken) headers['X-CSRF-Token'] = csrfToken

  const timeout = AbortSignal.timeout(timeoutMs)
  let response: Response
  let text: string
  try {
    response = await fetch(path, {
      method,
      headers,
      body: body === undefined ? undefined : JSON.stringify(body),
      signal: signal ? AbortSignal.any([signal, timeout]) : timeout,
    })
    text = await response.text()
  } catch (error) {
    // The page no longer needs the answer, so this is not an error to show.
    if (signal?.aborted) throw error
    throw new ApiError(0)
  }

  if (!response.ok) {
    if (response.status === 401) onLoggedOut()
    const retryAfter = Number(response.headers.get('Retry-After'))
    throw new ApiError(response.status, refusedFields(text), retryAfter > 0 ? retryAfter : null)
  }
  return (text ? JSON.parse(text) : undefined) as T
}

function refusedFields(text: string): string[] {
  try {
    return Object.keys(JSON.parse(text).errors ?? {})
  } catch {
    // Not every error comes from our API. A proxy may answer with plain text.
    return []
  }
}
