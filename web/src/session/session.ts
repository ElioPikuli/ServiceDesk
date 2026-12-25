import { createContext, useContext } from 'react'
import type { StaffSession } from '../api/types'

export interface SessionContextValue {
  /** The logged-in user, or null when nobody is logged in. */
  session: StaffSession | null
  /** True after the user chose to log out, so the next user doesn't land on their last page. */
  choseToLeave: boolean
  logIn: (email: string, password: string) => Promise<void>
  logOut: () => Promise<void>
  /** Shows a change to the logged-in user, such as a new name or password. */
  update: (session: StaffSession) => void
}

export const SessionContext = createContext<SessionContextValue | null>(null)

export function useSession(): SessionContextValue {
  const value = useContext(SessionContext)
  if (!value) throw new Error('useSession works only inside SessionProvider.')
  return value
}
