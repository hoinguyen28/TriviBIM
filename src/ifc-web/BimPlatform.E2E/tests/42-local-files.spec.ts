import type { Page } from '@playwright/test'
import { expect, test as base } from '../support/fixtures.ts'
import { settings } from '../setup/settings.ts'
import { hostFolder } from '../setup/staticHost.ts'
import { addresses } from '../support/addresses.ts'
import { watchBrowser } from '../support/checks/browserReports.ts'
import { expectOnlyLanguage } from '../support/checks/language.ts'
import { expectMessage } from '../support/checks/messages.ts'
import { oneBox } from '../support/data/ifc.ts'
import { alerts, button, heading } from '../pages/controls.ts'
import { LocalViewer } from '../pages/localViewer.ts'

const test = base.extend<{ staticAddress: string }>({
  staticAddress: async ({}, use) => {
    const host = await hostFolder(settings.staticBuild())
    await use(host.address)
    await host.stop()
  },
})
test.describe.configure({ timeout: 120_000 })

function apiRequests(page: Page): string[] {
  const seen: string[] = []
  page.on('request', (request) => { if (new URL(request.url()).pathname.includes('/api/')) seen.push(request.url()) })
  return seen
}

async function expectNoServerParts(page: Page) {
  for (const name of ['Sign in', 'Sign out', 'My account', 'Accounts', 'Projects', 'Back'])
    await expect(page.getByRole('button', { name }).or(page.getByRole('link', { name })), name).toHaveCount(0)
  await expect(page.getByRole('textbox', { name: 'User name' })).toHaveCount(0)
}

for (const place of ['', '#/', '#/local-viewer', '#/projects', '#/login', '#/account'])
  test(`A6.42 the static build opens a local file at "${place}" without a server`, async ({ page, staticAddress }) => {
    const [requests, reports] = [apiRequests(page), await watchBrowser(page, new URL(staticAddress).origin)]
    await page.goto(staticAddress + place)
    await expect(heading(page)).toHaveCount(1)
    await expectNoServerParts(page)
    if (place === '') {
      const viewer = new LocalViewer(page)
      await viewer.openFile('Nhà của tôi.ifc', oneBox('Wall'))
      await viewer.expectModelInTheMiddle()
      await expectNoServerParts(page)
    }
    expect(requests).toEqual([])
    expect(reports).toEqual([])
  })

test('A6.42 A6.1 the static build has both languages', async ({ page, staticAddress }) => {
  await page.goto(staticAddress)
  await expect(heading(page)).toHaveCount(1)
  await expectOnlyLanguage(page, 'en')
  await button(page, 'Tiếng Việt').click()
  await expectOnlyLanguage(page, 'vi')
  await page.reload()
  await expect(heading(page)).toHaveCount(1)
  await expectOnlyLanguage(page, 'vi')
})

test('A6.42 A6.5 the static build reports a file that is no IFC file', async ({ page, staticAddress }) => {
  await page.goto(staticAddress)
  const viewer = new LocalViewer(page)
  await viewer.openFile('text.ifc', Buffer.from('Only a text'))
  await expect(alerts(page).first()).toBeVisible({ timeout: 45_000 })
  await expectMessage(page, 'en', ['text.ifc'])
  await viewer.openFile('good.ifc', oneBox('Wall'))
  await viewer.expectModelInTheMiddle()
})

test('A6.2 A6.12 the server build opens a local file without a sign-in and sends nothing', async ({ app }) => {
  const { page } = app
  const sent: string[] = []
  page.on('request', (request) => { if (request.method() !== 'GET') sent.push(request.url()) })
  await app.open(addresses.localViewer)
  const viewer = new LocalViewer(page)
  await viewer.openFile('house.ifc', oneBox('Wall'))
  await viewer.expectModelInTheMiddle()
  await app.expectPlace(addresses.localViewer)
  expect(sent).toEqual([])
})
