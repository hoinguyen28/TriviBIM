import { useState } from 'react'
import { Link, Navigate, useLocation } from 'react-router-dom'
import { useI18n } from '../../i18n'
import { useSubmit } from '../../shared/hooks/useSubmit'
import { Alert } from '../../shared/ui/Alert'
import { Button } from '../../shared/ui/Button'
import { LanguageButton } from '../../shared/ui/LanguageButton'
import { PageHeader } from '../../shared/ui/PageHeader'
import { TextField } from '../../shared/ui/TextField'
import { returnAddress } from './returnAddress'
import { SessionGate } from './SessionGate'
import { useSession } from './SessionContext'

export function LoginPage() {
  const { t } = useI18n()
  const location = useLocation()
  const { state, signIn } = useSession()
  const [username, setUsername] = useState('')
  const [password, setPassword] = useState('')
  const form = useSubmit({
    validate: () => ({ username: !username.trim() && 'userNameMissing', password: !password && 'passwordMissing' }),
    send: () => signIn(username.trim(), password),
    texts: { status: { 401: 'signInRefused', 422: 'signInRefused' } },
  })

  if (state.status === 'signedIn') return <Navigate to={returnAddress(location.state)} replace />
  if (state.status !== 'signedOut') return <SessionGate unreachable={state.status === 'unreachable'} />
  return (
    <main className="page narrow">
      <PageHeader title={t('signInTitle')}><LanguageButton /></PageHeader>
      <form noValidate onSubmit={(event) => void form.submit(event)} className="panel">
        <TextField label="userName" autoComplete="username" value={username} onChange={setUsername} error={form.fields.username} />
        <TextField label="password" type="password" autoComplete="current-password" value={password} onChange={setPassword} error={form.fields.password} />
        <Alert text={form.alert} />
        <Button type="submit" look="primary" inactive={form.busy}>{t('signIn')}</Button>
      </form>
      <p><Link to="/local-viewer">{t('openLocalFile')}</Link></p>
    </main>
  )
}
