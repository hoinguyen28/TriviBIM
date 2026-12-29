import { useState } from 'react'
import { useI18n } from '../../i18n'
import { useSubmit } from '../../shared/hooks/useSubmit'
import { Alert } from '../../shared/ui/Alert'
import { Button } from '../../shared/ui/Button'
import { TextField } from '../../shared/ui/TextField'
import { useProfile } from '../session/SessionContext'
import { accountApi } from './accountApi'

export function PasswordForm({ onChanged }: { onChanged: () => void }) {
  const { t } = useI18n()
  const { username } = useProfile()
  const [current, setCurrent] = useState('')
  const [next, setNext] = useState('')
  const [repeat, setRepeat] = useState('')
  const [isChanged, setIsChanged] = useState(false)
  const form = useSubmit({
    validate: () => {
      setIsChanged(false)
      return {
        currentPassword: !current && 'currentPasswordWrong',
        newPassword: !next && 'passwordInvalid',
        repeat: next !== repeat && 'repeatDiffers',
      }
    },
    send: () => accountApi.changePassword(current, next),
    texts: { fields: { currentPassword: 'currentPasswordWrong', newPassword: 'passwordInvalid' } },
    onDone: () => {
      setCurrent('')
      setNext('')
      setRepeat('')
      setIsChanged(true)
      onChanged()
    },
  })
  return (
    <form noValidate onSubmit={(event) => void form.submit(event)} className="panel" aria-labelledby="change-password">
      <h2 id="change-password">{t('changePassword')}</h2>
      <input type="text" name="username" autoComplete="username" value={username} readOnly hidden />
      <TextField
        label="currentPassword" type="password" autoComplete="current-password"
        value={current} onChange={setCurrent} error={form.fields.currentPassword}
      />
      <TextField
        label="newPassword" hint="passwordRule" type="password" autoComplete="new-password"
        value={next} onChange={setNext} error={form.fields.newPassword}
      />
      <TextField
        label="repeatPassword" type="password" autoComplete="new-password"
        value={repeat} onChange={setRepeat} error={form.fields.repeat}
      />
      <Alert text={form.alert} />
      {isChanged && <p role="status" className="success">{t('passwordChanged')}</p>}
      <Button type="submit" look="primary" inactive={form.busy}>{t('changePassword')}</Button>
    </form>
  )
}
