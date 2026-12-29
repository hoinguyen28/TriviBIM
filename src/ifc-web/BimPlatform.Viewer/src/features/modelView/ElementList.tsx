import { useCallback, useState } from 'react'
import { useI18n } from '../../i18n'
import { formatNumber } from '../../shared/format/format'
import { useDebounced } from '../../shared/hooks/useDebounced'
import { useLoad } from '../../shared/hooks/useLoad'
import { Alert } from '../../shared/ui/Alert'
import { Button } from '../../shared/ui/Button'
import { LoadError } from '../../shared/ui/LoadError'
import { Loading } from '../../shared/ui/Loading'
import { ElementFilters } from './ElementFilters'
import { elementsApi, type ElementQuery, type VersionRef } from './elementsApi'
import { ElementTable } from './ElementTable'
import type { Selection } from './selection'

const EVERYTHING: ElementQuery = { search: '', type: '', storey: '', tag: '', page: 1 }

type Props = { version: VersionRef; selection: Selection | null; onSelect: (selection: Selection) => void }

export function ElementList({ version, selection, onSelect }: Props) {
  const { lang, t } = useI18n()
  const [query, setQuery] = useState(EVERYTHING)
  const settled = useDebounced(query)
  const { data, error, loading, reload } = useLoad(
    useCallback((signal: AbortSignal) => elementsApi.find(version, settled, signal), [version, settled]),
    { keepData: true },
  )
  const waiting = loading || settled !== query

  return (
    <section className="view-list" aria-labelledby="elements">
      <h2 id="elements">{t('elements')}</h2>
      <ElementFilters query={query} onChange={(change) => setQuery((last) => ({ ...last, ...change, page: 1 }))} />
      {error && !waiting && (error.status === 422 ? <Alert text="filterRefused" /> : <LoadError error={error} onRetry={reload} />)}
      {waiting && <Loading />}
      {data && (
        <>
          {!waiting && <p className="found">{t('found')} <strong>{formatNumber(data.totalCount, lang)}</strong></p>}
          <div className="scroll" aria-busy={waiting}>
            {data.totalCount > 0
              ? (
                <ElementTable
                  items={data.items} selectedId={selection?.globalId}
                  onSelect={({ id, globalId }) => onSelect({ elementId: id, globalId })}
                />
              )
              : !waiting && <p className="empty">{t('noElements')}</p>}
          </div>
          {data.totalPages > 1 && (
            <div className="pages">
              <Button inactive={waiting || data.pageNumber <= 1} onClick={() => setQuery((last) => ({ ...last, page: data.pageNumber - 1 }))}>{t('previous')}</Button>
              <span>{t('pageOf', { page: data.pageNumber, total: data.totalPages })}</span>
              <Button inactive={waiting || data.pageNumber >= data.totalPages} onClick={() => setQuery((last) => ({ ...last, page: data.pageNumber + 1 }))}>{t('next')}</Button>
            </div>
          )}
        </>
      )}
    </section>
  )
}
