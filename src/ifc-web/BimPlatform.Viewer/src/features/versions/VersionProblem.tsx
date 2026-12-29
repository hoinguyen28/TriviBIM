import { useI18n } from '../../i18n'

/** Why a version cannot be opened, as the server described it. */
export function VersionProblem({ message }: { message: string | null }) {
  const { t } = useI18n()
  return (
    <div className="problem">
      <p>{t('readingFailed')}</p>
      {message && <p className="user-text">{message}</p>}
    </div>
  )
}
