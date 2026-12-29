import { Link } from 'react-router-dom'
import { useI18n } from '../../i18n'
import { formatSize, formatTime } from '../../shared/format/format'
import { Button } from '../../shared/ui/Button'
import { StatusTag } from '../models/StatusTag'
import { VersionProblem } from './VersionProblem'
import { versionPath, type Version } from './versionsApi'

type Props = {
  projectId: string
  modelId: string
  version: Version
  canDelete: boolean
  isDownloading: boolean
  onDownload: () => void
  onDelete: () => void
}

export function VersionCard({ projectId, modelId, version, canDelete, isDownloading, onDownload, onDelete }: Props) {
  const { lang, t } = useI18n()
  const { id, number, fileName, note, status, uploadedBy } = version
  return (
    <li className="row">
      <div className="row-main">
        <p className="row-name">{t('versionNumber', { number })} <StatusTag status={status} /></p>
        <p className="user-text">{fileName}</p>
        {note && <p className="user-text note">{note}</p>}
        <p className="facts">
          <span>{formatSize(version.sizeInBytes, lang)}</span>
          <time dateTime={version.createdAt}>{formatTime(version.createdAt, lang)}</time>
          <span>{uploadedBy ? t('uploadedBy', { name: uploadedBy.displayName }) : t('uploaderUnknown')}</span>
        </p>
        {status === 'Failed' && <VersionProblem message={version.parseErrorMessage} />}
      </div>
      <div className="actions">
        {status === 'Parsed' && (
          <Link className="button primary" aria-label={t('openNumber', { number })} to={versionPath(projectId, modelId, id)}>{t('open')}</Link>
        )}
        <Button aria-label={t('downloadNumber', { number })} inactive={isDownloading} onClick={onDownload}>{t('download')}</Button>
        {canDelete && <Button aria-label={t('deleteNumber', { number })} look="danger" onClick={onDelete}>{t('delete')}</Button>}
      </div>
    </li>
  )
}
