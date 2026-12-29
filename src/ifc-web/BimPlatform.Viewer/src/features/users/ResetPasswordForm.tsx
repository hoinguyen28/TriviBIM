import { useState } from 'react'
import { useI18n } from '../../i18n'
import type { Failure } from '../../shared/api/describeError'
import { useSubmit } from '../../shared/hooks/useSubmit'
import { FormDialog } from '../../shared/ui/FormDialog'
import { TextField } from '../../shared/ui/TextField'
import { usersApi, type User } from './usersApi'

type Props = { user: User; onDone: () => void; onRefused: (failure: Failure) => void; onClose: () => void }

export function ResetPasswordForm({ user, onDone, onRefused, onClose }: Props) {
  const { t } = useI18n()
  const [password, setPassword] = useState('')
  const form = useSubmit({
    validate: () => ({ newPassword: !password && 'passwordInvalid' }),
    send: () => usersApi.resetPassword(user.userId, password),
    texts: { fields: { newPassword: 'passwordInvalid' } },
    onDone,
    onRefused,
  })
  return (
    <FormDialog title={t('resetPasswordOf', { name: user.username })} submitText="save" form={form} onClose={onClose}>
      <TextField
        label="newPassword" hint="passwordRule" type="password" autoComplete="new-password"
        value={password} onChange={setPassword} error={form.fields.newPassword}
      />
    </FormDialog>
  )
}
