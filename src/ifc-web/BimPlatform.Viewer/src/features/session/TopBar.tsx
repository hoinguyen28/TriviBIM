import { NavLink } from 'react-router-dom'
import { useI18n } from '../../i18n'
import { useSubmit } from '../../shared/hooks/useSubmit'
import { Alert } from '../../shared/ui/Alert'
import { Button } from '../../shared/ui/Button'
import { LanguageButton } from '../../shared/ui/LanguageButton'
import { useProfile, useSession } from './SessionContext'

export function TopBar() {
  const { t } = useI18n()
  const { signOut } = useSession()
  const { displayName, isAdmin } = useProfile()
  const leaving = useSubmit({ send: signOut })
  return (
    <div className="top">
      <div className="top-bar">
        <nav aria-label={t('mainMenu')}>
          <NavLink to="/projects">{t('navProjects')}</NavLink>
          {isAdmin && <NavLink to="/users">{t('navUsers')}</NavLink>}
          <NavLink to="/account">{t('navAccount')}</NavLink>
        </nav>
        <div className="top-end">
          <span className="who">{displayName}</span>
          <LanguageButton />
          <Button inactive={leaving.busy} onClick={() => void leaving.submit()}>{t('signOut')}</Button>
        </div>
      </div>
      <Alert text={leaving.alert && 'signOutFailed'} />
    </div>
  )
}
