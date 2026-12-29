import { useState } from 'react'
import { useI18n, type TextKey } from '../../i18n'
import type { Failure } from '../../shared/api/describeError'
import { useSubmit } from '../../shared/hooks/useSubmit'
import { FormDialog } from '../../shared/ui/FormDialog'
import { FormPanel } from '../../shared/ui/FormPanel'
import { TextField } from '../../shared/ui/TextField'

type Props = {
  title: TextKey
  submitText: TextKey
  /** Missing when something new is made. */
  initial?: string
  send: (name: string) => Promise<unknown>
  onDone: () => void
  onRefused: (failure: Failure) => void
  onClose: () => void
}

export function ModelForm({ title, submitText, initial, send, onDone, onRefused, onClose }: Props) {
  const { t } = useI18n()
  const [name, setName] = useState(initial ?? '')
  const form = useSubmit({
    validate: () => ({ name: !name.trim() && 'modelNameInvalid' }),
    send: () => send(name.trim()),
    texts: { status: { 409: 'modelNameTaken' }, fields: { name: 'modelNameInvalid' } },
    onDone,
    onRefused,
  })
  const Frame = initial === undefined ? FormPanel : FormDialog
  return (
    <Frame title={t(title)} submitText={submitText} form={form} onClose={onClose}>
      <TextField label="modelName" value={name} onChange={setName} error={form.fields.name} />
    </Frame>
  )
}
