import { useEffect } from 'react'
import { useI18n } from '../../i18n'

export function usePageTitle(title: string) {
  const { t } = useI18n()
  useEffect(() => { document.title = `${title} – ${t('appName')}` }, [title, t])
}
