import { useSyncExternalStore } from 'react'
import session from './features/session/texts'
import projects from './features/projects/texts'
import members from './features/members/texts'
import models from './features/models/texts'
import versions from './features/versions/texts'
import modelView from './features/modelView/texts'
import users from './features/users/texts'
import account from './features/account/texts'
import shared from './shared/texts'
import viewer from './viewer/texts'

const parts = [shared, viewer, session, projects, members, models, versions, modelView, users, account] as const
type Merged = typeof shared.vi & typeof viewer.vi & typeof session.vi & typeof projects.vi & typeof members.vi & typeof models.vi & typeof versions.vi & typeof modelView.vi & typeof users.vi & typeof account.vi

export const catalogs = {
  vi: Object.assign({}, ...parts.map((part) => part.vi)) as Merged,
  en: Object.assign({}, ...parts.map((part) => part.en)) as Record<keyof Merged, string>,
}
export type Lang = keyof typeof catalogs
export type TextKey = keyof Merged
export type Translate = (key: TextKey, values?: Record<string, string | number>) => string

const KEY = 'bim_lang'
const listeners = new Set<() => void>()
let current: Lang = initial()
showInDocument()

function initial(): Lang {
  if (typeof localStorage === 'undefined') return 'vi'
  const saved = localStorage.getItem(KEY)
  if (saved === 'vi' || saved === 'en') return saved
  return navigator.language.startsWith('vi') ? 'vi' : 'en'
}

function showInDocument() {
  if (typeof document !== 'undefined') document.documentElement.lang = current
}

export function setLang(lang: Lang) {
  current = lang
  localStorage.setItem(KEY, lang)
  showInDocument()
  listeners.forEach((notify) => notify())
}

export function translate(lang: Lang, key: TextKey, values: Record<string, string | number> = {}): string {
  return catalogs[lang][key].replace(/\{(\w+)\}/g, (mark, name: string) => String(values[name] ?? mark))
}

const translators: Record<Lang, Translate> = {
  vi: (key, values) => translate('vi', key, values),
  en: (key, values) => translate('en', key, values),
}

export function useI18n() {
  const lang = useSyncExternalStore(
    (notify) => { listeners.add(notify); return () => { listeners.delete(notify) } },
    () => current,
  )
  return { lang, t: translators[lang] }
}
