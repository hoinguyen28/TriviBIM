import { useI18n } from '../../i18n'
import { formatTime } from '../../shared/format/format'
import type { Loaded } from '../../shared/hooks/useLoad'
import { usePageActions } from '../../shared/hooks/usePageActions'
import { Alert } from '../../shared/ui/Alert'
import { Button } from '../../shared/ui/Button'
import { ConfirmDialog } from '../../shared/ui/ConfirmDialog'
import { LoadError } from '../../shared/ui/LoadError'
import { Loading } from '../../shared/ui/Loading'
import { useSession } from '../session/SessionContext'
import { accountApi, type Device } from './accountApi'

type OpenDialog = { kind: 'remove'; device: Device }

export function DeviceList({ devices }: { devices: Loaded<Device[]> }) {
  const { lang, t } = useI18n()
  const { refresh } = useSession()
  const { data, error, loading, reload } = devices
  const { dialog, notice, open, inDialog } = usePageActions<OpenDialog>(reload, refresh)
  return (
    <section className="panel" aria-labelledby="devices">
      <h2 id="devices">{t('devices')}</h2>
      <p className="hint">{t('devicesHint')}</p>
      <Alert text={notice} />
      {error && !loading && <LoadError error={error} onRetry={reload} />}
      {!data && loading && <Loading />}
      {data?.length === 0 && <p className="empty">{t('noDevices')}</p>}
      <ul className="rows">
        {data?.map((device) => (
          <li key={device.tokenId} className="row">
            <div className="row-main">
              <span className="row-name">{device.deviceName}</span>
              <p className="facts">
                <span>{t('deviceCreated', { time: formatTime(device.createdAt, lang) })}</span>
                <span>{t('deviceExpires', { time: formatTime(device.expiresAt, lang) })}</span>
              </p>
            </div>
            <div className="actions">
              <Button aria-label={t('removeDevice', { name: device.deviceName })} look="danger" onClick={() => open({ kind: 'remove', device })}>{t('remove')}</Button>
            </div>
          </li>
        ))}
      </ul>
      {dialog && (
        <ConfirmDialog
          action="remove" question={t('removeDeviceQuestion', { name: dialog.device.deviceName })}
          send={() => accountApi.removeDevice(dialog.device.tokenId)} {...inDialog}
        />
      )}
    </section>
  )
}
