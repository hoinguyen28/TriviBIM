import { useEffect, useRef, useState } from 'react'
import { useI18n } from '../../i18n'
import { ApiError } from '../../shared/api/ApiError'
import type { Failure } from '../../shared/api/describeError'
import { useSubmit } from '../../shared/hooks/useSubmit'
import { FieldFrame } from '../../shared/ui/FieldFrame'
import { FormPanel } from '../../shared/ui/FormPanel'
import { ProgressBar } from '../../shared/ui/ProgressBar'
import { TextField } from '../../shared/ui/TextField'
import { modelsApi } from '../models/modelsApi'
import { canUpload } from '../projects/projectRole'
import { projectsApi } from '../projects/projectsApi'
import { versionsApi } from './versionsApi'

type Props = {
  projectId: string
  modelId: string
  onDone: () => void
  onRefused: (failure: Failure) => void
  onClose: () => void
  /** An upload was given up. The server may have finished the version all the same. */
  onStopped: () => void
}

// Long enough for the server to notice the end of a request.
const SETTLE_MS = 1000

export function UploadForm({ projectId, modelId, onDone, onRefused, onClose, onStopped }: Props) {
  const { t } = useI18n()
  const [file, setFile] = useState<File | null>(null)
  const [note, setNote] = useState('')
  const [share, setShare] = useState(0)
  const abort = useRef<AbortController | null>(null)
  const form = useSubmit({
    validate: () => ({ file: !file && 'fileMissing', note: note.length > 1000 && 'noteTooLong' }),
    send: async () => {
      const { signal } = abort.current = new AbortController()
      setShare(0)
      // Finds an ended session, a lost right or a removed model before a large file is on its way.
      const [project] = await Promise.all([projectsApi.get(projectId, signal), modelsApi.get(projectId, modelId, signal)])
      if (!canUpload(project.role)) throw new ApiError(403)
      await versionsApi.upload(projectId, modelId, file!, note, setShare, signal)
    },
    texts: {
      status: { 409: 'sameContent', 413: 'fileTooLarge' },
      fields: { file: 'notAnIfcFile', note: 'noteTooLong' },
    },
    onDone,
    onRefused,
  })

  useEffect(() => () => abort.current?.abort(), [])

  // The first press stops the upload and keeps the form for another try.
  const stopOrClose = () => {
    if (!form.busy) {
      onClose()
      return
    }
    abort.current?.abort()
    setTimeout(onStopped, SETTLE_MS)
  }

  return (
    <FormPanel title={t('uploadVersion')} submitText="upload" canStop form={form} onClose={stopOrClose}>
      <FieldFrame label="ifcFile" error={form.fields.file}>
        {(control) => (
          <input
            {...control} type="file" accept=".ifc"
            onChange={(event) => {
              setFile(event.target.files?.[0] ?? null)
              form.clear()
            }}
          />
        )}
      </FieldFrame>
      <TextField label="note" multiline value={note} onChange={setNote} error={form.fields.note} />
      {form.busy && (
        <div>
          <ProgressBar label={t('uploadProgress')} share={share} />
          <p className="hint">{share < 1 ? t('uploadPercent', { percent: Math.floor(share * 100) }) : t('uploadChecking')}</p>
        </div>
      )}
    </FormPanel>
  )
}
