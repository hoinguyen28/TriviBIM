import { useId } from 'react'
import { useI18n, type TextKey } from '../../i18n'

export function CheckField({ label, checked, onChange }: { label: TextKey; checked: boolean; onChange: (checked: boolean) => void }) {
  const { t } = useI18n()
  const id = useId()
  return (
    <div className="check">
      <input id={id} type="checkbox" checked={checked} onChange={(event) => onChange(event.target.checked)} />
      <label htmlFor={id}>{t(label)}</label>
    </div>
  )
}
