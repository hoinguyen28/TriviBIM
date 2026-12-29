import { HashRouter } from 'react-router-dom'
import { SessionProvider } from '../features/session/SessionProvider'
import { isStatic } from '../mode'
import { ErrorBoundary } from '../shared/ui/ErrorBoundary'
import { CrashPage } from './CrashPage'
import { AppRoutes } from './AppRoutes'
import { LocalRoutes } from './LocalRoutes'

export function App() {
  return (
    <ErrorBoundary fallback={<CrashPage />}>
      <HashRouter>
        {isStatic ? <LocalRoutes /> : <SessionProvider><AppRoutes /></SessionProvider>}
      </HashRouter>
    </ErrorBoundary>
  )
}
