import { randomBytes } from 'node:crypto'

const letters = 'bcdfghjklmnpqrstvwxz'

/** Letters only, so that a test that looks for a number does not find it in a name. */
export const unique = (length = 8) => [...randomBytes(length)].map((byte) => letters[byte % letters.length]).join('')

export const goodPassword = () => `safe ${unique()} words`
export const html = (id: string) => `<img src=x onerror="window.injected=1"><b>${id}</b>`
export const longName = (length: number) => ('W'.repeat(length - 8) + unique())
export const vietnamese = (id: string) => `Nhà phố Đà Nẵng ${id} – 東京 🏠`
