import type { ReactNode } from 'react'
import { useI18n, type TextKey } from '../../i18n'

export function Alert({ text, children }: { text?: TextKey; children?: ReactNode }) {
  const { t } = useI18n()
  if (!text) return null
  return (
    <div className="alert">
      <p role="alert">{t(text)}</p>
      {children}
    </div>
  )
}
