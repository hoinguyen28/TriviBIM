import { useI18n } from '../i18n'
import { usePart } from '../shared/hooks/usePart'
import { LanguageButton } from '../shared/ui/LanguageButton'
import { LoadError } from '../shared/ui/LoadError'
import { Loading } from '../shared/ui/Loading'
import { PageHeader } from '../shared/ui/PageHeader'

const loadPage = () => import('../pages/LocalViewerPage')

/** Loads the page together with the large 3D engine only when it is asked for. */
export function LocalViewer() {
  const { t } = useI18n()
  const { data: page, error, loading, reload } = usePart(loadPage)
  if (page) return <page.default />
  return (
    <main className="page">
      <PageHeader title={t('title')}><LanguageButton /></PageHeader>
      {error && !loading ? <LoadError error={error} onRetry={reload} /> : <Loading />}
    </main>
  )
}
