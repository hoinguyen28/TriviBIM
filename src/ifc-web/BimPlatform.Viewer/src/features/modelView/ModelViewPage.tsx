import { useCallback } from 'react'
import { useParams } from 'react-router-dom'
import { useI18n } from '../../i18n'
import { formatNumber } from '../../shared/format/format'
import { useLoad } from '../../shared/hooks/useLoad'
import { usePolling } from '../../shared/hooks/usePolling'
import { LoadedPage } from '../../shared/ui/LoadedPage'
import { PageHeader } from '../../shared/ui/PageHeader'
import { modelPath, modelsApi } from '../models/modelsApi'
import { projectPath, projectsApi } from '../projects/projectsApi'
import { StatusTag } from '../models/StatusTag'
import { VersionProblem } from '../versions/VersionProblem'
import { versionsApi } from '../versions/versionsApi'
import { isUnderWay } from '../models/versionStatus'
import { elementsApi } from './elementsApi'
import { ModelView } from './ModelView'

export function ModelViewPage() {
  const { lang, t } = useI18n()
  const { projectId = '', modelId = '', versionId = '' } = useParams()
  const page = useLoad(useCallback(async (signal: AbortSignal) => {
    const [project, model, version] = await Promise.all([
      projectsApi.get(projectId, signal), modelsApi.get(projectId, modelId, signal), versionsApi.get(projectId, modelId, versionId, signal),
    ])
    const content = version.status === 'Parsed' ? await elementsApi.summary({ projectId, modelId, versionId }, signal) : null
    return { project, model, version, content }
  }, [projectId, modelId, versionId]))
  usePolling(page, ({ version }) => isUnderWay(version.status))

  return (
    <LoadedPage title="viewTitle" page={page} wide>
      {({ project, model, version, content }) => (
        <>
          <PageHeader
            title={model.name}
            crumbs={[
              { to: '/projects', text: t('projectsTitle') },
              { to: projectPath(projectId), text: project.name },
              { to: modelPath(projectId, modelId), text: model.name },
            ]}
            note={(
              <p className="facts">
                <span>{t('versionNumber', { number: version.number })}</span>
                {content && <span>{t('elementCount', { count: formatNumber(content.elementCount, lang) })}</span>}
              </p>
            )}
          />
          {content
            ? <ModelView projectId={projectId} modelId={modelId} versionId={versionId} />
            : (
              <div className="panel">
                <p><StatusTag status={version.status} /></p>
                {version.status === 'Failed'
                  ? <VersionProblem message={version.parseErrorMessage} />
                  : <p>{t(version.status === 'Uploaded' ? 'waitingText' : 'readingText')}</p>}
              </div>
            )}
        </>
      )}
    </LoadedPage>
  )
}
