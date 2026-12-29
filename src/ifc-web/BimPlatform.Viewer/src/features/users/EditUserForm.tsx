import { useState } from 'react'
import { useI18n } from '../../i18n'
import type { Failure } from '../../shared/api/describeError'
import { useSubmit } from '../../shared/hooks/useSubmit'
import { CheckField } from '../../shared/ui/CheckField'
import { FormDialog } from '../../shared/ui/FormDialog'
import { TextField } from '../../shared/ui/TextField'
import { usersApi, type User } from './usersApi'

type Props = { user: User; onDone: () => void; onRefused: (failure: Failure) => void; onClose: () => void }

export function EditUserForm({ user, onDone, onRefused, onClose }: Props) {
  const { t } = useI18n()
  const [displayName, setDisplayName] = useState(user.displayName)
  const [isAdmin, setIsAdmin] = useState(user.isAdmin)
  const [isDisabled, setIsDisabled] = useState(user.isDisabled)
  const form = useSubmit({
    validate: () => ({ displayName: !displayName.trim() && 'displayNameInvalid' }),
    send: () => usersApi.update(user.userId, { displayName: displayName.trim(), isAdmin, isDisabled }),
    texts: { status: { 409: 'lastAdministrator' }, fields: { displayName: 'displayNameInvalid' } },
    onDone,
    onRefused,
  })
  return (
    <FormDialog title={t('editAccount', { name: user.username })} submitText="save" form={form} onClose={onClose}>
      <TextField
        label="accountDisplayName" autoComplete="off"
        value={displayName} onChange={setDisplayName} error={form.fields.displayName}
      />
      <CheckField label="administrator" checked={isAdmin} onChange={setIsAdmin} />
      <CheckField label="disabled" checked={isDisabled} onChange={setIsDisabled} />
    </FormDialog>
  )
}
