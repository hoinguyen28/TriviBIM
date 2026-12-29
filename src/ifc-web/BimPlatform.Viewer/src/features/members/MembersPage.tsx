import { useCallback } from 'react'
import { useParams } from 'react-router-dom'
import { useI18n } from '../../i18n'
import { useLoad } from '../../shared/hooks/useLoad'
import { usePageActions } from '../../shared/hooks/usePageActions'
import { Button } from '../../shared/ui/Button'
import { ConfirmDialog } from '../../shared/ui/ConfirmDialog'
import { LoadedPage } from '../../shared/ui/LoadedPage'
import { PageHeader } from '../../shared/ui/PageHeader'
import { canManage, roleText } from '../projects/projectRole'
import { projectPath, projectsApi } from '../projects/projectsApi'
import { useSession } from '../session/SessionContext'
import { AddMemberForm } from './AddMemberForm'
import { membersApi, type Member } from './membersApi'
import { RoleSelect } from './RoleSelect'

type OpenDialog = { kind: 'add' } | { kind: 'remove'; member: Member }

export function MembersPage() {
  const { t } = useI18n()
  const { projectId = '' } = useParams()
  const { refresh } = useSession()
  const page = useLoad(useCallback(async (signal: AbortSignal) => {
    const [project, members] = await Promise.all([projectsApi.get(projectId, signal), membersApi.list(projectId, signal)])
    return { project, members }
  }, [projectId]))
  const { dialog, notice, open, inPage, inDialog } = usePageActions<OpenDialog>(page.reload, refresh)

  return (
    <LoadedPage title="membersTitle" page={page} notice={notice}>
      {({ project, members }) => (
        <>
          <PageHeader
            title={t('membersOf', { name: project.name })}
            crumbs={[{ to: '/projects', text: t('projectsTitle') }, { to: projectPath(projectId), text: project.name }]}
          >
            {canManage(project.role) && <Button look="primary" onClick={() => open({ kind: 'add' })}>{t('addMember')}</Button>}
          </PageHeader>
          {dialog?.kind === 'add' && <AddMemberForm projectId={projectId} {...inDialog} />}
          {members.length === 0 && <p className="empty">{t('noMembers')}</p>}
          <ul className="rows">
            {members.map((member) => (
              <li key={member.userId} className="row">
                <div className="row-main">
                  <span className="row-name">{member.displayName}</span>
                  <p className="facts"><span>{member.username}</span></p>
                </div>
                {canManage(project.role)
                  ? (
                    <div className="actions">
                      <RoleSelect projectId={projectId} member={member} {...inPage} />
                      <Button aria-label={t('removeNamed', { name: member.username })} look="danger" onClick={() => open({ kind: 'remove', member })}>
                        {t('remove')}
                      </Button>
                    </div>
                  )
                  : <span className="tag">{t(roleText[member.role])}</span>}
              </li>
            ))}
          </ul>
          {dialog?.kind === 'remove' && (
            <ConfirmDialog
              action="remove"
              question={t('removeMemberQuestion', { displayName: dialog.member.displayName, username: dialog.member.username })}
              send={() => membersApi.remove(projectId, dialog.member.userId)}
              texts={{ status: { 409: 'lastManager' } }} {...inDialog}
            />
          )}
        </>
      )}
    </LoadedPage>
  )
}
