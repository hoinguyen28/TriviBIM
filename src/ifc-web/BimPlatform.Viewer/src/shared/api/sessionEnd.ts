type Listener = (isCurrent: boolean) => void

const listeners = new Set<Listener>()
let session = 0

/**
 * Calls `listener` whenever the server answers that there is no session.
 * `isCurrent` is false when the request was sent before the last sign-in.
 */
export function onSessionEnd(listener: Listener): () => void {
  listeners.add(listener)
  return () => { listeners.delete(listener) }
}

export function sessionStarted() {
  session++
}

/** Take it before sending, and call the result when the answer is a 401. */
export function watchSession(): () => void {
  const asked = session
  return () => listeners.forEach((listener) => listener(asked === session))
}
