import { useI18n } from '../../i18n'
import { useLoad } from '../../shared/hooks/useLoad'
import { usePageActions } from '../../shared/hooks/usePageActions'
import { Button } from '../../shared/ui/Button'
import { ConfirmDialog } from '../../shared/ui/ConfirmDialog'
import { LoadedPage } from '../../shared/ui/LoadedPage'
import { PageHeader } from '../../shared/ui/PageHeader'
import { useProfile, useSession } from '../session/SessionContext'
import { ProjectCard } from './ProjectCard'
import { ProjectForm } from './ProjectForm'
import { projectsApi, type Project } from './projectsApi'

type OpenDialog = { kind: 'create' } | { kind: 'edit' | 'delete'; project: Project }

export function ProjectsPage() {
  const { t } = useI18n()
  const { isAdmin } = useProfile()
  const { refresh } = useSession()
  const page = useLoad(projectsApi.list)
  const { dialog, notice, open, inDialog } = usePageActions<OpenDialog>(page.reload, refresh)

  return (
    <LoadedPage title="projectsTitle" page={page} notice={notice}>
      {(projects) => (
        <>
          <PageHeader title={t('projectsTitle')}>
            {isAdmin && <Button look="primary" onClick={() => open({ kind: 'create' })}>{t('newProject')}</Button>}
          </PageHeader>
          {dialog?.kind === 'create' && (
            <ProjectForm title="newProject" submitText="create" send={projectsApi.create} {...inDialog} />
          )}
          {projects.length === 0 && <p className="empty">{t(isAdmin ? 'noProjectsAdmin' : 'noProjectsMember')}</p>}
          <ul className="rows">
            {projects.map((project) => (
              <ProjectCard
                key={project.id} project={project}
                onEdit={() => open({ kind: 'edit', project })} onDelete={() => open({ kind: 'delete', project })}
              />
            ))}
          </ul>
          {dialog?.kind === 'edit' && (
            <ProjectForm
              title="editProject" submitText="save"
              initial={{ name: dialog.project.name, description: dialog.project.description ?? '' }}
              send={(input) => projectsApi.update(dialog.project.id, input)} {...inDialog}
            />
          )}
          {dialog?.kind === 'delete' && (
            <ConfirmDialog
              action="delete" question={t('deleteProjectQuestion', { name: dialog.project.name })}
              send={() => projectsApi.delete(dialog.project.id)} {...inDialog}
            />
          )}
        </>
      )}
    </LoadedPage>
  )
}
