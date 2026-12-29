import { Fragment } from 'react'
import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { SessionGate } from './SessionGate'
import { TopBar } from './TopBar'
import { useSession } from './SessionContext'

export function RequireSession() {
  const { state } = useSession()
  const location = useLocation()
  const { pathname, search } = location
  if (state.status === 'signedOut') {
    return <Navigate to="/login" replace state={state.leftAt === location ? null : { from: pathname + search }} />
  }
  if (state.status !== 'signedIn') return <SessionGate unreachable={state.status === 'unreachable'} />
  return (
    // The key drops everything that was loaded for another account.
    <div key={state.profile.userId} className="app">
      <TopBar />
      {/* And this one what belongs to another address, such as an open dialog. */}
      <Fragment key={pathname}><Outlet /></Fragment>
    </div>
  )
}
