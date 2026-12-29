import { useEffect } from 'react'
import type { Loaded } from './useLoad'

const INTERVAL_MS = 3000

/** Loads again a while after each answer for as long as `isWaiting` holds for the data. */
export function usePolling<T>({ data, loading, reload }: Loaded<T>, isWaiting: (data: T) => boolean) {
  const active = !loading && data !== undefined && isWaiting(data)
  useEffect(() => {
    if (!active) return
    const timer = setTimeout(reload, INTERVAL_MS)
    return () => clearTimeout(timer)
  }, [active, reload])
}
