import { createContext, useContext } from 'react'
import type { Location } from 'react-router-dom'
import type { Profile } from './sessionApi'

export type SessionState =
  | { status: 'checking' | 'unreachable' }
  | { status: 'signedIn'; profile: Profile }
  /** `leftAt`: the account has left on purpose there, so that page is not offered to the next one. */
  | { status: 'signedOut'; leftAt: Location | null }

export type Session = {
  state: SessionState
  check: () => void
  /** Asks the server for the present rights of the account without hiding the page. */
  refresh: () => void
  signIn: (username: string, password: string) => Promise<void>
  signOut: () => Promise<void>
}

export const SessionContext = createContext<Session | null>(null)

export function useSession(): Session {
  return useContext(SessionContext)!
}

/** For pages behind the session check, where there is always an account. */
export function useProfile(): Profile {
  const { state } = useSession()
  if (state.status !== 'signedIn') throw new Error('Used outside of the session check')
  return state.profile
}
