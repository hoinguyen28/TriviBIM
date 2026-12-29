export const HOME = '/projects'

/** Where to go after signing in. Only addresses of this application count, and never the sign-in page itself. */
export function returnAddress(state: unknown): string {
  const from = (state as { from?: unknown } | null)?.from
  return typeof from === 'string' && /^\/(?![/\\])/.test(from) && !/^\/login(?![\w-])/.test(from) ? from : HOME
}
