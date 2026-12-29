import { useState } from 'react'
import { useI18n } from '../../i18n'
import { usePart } from '../../shared/hooks/usePart'
import { Alert } from '../../shared/ui/Alert'
import { ErrorBoundary } from '../../shared/ui/ErrorBoundary'
import { LoadError } from '../../shared/ui/LoadError'
import { Loading } from '../../shared/ui/Loading'
import { ElementList } from './ElementList'
import { ElementProperties } from './ElementProperties'
import type { VersionRef } from './elementsApi'
import type { Selection } from './selection'

const loadViewer = () => import('./ViewerPane')

export function ModelView(address: VersionRef) {
  const { t } = useI18n()
  const [version] = useState(address)
  const [selection, setSelection] = useState<Selection | null>(null)
  const viewer = usePart(loadViewer)
  return (
    <div className="view">
      <ElementList version={version} selection={selection} onSelect={setSelection} />
      <section className="view-3d" aria-label={t('view3d')}>
        <ErrorBoundary fallback={<div className="view-message"><Alert text="fileNotShown" /></div>}>
          {viewer.data
            ? <viewer.data.default version={version} selection={selection} onSelect={setSelection} />
            : (
              <div className="view-message">
                {viewer.error && !viewer.loading ? <LoadError error={viewer.error} onRetry={viewer.reload} /> : <Loading />}
              </div>
            )}
        </ErrorBoundary>
      </section>
      <section className="view-properties" aria-labelledby="properties">
        <h2 id="properties">{t('elementProperties')}</h2>
        {selection ? <ElementProperties version={version} selection={selection} /> : <p className="empty">{t('pickElement')}</p>}
      </section>
    </div>
  )
}
