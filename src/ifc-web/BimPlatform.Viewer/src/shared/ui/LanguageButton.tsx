import { setLang, useI18n } from '../../i18n'
import { Button } from './Button'

const OTHER = { vi: { lang: 'en', name: 'English' }, en: { lang: 'vi', name: 'Tiếng Việt' } } as const

export function LanguageButton() {
  const { lang } = useI18n()
  const other = OTHER[lang]
  return <Button lang={other.lang} onClick={() => setLang(other.lang)}>{other.name}</Button>
}
