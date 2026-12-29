import { useCallback, useEffect, useState } from 'react'
import { ApiError } from '../api/ApiError'

type State<T> = { load: Loader<T>; data?: T; error?: ApiError; loading: boolean }
export type Loader<T> = (signal: AbortSignal) => Promise<T>
export type Loaded<T> = {
  data?: T
  /** The last try failed. `data` is then what an earlier try brought. */
  error?: ApiError
  loading: boolean
  reload: () => void
}

/**
 * Runs `load` and again whenever another function is passed, so pass a stable one.
 * An answer for an earlier function is never shown, except as `data` during loading with `keepData`.
 */
export function useLoad<T>(load: Loader<T>, { keepData = false } = {}): Loaded<T> {
  const [state, setState] = useState<State<T>>({ load, loading: true })
  const [attempt, setAttempt] = useState(0)

  useEffect(() => {
    const abort = new AbortController()
    load(abort.signal).then(
      (data) => { if (!abort.signal.aborted) setState({ load, data, loading: false }) },
      (reason: unknown) => {
        if (abort.signal.aborted) return
        if (!(reason instanceof ApiError)) console.error(reason)
        const error = reason instanceof ApiError ? reason : new ApiError(500)
        setState((last) => ({ load, data: last.load === load && !error.isGone ? last.data : undefined, error, loading: false }))
      },
    )
    return () => abort.abort()
  }, [load, attempt])

  const reload = useCallback(() => {
    setState((last) => ({ ...last, loading: true }))
    setAttempt((count) => count + 1)
  }, [])

  const current = state.load === load ? state : { data: keepData ? state.data : undefined, error: undefined, loading: true }
  return { data: current.data, error: current.error, loading: current.loading, reload }
}
