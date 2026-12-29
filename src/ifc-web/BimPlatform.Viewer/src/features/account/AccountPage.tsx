import { useI18n } from '../../i18n'
import { useLoad } from '../../shared/hooks/useLoad'
import { PageHeader } from '../../shared/ui/PageHeader'
import { accountApi } from './accountApi'
import { DeviceList } from './DeviceList'
import { PasswordForm } from './PasswordForm'

export function AccountPage() {
  const { t } = useI18n()
  const devices = useLoad(accountApi.devices)
  return (
    <main className="page">
      <PageHeader title={t('accountTitle')} />
      <PasswordForm onChanged={devices.reload} />
      <DeviceList devices={devices} />
    </main>
  )
}
