import type { ComponentProps } from 'react'
import { FieldFrame, type FieldTexts } from './FieldFrame'

type Props = FieldTexts & Pick<ComponentProps<'input'>, 'type' | 'autoComplete' | 'autoFocus'> & {
  value: string
  onChange: (value: string) => void
  multiline?: boolean
}

export function TextField({ label, hint, error, value, onChange, multiline, ...input }: Props) {
  return (
    <FieldFrame label={label} hint={hint} error={error}>
      {(control) => multiline
        ? <textarea {...control} rows={3} value={value} onChange={(event) => onChange(event.target.value)} />
        : <input type="text" {...input} {...control} value={value} onChange={(event) => onChange(event.target.value)} />}
    </FieldFrame>
  )
}
