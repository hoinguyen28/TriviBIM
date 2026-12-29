import { Link } from 'react-router-dom'
import { useI18n } from '../../i18n'
import { PageHeader } from './PageHeader'

export function NotFoundPage() {
  const { t } = useI18n()
  return (
    <main className="page">
      <PageHeader title={t('notFoundTitle')} />
      <p>{t('notFoundText')}</p>
      <p><Link to="/projects">{t('toProjects')}</Link></p>
    </main>
  )
}
