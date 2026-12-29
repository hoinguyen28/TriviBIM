/** Earlier versions of these pages kept a session where every script could read it. */
export function forgetOldSession() {
  for (const key of ['bim_token', 'bim_userId']) localStorage.removeItem(key)
}
