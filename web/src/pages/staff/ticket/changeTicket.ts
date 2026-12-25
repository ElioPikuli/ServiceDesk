import { ApiError } from '../../../api/client'
import type { TicketDetails } from '../../../api/types'

/** What the parts of the page need to change the ticket. */
export interface TicketPart {
  ticket: TicketDetails
  /** Shows the ticket that a successful change returned. */
  onChanged: (ticket: TicketDetails) => void
  /** Loads the ticket again. */
  reload: () => Promise<void>
}

/**
 * Runs a change. If the ticket has changed in the meantime, loads it again before reporting the
 * error, so the user sees what is new and can decide whether to repeat the change.
 */
export async function changeTicket<T>(change: () => Promise<T>, reload: () => Promise<void>): Promise<T> {
  try {
    return await change()
  } catch (error) {
    if (error instanceof ApiError && error.status === 409) await reload()
    throw error
  }
}
