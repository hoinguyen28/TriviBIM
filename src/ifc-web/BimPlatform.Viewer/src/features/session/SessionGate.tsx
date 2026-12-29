import { useI18n } from '../../i18n'
import { Alert } from '../../shared/ui/Alert'
import { Button } from '../../shared/ui/Button'
import { LanguageButton } from '../../shared/ui/LanguageButton'
import { Loading } from '../../shared/ui/Loading'
import { PageHeader } from '../../shared/ui/PageHeader'
import { useSession } from './SessionContext'

/** Shown until it is known whether there is a session. */
export function SessionGate({ unreachable }: { unreachable: boolean }) {
  const { t } = useI18n()
  const { check } = useSession()
  return (
    <main className="page narrow">
      <PageHeader title={t('sessionCheckTitle')}><LanguageButton /></PageHeader>
      {unreachable ? <Alert text="sessionUnknown"><Button onClick={check}>{t('tryAgain')}</Button></Alert> : <Loading />}
    </main>
  )
}
