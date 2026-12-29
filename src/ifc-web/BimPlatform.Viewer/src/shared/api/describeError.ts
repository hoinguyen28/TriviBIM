import type { TextKey } from '../../i18n'
import { ApiError } from './ApiError'

export type ErrorTexts = {
  /** What a status means for this action. */
  status?: Partial<Record<number, TextKey>>
  /** What a refused field means, by its name in the request. */
  fields?: Record<string, TextKey>
}

/** Keys of texts, not texts, so that a message follows the chosen language. */
export type Failure = { alert?: TextKey; fields: Record<string, TextKey> }

const COMMON: Partial<Record<number, TextKey>> = {
  0: 'errorNoConnection', 403: 'errorNoRight', 404: 'errorGone', 422: 'errorRefusedInput',
}

export function describeError(error: unknown, texts: ErrorTexts = {}): Failure {
  if (!(error instanceof ApiError)) return { alert: 'errorUnexpected', fields: {} }
  const known = error.fields.filter((name) => texts.fields?.[name])
  if (known.length > 0) return { fields: Object.fromEntries(known.map((name) => [name, texts.fields![name]])) }
  return { alert: texts.status?.[error.status] ?? COMMON[error.status] ?? 'errorUnexpected', fields: {} }
}
