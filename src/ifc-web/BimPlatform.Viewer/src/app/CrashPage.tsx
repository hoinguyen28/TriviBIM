import { useI18n } from '../i18n'

export function CrashPage() {
  const { t } = useI18n()
  return (
    <main className="page">
      <h1>{t('crashTitle')}</h1>
      <p role="alert">{t('crashText')}</p>
    </main>
  )
}
