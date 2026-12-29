import { useState } from 'react'
import { useI18n, type TextKey } from '../../i18n'
import type { Failure } from '../../shared/api/describeError'
import { useSubmit } from '../../shared/hooks/useSubmit'
import { FormDialog } from '../../shared/ui/FormDialog'
import { FormPanel } from '../../shared/ui/FormPanel'
import { TextField } from '../../shared/ui/TextField'
import type { ProjectInput } from './projectsApi'

type Props = {
  title: TextKey
  submitText: TextKey
  /** Missing when something new is made. */
  initial?: ProjectInput
  send: (input: ProjectInput) => Promise<unknown>
  onDone: () => void
  onRefused: (failure: Failure) => void
  onClose: () => void
}

export function ProjectForm({ title, submitText, initial, send, onDone, onRefused, onClose }: Props) {
  const { t } = useI18n()
  const [name, setName] = useState(initial?.name ?? '')
  const [description, setDescription] = useState(initial?.description ?? '')
  const form = useSubmit({
    validate: () => ({ name: !name.trim() && 'projectNameInvalid' }),
    send: () => send({ name: name.trim(), description }),
    texts: { fields: { name: 'projectNameInvalid', description: 'descriptionTooLong' } },
    onDone,
    onRefused,
  })
  const Frame = initial === undefined ? FormPanel : FormDialog
  return (
    <Frame title={t(title)} submitText={submitText} form={form} onClose={onClose}>
      <TextField label="projectName" value={name} onChange={setName} error={form.fields.name} />
      <TextField label="projectDescription" multiline value={description} onChange={setDescription} error={form.fields.description} />
    </Frame>
  )
}
