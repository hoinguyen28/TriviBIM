import { Link } from 'react-router-dom'
import { useI18n } from '../../i18n'
import { Button } from '../../shared/ui/Button'
import { StatusTag } from './StatusTag'
import { modelPath, type Model } from './modelsApi'

type Props = { projectId: string; model: Model; canManage: boolean; onRename: () => void; onDelete: () => void }

export function ModelCard({ projectId, model, canManage, onRename, onDelete }: Props) {
  const { t } = useI18n()
  const { id, name, versionCount, latestVersion } = model
  return (
    <li className="row">
      <div className="row-main">
        <Link className="row-name" to={modelPath(projectId, id)}>{name}</Link>
        <p className="facts">
          <span>{t('versionCount', { count: versionCount })}</span>
          <span>{latestVersion ? t('latestVersion', { number: latestVersion.number }) : t('noVersionYet')}</span>
          {latestVersion && <StatusTag status={latestVersion.status} />}
        </p>
      </div>
      {canManage && (
        <div className="actions">
          <Button aria-label={t('renameNamed', { name })} onClick={onRename}>{t('rename')}</Button>
          <Button aria-label={t('deleteNamed', { name })} look="danger" onClick={onDelete}>{t('delete')}</Button>
        </div>
      )}
    </li>
  )
}
