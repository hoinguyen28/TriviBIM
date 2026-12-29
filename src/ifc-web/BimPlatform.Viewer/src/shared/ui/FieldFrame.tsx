import { useId, type ReactNode } from 'react'
import { useI18n, type TextKey } from '../../i18n'

export type FieldTexts = { label: TextKey; hint?: TextKey; error?: TextKey }
export type ControlProps = { id: string; 'aria-describedby'?: string; 'aria-invalid'?: true }

/** Label, hint and error around one control. The hint stays out of the label, so the name of the field is only its label. */
export function FieldFrame({ label, hint, error, children }: FieldTexts & { children: (control: ControlProps) => ReactNode }) {
  const { t } = useI18n()
  const id = useId()
  const described = [hint && `${id}-hint`, error && `${id}-error`].filter(Boolean).join(' ')
  return (
    <div className="field">
      <label htmlFor={id}>{t(label)}</label>
      {children({ id, 'aria-describedby': described || undefined, 'aria-invalid': error ? true : undefined })}
      {hint && <p id={`${id}-hint`} className="hint">{t(hint)}</p>}
      {error && <p id={`${id}-error`} className="field-error" role="alert">{t(error)}</p>}
    </div>
  )
}
