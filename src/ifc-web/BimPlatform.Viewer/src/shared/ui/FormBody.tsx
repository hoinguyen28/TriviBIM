import type { ReactNode, SubmitEvent } from 'react'
import { useI18n, type TextKey } from '../../i18n'
import { Alert } from './Alert'
import { Button } from './Button'

export type FormFrameProps = {
  title: string
  submitText: TextKey
  form: { submit: (event: SubmitEvent) => void; busy: boolean; alert?: TextKey }
  onClose: () => void
  /** Closing during the request stops it. Without this the form stays until the answer is there. */
  canStop?: boolean
  children: ReactNode
}

export function FormBody({ submitText, form, onClose, canStop, children }: Omit<FormFrameProps, 'title'>) {
  const { t } = useI18n()
  return (
    <form noValidate onSubmit={form.submit}>
      {children}
      <Alert text={form.alert} />
      <div className="dialog-actions">
        <Button inactive={form.busy && !canStop} onClick={onClose}>{t('cancelAction')}</Button>
        <Button type="submit" look="primary" inactive={form.busy}>{t(submitText)}</Button>
      </div>
    </form>
  )
}
