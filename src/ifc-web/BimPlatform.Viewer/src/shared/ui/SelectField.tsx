import { FieldFrame, type FieldTexts } from './FieldFrame'

type Props<T extends string> = FieldTexts & {
  value: T
  options: { value: T; text: string }[]
  onChange: (value: T) => void
}

export function SelectField<T extends string>({ label, hint, error, value, options, onChange }: Props<T>) {
  return (
    <FieldFrame label={label} hint={hint} error={error}>
      {(control) => (
        <select {...control} value={value} onChange={(event) => onChange(event.target.value as T)}>
          {options.map((option) => <option key={option.value} value={option.value}>{option.text}</option>)}
        </select>
      )}
    </FieldFrame>
  )
}
