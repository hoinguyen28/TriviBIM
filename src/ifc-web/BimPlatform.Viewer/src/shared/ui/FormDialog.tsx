import { Dialog } from './Dialog'
import { FormBody, type FormFrameProps } from './FormBody'

/** For changing one entry of a list: the rest of the page waits. */
export function FormDialog({ title, onClose, ...body }: FormFrameProps) {
  const close = () => { if (!body.form.busy || body.canStop) onClose() }
  return (
    <Dialog title={title} onClose={close}>
      <FormBody {...body} onClose={close} />
    </Dialog>
  )
}
