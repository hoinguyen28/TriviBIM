import type { Page, Request, Route } from '@playwright/test'

export type Matcher = (request: Request) => boolean

const pathOf = (request: Request) => new URL(request.url()).pathname.replace('/api/v1', '')

/** Requests to one address below `/api/v1`, with `*` for one part of it. */
export function to(method: string, path: string): Matcher {
  const pattern = new RegExp(`^${path.replaceAll('*', '[^/]+')}$`)
  return (request) => request.method() === method && pattern.test(pathOf(request))
}

/** All data; only the question who is signed in goes through. */
export const everyRead: Matcher = (request) => request.method() === 'GET' && pathOf(request) !== '/auth/me'
export const everything: Matcher = () => true

/** Keeps matching requests waiting until `release`. */
export async function hold(page: Page, matches: Matcher) {
  const gate = Promise.withResolvers<void>()
  const held: Request[] = []
  await page.route('**/api/**', async (route) => {
    if (!matches(route.request())) return route.fallback()
    held.push(route.request())
    await gate.promise
    // The page may have given up the request, or the test may be over.
    await route.fallback().catch(() => {})
  })
  return { held, release: () => gate.resolve() }
}

/** Answers matching requests in place of the server until `stop`. */
export async function answer(page: Page, matches: Matcher, reply: (route: Route) => Promise<void>) {
  let active = true
  await page.route('**/api/**', (route) => active && matches(route.request()) ? reply(route) : route.fallback())
  return { stop: () => { active = false } }
}

export const internalDetail = 'Npgsql.PostgresException at BimPlatform.Infrastructure in C:\\srv\\Files.cs'

export const problem = (status: number, extra: object = {}) => (route: Route) => route.fulfill({
  status, contentType: 'application/problem+json',
  body: JSON.stringify({ title: 'Problem title', status, detail: internalDetail, ...extra }),
})

export const noConnection = (route: Route) => route.abort('connectionrefused')
export const internalError = problem(500)

export function countRequests(page: Page, matches: Matcher): Request[] {
  const seen: Request[] = []
  page.on('request', (request) => {
    if (new URL(request.url()).pathname.startsWith('/api/') && matches(request)) seen.push(request)
  })
  return seen
}
