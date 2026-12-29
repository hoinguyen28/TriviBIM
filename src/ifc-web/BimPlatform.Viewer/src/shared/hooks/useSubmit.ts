import { useCallback, useRef, useState, type SubmitEvent } from 'react'
import type { TextKey } from '../../i18n'
import { ApiError } from '../api/ApiError'
import { describeError, type ErrorTexts, type Failure } from '../api/describeError'

type Options = {
  /** Problems that can be seen without the server. Nothing is sent while there are any. */
  validate?: () => Record<string, TextKey | false | undefined>
  send: () => Promise<unknown>
  onDone?: () => void
  /** The right or the thing itself is gone, so the page around has to be loaded again. */
  onRefused?: (failure: Failure) => void
  texts?: ErrorTexts
}

const NONE: Failure = { fields: {} }

/** State of one form or action: what went wrong, and at most one request at a time. */
export function useSubmit(options: Options) {
  const running = useRef(false)
  const [busy, setBusy] = useState(false)
  const [failure, setFailure] = useState(NONE)

  const submit = async (event?: SubmitEvent) => {
    event?.preventDefault()
    if (running.current) return
    const problems = Object.entries(options.validate?.() ?? {}).filter((entry): entry is [string, TextKey] => Boolean(entry[1]))
    setFailure({ fields: Object.fromEntries(problems) })
    if (problems.length > 0) return
    running.current = true
    setBusy(true)
    try {
      await options.send()
    } catch (reason) {
      if (reason instanceof DOMException && reason.name === 'AbortError') return
      if (!(reason instanceof ApiError)) console.error(reason)
      const next = describeError(reason, options.texts)
      if (options.onRefused && reason instanceof ApiError && reason.isGone) options.onRefused(next)
      else setFailure(next)
      return
    } finally {
      running.current = false
      setBusy(false)
    }
    options.onDone?.()
  }

  const clear = useCallback(() => setFailure(NONE), [])
  return { submit, busy, clear, alert: failure.alert, fields: failure.fields }
}
