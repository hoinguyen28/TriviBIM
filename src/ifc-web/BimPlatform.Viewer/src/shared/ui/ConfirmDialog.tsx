import { useSubmit } from '../hooks/useSubmit'
import type { ErrorTexts, Failure } from '../api/describeError'
import { useI18n } from '../../i18n'
import { Alert } from './Alert'
import { Button } from './Button'
import { Dialog } from './Dialog'

type Props = {
  action: 'delete' | 'remove'
  /** Names the thing. */
  question: string
  send: () => Promise<unknown>
  texts?: ErrorTexts
  onDone: () => void
  onRefused: (failure: Failure) => void
  onClose: () => void
}

export function ConfirmDialog({ action, question, send, texts, onDone, onRefused, onClose }: Props) {
  const { t } = useI18n()
  const form = useSubmit({ send, texts, onDone, onRefused })
  // Too late to take it back: closing would look as if nothing had changed.
  const close = () => { if (!form.busy) onClose() }
  return (
    <Dialog role="alertdialog" title={t(`${action}Title`)} onClose={close}>
      <p className="question">{question}</p>
      <Alert text={form.alert} />
      <div className="dialog-actions">
        <Button inactive={form.busy} onClick={close}>{t('cancelAction')}</Button>
        <Button look="danger" inactive={form.busy} onClick={() => void form.submit()}>{t(action)}</Button>
      </div>
    </Dialog>
  )
}
