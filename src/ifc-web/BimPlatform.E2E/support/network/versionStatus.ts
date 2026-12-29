import type { Page } from '@playwright/test'
import type { Version, VersionStatus } from '../api/types.ts'
import { problem } from './hold.ts'

/**
 * Lets the page see a version of the real server in another status. The reading itself is too quick to observe.
 * The change is made in every answer that contains the version, whichever address the page asks.
 */
export async function pretendStatus(page: Page, version: Version, first: VersionStatus, message: string | null = null) {
  let status: VersionStatus | null = first
  const change = (value: unknown): unknown => {
    if (Array.isArray(value)) return value.map(change)
    if (value === null || typeof value !== 'object') return value
    const copy = Object.fromEntries(Object.entries(value).map(([key, inner]) => [key, change(inner)]))
    return copy.id === version.id ? { ...copy, status, parseErrorMessage: status === 'Failed' ? message : null } : copy
  }
  await page.route('**/api/v1/projects/**', async (route) => {
    const { pathname } = new URL(route.request().url())
    if (!status || route.request().method() !== 'GET' || pathname.endsWith('/download')) return route.fallback()
    if (status !== 'Parsed' && pathname.includes(`/versions/${version.id}/content`)) return problem(404)(route)
    try {
      const answer = await route.fetch()
      const json = answer.headers()['content-type']?.includes('json')
      await (json ? route.fulfill({ response: answer, json: change(await answer.json()) }) : route.fulfill({ response: answer }))
    } catch {
      // The page was closed or gave up the request.
    }
  })
  return { set: (next: VersionStatus) => { status = next }, showReal: () => { status = null } }
}
