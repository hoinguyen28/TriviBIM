import { Link } from 'react-router-dom'
import { useI18n } from '../../i18n'
import { Button } from '../../shared/ui/Button'
import { canManage, roleText } from './projectRole'
import { projectPath, type Project } from './projectsApi'

type Props = { project: Project; onEdit: () => void; onDelete: () => void }

export function ProjectCard({ project, onEdit, onDelete }: Props) {
  const { t } = useI18n()
  const { id, name, description, role, modelCount } = project
  return (
    <li className="row">
      <div className="row-main">
        <Link className="row-name" to={projectPath(id)}>{name}</Link>
        {description && <p className="user-text">{description}</p>}
        <p className="facts">
          <span>{t('modelCount', { count: modelCount })}</span>
          <span className="tag">{t(roleText[role])}</span>
        </p>
      </div>
      {canManage(role) && (
        <div className="actions">
          <Button aria-label={t('editProjectNamed', { name })} onClick={onEdit}>{t('edit')}</Button>
          <Button aria-label={t('deleteProjectNamed', { name })} look="danger" onClick={onDelete}>{t('delete')}</Button>
        </div>
      )}
    </li>
  )
}
