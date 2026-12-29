import { useState } from 'react'
import { useI18n } from '../../i18n'
import { useLoad } from '../../shared/hooks/useLoad'
import { usePageActions } from '../../shared/hooks/usePageActions'
import { Button } from '../../shared/ui/Button'
import { LoadedPage } from '../../shared/ui/LoadedPage'
import { NotFoundPage } from '../../shared/ui/NotFoundPage'
import { PageHeader } from '../../shared/ui/PageHeader'
import { useProfile, useSession } from '../session/SessionContext'
import { CreateUserForm } from './CreateUserForm'
import { EditUserForm } from './EditUserForm'
import { ResetPasswordForm } from './ResetPasswordForm'
import { usersApi, type User } from './usersApi'

type OpenDialog = { kind: 'create' } | { kind: 'edit' | 'reset'; user: User }

export function UsersPage() {
  return useProfile().isAdmin ? <UserList /> : <NotFoundPage />
}

function UserList() {
  const { t } = useI18n()
  const { refresh } = useSession()
  const page = useLoad(usersApi.list)
  const { dialog, notice, open, inDialog } = usePageActions<OpenDialog>(page.reload, refresh)
  const [resetFor, setResetFor] = useState<string | null>(null)
  const show = (next: OpenDialog) => {
    setResetFor(null)
    open(next)
  }

  return (
    <LoadedPage title="usersTitle" page={page} notice={notice}>
      {(users) => (
        <>
          <PageHeader title={t('usersTitle')}>
            <Button look="primary" onClick={() => show({ kind: 'create' })}>{t('newAccount')}</Button>
          </PageHeader>
          {dialog?.kind === 'create' && <CreateUserForm {...inDialog} />}
          {resetFor && <p role="status" className="success">{t('passwordWasReset', { name: resetFor })}</p>}
          {users.length === 0 && <p className="empty">{t('noAccounts')}</p>}
          <ul className="rows">
            {users.map((user) => (
              <li key={user.userId} className={user.isDisabled ? 'row faded' : 'row'}>
                <div className="row-main">
                  <span className="row-name">{user.displayName}</span>
                  <p className="facts">
                    <span>{user.username}</span>
                    {user.isAdmin && <span className="tag">{t('administrator')}</span>}
                    {user.isDisabled && <span className="tag status-failed">{t('disabled')}</span>}
                  </p>
                </div>
                <div className="actions">
                  <Button aria-label={t('editAccount', { name: user.username })} onClick={() => show({ kind: 'edit', user })}>{t('edit')}</Button>
                  <Button aria-label={t('resetPasswordOf', { name: user.username })} onClick={() => show({ kind: 'reset', user })}>
                    {t('resetPassword')}
                  </Button>
                </div>
              </li>
            ))}
          </ul>
          {dialog?.kind === 'edit' && (
            // The change may concern the own account, and with it the menu.
            <EditUserForm user={dialog.user} {...inDialog} onDone={() => { inDialog.onDone(); refresh() }} />
          )}
          {dialog?.kind === 'reset' && (
            <ResetPasswordForm user={dialog.user} {...inDialog} onDone={() => { inDialog.onDone(); setResetFor(dialog.user.username) }} />
          )}
        </>
      )}
    </LoadedPage>
  )
}
