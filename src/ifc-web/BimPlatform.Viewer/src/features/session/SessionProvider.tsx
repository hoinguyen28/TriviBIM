import { useCallback, useEffect, useMemo, useRef, useState, type ReactNode } from 'react'
import { useLocation, type Location } from 'react-router-dom'
import { ApiError } from '../../shared/api/ApiError'
import { onSessionEnd, sessionStarted } from '../../shared/api/sessionEnd'
import { sessionApi } from './sessionApi'
import { SessionContext, type Session, type SessionState } from './SessionContext'

const ENDED: SessionState = { status: 'signedOut', leftAt: null }

export function SessionProvider({ children }: { children: ReactNode }) {
  const [state, setState] = useState<SessionState>({ status: 'checking' })
  // Signing in or out makes answers to earlier questions worthless.
  const latest = useRef(0)
  const location = useLocation()
  const place = useRef<Location | null>(null)

  const ask = useCallback(async () => {
    const question = ++latest.current
    let next: SessionState
    try {
      next = { status: 'signedIn', profile: await sessionApi.me() }
    } catch (error) {
      next = error instanceof ApiError && error.status === 401 ? ENDED : { status: 'unreachable' }
    }
    if (question !== latest.current) return
    setState((last) => (next.status === 'unreachable' && last.status !== 'checking' ? last : next))
  }, [])

  // All windows of a browser share one session, so another window may have changed it since the last page.
  useEffect(() => {
    place.current = location
    void ask()
  }, [location, ask])

  useEffect(() => onSessionEnd((isCurrent) => {
    if (!isCurrent) {
      void ask()
      return
    }
    latest.current++
    setState((last) => (last.status === 'signedOut' ? last : ENDED))
  }), [ask])

  useEffect(() => {
    const onShow = () => { if (document.visibilityState === 'visible') void ask() }
    document.addEventListener('visibilitychange', onShow)
    window.addEventListener('focus', onShow)
    return () => {
      document.removeEventListener('visibilitychange', onShow)
      window.removeEventListener('focus', onShow)
    }
  }, [ask])

  const session = useMemo<Session>(() => ({
    state,
    check: () => {
      setState({ status: 'checking' })
      void ask()
    },
    refresh: () => void ask(),
    signIn: async (username, password) => {
      const profile = await sessionApi.signIn(username, password)
      latest.current++
      sessionStarted()
      setState({ status: 'signedIn', profile })
    },
    signOut: async () => {
      try {
        await sessionApi.signOut()
      } catch (error) {
        if (!(error instanceof ApiError && error.status === 401)) throw error
      }
      latest.current++
      setState({ status: 'signedOut', leftAt: place.current })
    },
  }), [state, ask])

  return <SessionContext value={session}>{children}</SessionContext>
}
