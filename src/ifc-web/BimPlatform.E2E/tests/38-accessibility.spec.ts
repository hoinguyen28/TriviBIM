import { AxeBuilder } from '@axe-core/playwright'
import type { Page } from '@playwright/test'
import { expect, test } from '../support/fixtures.ts'
import { pageStates } from '../support/pageStates.ts'

async function violations(page: Page) {
  const { violations } = await new AxeBuilder({ page }).withTags(['wcag2a', 'wcag2aa']).exclude('canvas').analyze()
  return violations.filter(({ impact }) => impact === 'serious' || impact === 'critical')
    .map(({ id, nodes }) => `${id}: ${nodes.map((node) => node.html.slice(0, 120)).join(' | ')}`)
}

for (const { name, show } of pageStates)
  test(`A6.38 axe: ${name}`, async ({ app, tour }) => {
    await show(app, tour)
    expect(await violations(app.page)).toEqual([])
    await app.page.emulateMedia({ colorScheme: 'dark' })
    expect(await violations(app.page), 'dark').toEqual([])
  })
