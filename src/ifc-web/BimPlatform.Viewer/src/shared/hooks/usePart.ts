import type { ComponentType } from 'react'
import { useLoad, type Loaded } from './useLoad'

/** A component that is fetched only when it is needed. Unlike with `lazy`, a failed try can be repeated. */
export function usePart<P>(load: () => Promise<{ default: ComponentType<P> }>): Loaded<{ default: ComponentType<P> }> {
  return useLoad(load)
}
