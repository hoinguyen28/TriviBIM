import type { Lang } from '../../i18n'

const LOCALE: Record<Lang, string> = { vi: 'vi-VN', en: 'en-GB' }

export function formatTime(iso: string, lang: Lang): string {
  return new Intl.DateTimeFormat(LOCALE[lang], { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(iso))
}

export function formatNumber(value: number, lang: Lang): string {
  return new Intl.NumberFormat(LOCALE[lang]).format(value)
}

export function formatSize(bytes: number, lang: Lang): string {
  const [value, unit] = bytes < 1000 ? [bytes, 'B'] : bytes < 999_950 ? [bytes / 1000, 'KB'] : [bytes / 1_000_000, 'MB']
  return `${new Intl.NumberFormat(LOCALE[lang], { maximumFractionDigits: 1 }).format(value)} ${unit}`
}
