import { useState } from 'react'
import { useI18n } from '../../i18n'
import type { Failure } from '../../shared/api/describeError'
import { useSubmit } from '../../shared/hooks/useSubmit'
import { FormPanel } from '../../shared/ui/FormPanel'
import { SelectField } from '../../shared/ui/SelectField'
import { TextField } from '../../shared/ui/TextField'
import { PROJECT_ROLES, roleText, type ProjectRole } from '../projects/projectRole'
import { membersApi } from './membersApi'

type Props = { projectId: string; onDone: () => void; onRefused: (failure: Failure) => void; onClose: () => void }

export function AddMemberForm({ projectId, onDone, onRefused, onClose }: Props) {
  const { t } = useI18n()
  const [username, setUsername] = useState('')
  const [role, setRole] = useState<ProjectRole>('viewer')
  const form = useSubmit({
    validate: () => ({ username: !username.trim() && 'unknownAccount' }),
    send: () => membersApi.add(projectId, username.trim(), role),
    texts: { status: { 409: 'alreadyMember' }, fields: { username: 'unknownAccount' } },
    onDone,
    onRefused,
  })
  return (
    <FormPanel title={t('addMember')} submitText="add" form={form} onClose={onClose}>
      <TextField label="memberUserName" autoComplete="off" value={username} onChange={setUsername} error={form.fields.username} />
      <SelectField
        label="memberRole" value={role} onChange={setRole}
        options={PROJECT_ROLES.map((value) => ({ value, text: t(roleText[value]) }))}
      />
    </FormPanel>
  )
}
