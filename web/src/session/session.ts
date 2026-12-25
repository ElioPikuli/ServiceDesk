import { createContext, useContext } from 'react'
import type { StaffSession } from '../api/types'

export interface SessionContextValue {
  /** The logged-in user, or null when nobody is logged in. */
  session: StaffSession | null
  logOut: () => Promise<void>
}

export const SessionContext = createContext<SessionContextValue | null>(null)

export function useSession(): SessionContextValue {
  const value = useContext(SessionContext)
  if (!value) throw new Error('useSession works only inside SessionProvider.')
  return value
}
