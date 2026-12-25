import { useState } from 'react'

interface Draft {
  body: string
  isInternal: boolean
}

const empty: Draft = { body: '', isInternal: false }

// Kept in memory only. It survives going back to the list or logging in again, not closing the tab.
const drafts = new Map<string, Draft>()

/** What an agent has typed on a ticket and not sent yet. Each user has their own. */
export function useDraft(userId: string, ticketId: string) {
  const key = `${userId}/${ticketId}`
  const [draft, setDraft] = useState(drafts.get(key) ?? empty)

  function change(next: Draft) {
    if (next.body) drafts.set(key, next)
    else drafts.delete(key)
    setDraft(next)
  }

  return [draft, change] as const
}
