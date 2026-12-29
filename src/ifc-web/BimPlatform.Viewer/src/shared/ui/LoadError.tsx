import { useI18n } from '../../i18n'
import type { ApiError } from '../api/ApiError'
import { Alert } from './Alert'
import { Button } from './Button'

export function LoadError({ error, onRetry }: { error: ApiError; onRetry: () => void }) {
  const { t } = useI18n()
  return (
    <Alert text={error.status === 0 ? 'loadFailedOffline' : 'loadFailed'}>
      <Button onClick={onRetry}>{t('tryAgain')}</Button>
    </Alert>
  )
}
