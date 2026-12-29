import { useCallback } from 'react'
import PropertiesPanel from '../../components/PropertiesPanel'
import { useI18n } from '../../i18n'
import { useLoad } from '../../shared/hooks/useLoad'
import { LoadError } from '../../shared/ui/LoadError'
import { Loading } from '../../shared/ui/Loading'
import { elementsApi, type ElementDetail, type VersionRef } from './elementsApi'
import type { Selection } from './selection'

export function ElementProperties({ version, selection }: { version: VersionRef; selection: Selection }) {
  const { t } = useI18n()
  const { data, error, loading, reload } = useLoad(useCallback(async (signal: AbortSignal) => {
    const elementId = selection.elementId ?? (await elementsApi.byGlobalId(version, selection.globalId, signal))?.id
    return elementId ? elementsApi.detail(version.projectId, elementId, signal) : null
  }, [version, selection]))

  if (loading) return <Loading />
  if (error) return <LoadError error={error} onRetry={reload} />
  if (!data) return <p className="empty">{t('elementUnknown')}</p>
  return <PropertiesPanel element={{ ...data, name: data.name || data.longName || data.globalId, propertySets: [general(data), ...data.propertySets] }} />

  function general({ globalId, tag, longName, description }: ElementDetail) {
    const properties = [
      { name: 'GlobalId', value: globalId },
      { name: t('filterTag'), value: tag },
      { name: t('elementLongName'), value: longName },
      { name: t('elementDescription'), value: description },
    ]
    return { setName: t('elementGeneral'), properties: properties.filter(({ value }) => value) }
  }
}
