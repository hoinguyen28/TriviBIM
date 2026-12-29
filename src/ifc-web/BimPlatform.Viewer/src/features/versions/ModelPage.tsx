import { useCallback } from 'react'
import { useParams } from 'react-router-dom'
import { useI18n } from '../../i18n'
import { useLoad } from '../../shared/hooks/useLoad'
import { usePageActions } from '../../shared/hooks/usePageActions'
import { usePolling } from '../../shared/hooks/usePolling'
import { Button } from '../../shared/ui/Button'
import { ConfirmDialog } from '../../shared/ui/ConfirmDialog'
import { LoadedPage } from '../../shared/ui/LoadedPage'
import { PageHeader } from '../../shared/ui/PageHeader'
import { modelsApi } from '../models/modelsApi'
import { canManage, canUpload } from '../projects/projectRole'
import { projectPath, projectsApi } from '../projects/projectsApi'
import { useSession } from '../session/SessionContext'
import { UploadForm } from './UploadForm'
import { useDownload } from './useDownload'
import { VersionCard } from './VersionCard'
import { versionsApi, type Version } from './versionsApi'
import { isUnderWay } from '../models/versionStatus'

type OpenDialog = { kind: 'upload' } | { kind: 'delete'; version: Version }

/** The versions of one model. */
export function ModelPage() {
  const { t } = useI18n()
  const { projectId = '', modelId = '' } = useParams()
  const { refresh } = useSession()
  const page = useLoad(useCallback(async (signal: AbortSignal) => {
    const [project, model, versions] = await Promise.all([
      projectsApi.get(projectId, signal), modelsApi.get(projectId, modelId, signal), versionsApi.list(projectId, modelId, signal),
    ])
    return { project, model, versions: versions.toSorted((a, b) => b.number - a.number) }
  }, [projectId, modelId]))
  usePolling(page, ({ versions }) => versions.some(({ status }) => isUnderWay(status)))
  const { dialog, notice, open, dismiss, inPage, inDialog } = usePageActions<OpenDialog>(page.reload, refresh)
  const download = useDownload(projectId, modelId, inPage.onRefused)
  const show = (next: OpenDialog) => {
    download.clear()
    open(next)
  }
  const startDownload = (version: Version) => {
    dismiss()
    download.start(version)
  }

  return (
    <LoadedPage title="modelTitle" page={page} notice={notice ?? download.alert}>
      {({ project, model, versions }) => (
        <>
          <PageHeader
            title={model.name}
            crumbs={[{ to: '/projects', text: t('projectsTitle') }, { to: projectPath(projectId), text: project.name }]}
          >
            {canUpload(project.role) && <Button look="primary" onClick={() => show({ kind: 'upload' })}>{t('uploadVersion')}</Button>}
          </PageHeader>
          {dialog?.kind === 'upload' && <UploadForm projectId={projectId} modelId={modelId} onStopped={page.reload} {...inDialog} />}
          {versions.length === 0 && <p className="empty">{t('noVersions')}</p>}
          <ul className="rows">
            {versions.map((version) => (
              <VersionCard
                key={version.id} projectId={projectId} modelId={modelId} version={version}
                canDelete={canManage(project.role)} isDownloading={download.busy}
                onDownload={() => startDownload(version)} onDelete={() => show({ kind: 'delete', version })}
              />
            ))}
          </ul>
          {dialog?.kind === 'delete' && (
            <ConfirmDialog
              action="delete"
              question={t('deleteVersionQuestion', { number: dialog.version.number, fileName: dialog.version.fileName })}
              send={() => versionsApi.delete(projectId, modelId, dialog.version.id)} {...inDialog}
            />
          )}
        </>
      )}
    </LoadedPage>
  )
}
