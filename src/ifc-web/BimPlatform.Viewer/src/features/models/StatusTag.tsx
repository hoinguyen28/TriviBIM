import { useI18n } from '../../i18n'
import { statusText, type VersionStatus } from './versionStatus'

export function StatusTag({ status }: { status: VersionStatus }) {
  const { t } = useI18n()
  return <span className={`tag status-${status.toLowerCase()}`}>{t(statusText[status])}</span>
}
