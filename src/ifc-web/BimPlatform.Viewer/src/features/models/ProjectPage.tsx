import { useCallback } from 'react'
import { Link, useParams } from 'react-router-dom'
import { useI18n } from '../../i18n'
import { useLoad } from '../../shared/hooks/useLoad'
import { usePageActions } from '../../shared/hooks/usePageActions'
import { usePolling } from '../../shared/hooks/usePolling'
import { Button } from '../../shared/ui/Button'
import { ConfirmDialog } from '../../shared/ui/ConfirmDialog'
import { LoadedPage } from '../../shared/ui/LoadedPage'
import { PageHeader } from '../../shared/ui/PageHeader'
import { canManage, canUpload } from '../projects/projectRole'
import { projectPath, projectsApi } from '../projects/projectsApi'
import { useSession } from '../session/SessionContext'
import { isUnderWay } from './versionStatus'
import { ModelCard } from './ModelCard'
import { ModelForm } from './ModelForm'
import { modelsApi, type Model } from './modelsApi'

type OpenDialog = { kind: 'create' } | { kind: 'rename' | 'delete'; model: Model }

/** The models of one project. */
export function ProjectPage() {
  const { t } = useI18n()
  const { projectId = '' } = useParams()
  const { refresh } = useSession()
  const page = useLoad(useCallback(async (signal: AbortSignal) => {
    const [project, models] = await Promise.all([projectsApi.get(projectId, signal), modelsApi.list(projectId, signal)])
    return { project, models }
  }, [projectId]))
  usePolling(page, ({ models }) => models.some(({ latestVersion }) => latestVersion !== null && isUnderWay(latestVersion.status)))
  const { dialog, notice, open, inDialog } = usePageActions<OpenDialog>(page.reload, refresh)

  return (
    <LoadedPage title="projectTitle" page={page} notice={notice}>
      {({ project, models }) => (
        <>
          <PageHeader
            title={project.name} crumbs={[{ to: '/projects', text: t('projectsTitle') }]}
            note={project.description && <p className="user-text">{project.description}</p>}
          >
            <Link className="button" to={`${projectPath(projectId)}/members`}>{t('membersTitle')}</Link>
            {canUpload(project.role) && <Button look="primary" onClick={() => open({ kind: 'create' })}>{t('newModel')}</Button>}
          </PageHeader>
          {dialog?.kind === 'create' && (
            <ModelForm title="newModel" submitText="create" send={(name) => modelsApi.create(projectId, name)} {...inDialog} />
          )}
          {models.length === 0 && <p className="empty">{t('noModels')}</p>}
          <ul className="rows">
            {models.map((model) => (
              <ModelCard
                key={model.id} projectId={projectId} model={model} canManage={canManage(project.role)}
                onRename={() => open({ kind: 'rename', model })} onDelete={() => open({ kind: 'delete', model })}
              />
            ))}
          </ul>
          {dialog?.kind === 'rename' && (
            <ModelForm
              title="renameModel" submitText="save" initial={dialog.model.name}
              send={(name) => modelsApi.rename(projectId, dialog.model.id, name)} {...inDialog}
            />
          )}
          {dialog?.kind === 'delete' && (
            <ConfirmDialog
              action="delete" question={t('deleteModelQuestion', { name: dialog.model.name })}
              send={() => modelsApi.delete(projectId, dialog.model.id)} {...inDialog}
            />
          )}
        </>
      )}
    </LoadedPage>
  )
}
