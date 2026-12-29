import type { Page } from '@playwright/test'
import type { Project, UserItem } from '../api/types.ts'
import type { Tour } from '../tour.ts'
import { to } from './hold.ts'

const others = 2

/**
 * An administrator sees the projects and accounts of all tests, hundreds after a while. Checks that look at
 * every control would take longer with every test before them, so the page gets the tour and a few others.
 */
export async function shortLists(page: Page, tour: Tour): Promise<void> {
  const isOfTour = (item: Project | UserItem) => 'id' in item
    ? item.id === tour.project.id
    : [tour.manager.userId, tour.administrator.userId].includes(item.userId)
  const longLists = [to('GET', '/projects'), to('GET', '/users')]
  await page.route('**/api/**', async (route) => {
    if (!longLists.some((matches) => matches(route.request()))) return route.fallback()
    try {
      const answer = await route.fetch()
      if (!answer.ok()) return await route.fulfill({ response: answer })
      const items = await answer.json() as (Project | UserItem)[]
      const few = new Set(items.filter((item) => !isOfTour(item)).slice(0, others))
      await route.fulfill({ response: answer, json: items.filter((item) => isOfTour(item) || few.has(item)) })
    } catch {
      // The page was closed or gave up the request.
    }
  })
}
