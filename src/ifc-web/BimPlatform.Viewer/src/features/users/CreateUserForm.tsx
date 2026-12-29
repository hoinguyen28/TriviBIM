import { useState } from 'react'
import { useI18n } from '../../i18n'
import type { Failure } from '../../shared/api/describeError'
import { useSubmit } from '../../shared/hooks/useSubmit'
import { CheckField } from '../../shared/ui/CheckField'
import { FormPanel } from '../../shared/ui/FormPanel'
import { TextField } from '../../shared/ui/TextField'
import { usersApi } from './usersApi'

type Props = { onDone: () => void; onRefused: (failure: Failure) => void; onClose: () => void }

export function CreateUserForm({ onDone, onRefused, onClose }: Props) {
  const { t } = useI18n()
  const [username, setUsername] = useState('')
  const [displayName, setDisplayName] = useState('')
  const [password, setPassword] = useState('')
  const [isAdmin, setIsAdmin] = useState(false)
  const form = useSubmit({
    validate: () => ({
      username: !username.trim() && 'userNameInvalid',
      displayName: !displayName.trim() && 'displayNameInvalid',
      password: !password && 'passwordInvalid',
    }),
    send: () => usersApi.create({ username: username.trim(), displayName: displayName.trim(), password, isAdmin }),
    texts: {
      status: { 409: 'userNameTaken' },
      fields: { username: 'userNameInvalid', displayName: 'displayNameInvalid', password: 'passwordInvalid' },
    },
    onDone,
    onRefused,
  })
  return (
    <FormPanel title={t('newAccount')} submitText="create" form={form} onClose={onClose}>
      <TextField
        label="accountUserName" hint="userNameRule" autoComplete="off"
        value={username} onChange={setUsername} error={form.fields.username}
      />
      <TextField
        label="accountDisplayName" autoComplete="off"
        value={displayName} onChange={setDisplayName} error={form.fields.displayName}
      />
      <TextField
        label="accountPassword" hint="passwordRule" type="password" autoComplete="new-password"
        value={password} onChange={setPassword} error={form.fields.password}
      />
      <CheckField label="administrator" checked={isAdmin} onChange={setIsAdmin} />
    </FormPanel>
  )
}
