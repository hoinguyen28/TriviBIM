import { expect, test } from '../support/fixtures.ts'
import type { App } from '../pages/app.ts'
import type { World } from '../support/world.ts'
import { addresses } from '../support/addresses.ts'
import { ifcFile, oneBox, type IfcItem } from '../support/data/ifc.ts'
import { hold, to } from '../support/network/hold.ts'
import { alerts, button, heading } from '../pages/controls.ts'
import { LocalViewer } from '../pages/localViewer.ts'
import { ModelView } from '../pages/modelView.ts'

test.describe.configure({ timeout: 120_000 })

const elements = to('GET', '/projects/*/models/*/versions/*/content/elements')

async function openFile(app: App, world: World, items: IfcItem[]) {
  const { account, project } = await world.member('viewer')
  const { model, version } = await world.readyModel(project, { content: ifcFile(items) })
  await app.openAs(account, addresses.version(project, model, version))
  return new ModelView(app.page)
}
const walls = (name: string, count: number): IfcItem[] =>
  Array.from({ length: count }, (_, i) => ({ type: 'IFCWALL', name: `${name} ${100 + i}` }))

for (const found of [3, 60])
  test(`A6.27 "Next" pressed before the ${found} results of a new text are there does not skip them`, async ({ app, world }) => {
    const { page } = app
    const view = await openFile(app, world, [...walls('Alpha', 60), ...walls('Beta', found)])
    await expect(page.getByText('Alpha 100', { exact: true })).toBeVisible()
    const slow = await hold(page, (request) => elements(request) && new URL(request.url()).searchParams.get('search') === 'Beta')
    await view.filter('Search', 'Beta')
    await expect.poll(() => slow.held.length).toBe(1)
    await button(page, 'Next').click({ timeout: 1000 }).catch(() => {})
    await page.waitForTimeout(600)
    slow.release()
    await page.waitForLoadState('networkidle')
    await expect(page.getByText(/^Alpha/)).toHaveCount(0)
    await expect(page.getByText('Beta 100', { exact: true })).toBeVisible()
  })

test('A6.4 a new filter shows that its results are on their way', async ({ app, world }) => {
  const { page } = app
  const view = await openFile(app, world, [...walls('Alpha', 3), ...walls('Beta', 3)])
  await view.waitUntilShown()
  await expect(page.getByText('Alpha 100', { exact: true })).toBeVisible()
  const text = () => page.locator('section[aria-labelledby=elements]').innerText()
  const before = await text()
  const slow = await hold(page, elements)
  await view.filter('Search', 'Beta')
  await expect.poll(() => slow.held.length).toBe(1)
  await page.waitForTimeout(1000)
  expect(await text(), 'the old results stand there as if they were the new ones').not.toBe(before)
})

test('A6.4 A6.25 parts of the program that could not be loaded can be tried again', async ({ app, tour }) => {
  const { page } = app
  let broken = true
  await page.route('**/assets/ViewerPane*.js', (route) => broken ? route.abort('connectionrefused') : route.continue())
  await app.openAs(tour.manager, tour.pages.version.address)
  await expect(alerts(page).first()).toBeVisible()
  broken = false
  await expect(button(page, 'Try again').first()).toBeVisible()
  await button(page, 'Try again').first().click()
  await new ModelView(page).waitUntilShown()
})

test('A6.4 the page for local files that could not be loaded can be tried again', async ({ app }) => {
  const { page } = app
  await page.route('**/assets/LocalViewerPage*.js', (route) => route.abort('connectionrefused'))
  await app.open(addresses.localViewer)
  await expect(alerts(page).or(heading(page)).first()).toBeVisible()
  await expect(button(page, 'Try again').first()).toBeVisible()
})

test('A6.1 the local viewer has one language also after a change with an element selected', async ({ app }) => {
  const { page } = app
  await app.open(addresses.localViewer)
  const viewer = new LocalViewer(page)
  await viewer.openFile('house.ifc', oneBox('Wall'))
  await viewer.expectModelInTheMiddle()
  await new ModelView(page).clickMiddleUntil('General')
  await button(page, 'Tiếng Việt').click()
  await expect(page.locator('html')).toHaveAttribute('lang', 'vi')
  await page.waitForTimeout(500)
  await expect(page.getByText('General', { exact: true })).toHaveCount(0)
})

test('A6.1 the title of the local viewer follows the language with a file open', async ({ app }) => {
  const { page } = app
  await app.open(addresses.localViewer)
  await button(page, 'Tiếng Việt').click()
  await expect(page.locator('html')).toHaveAttribute('lang', 'vi')
  const vietnamese = await page.title()
  await button(page, 'English').click()
  const viewer = new LocalViewer(page)
  await viewer.openFile('house.ifc', oneBox('Wall'))
  await viewer.expectModelInTheMiddle()
  await button(page, 'Tiếng Việt').click()
  await expect(page).toHaveTitle(vietnamese)
})

test('A6.40 leaving the 3D view at once after a selection causes no error', async ({ app, tour }) => {
  const { page } = app
  const errors: string[] = []
  page.on('pageerror', (error) => errors.push(error.message))
  await app.openAs(tour.manager, tour.pages.version.address)
  const view = new ModelView(page)
  for (let i = 0; i < 4; i++) {
    await view.waitUntilShown()
    await page.evaluate(([name, next]) => {
      const row = [...document.querySelectorAll<HTMLElement>('section[aria-labelledby=elements] button, section[aria-labelledby=elements] td')]
        .find((element) => element.textContent === name)!
      row.click()
      location.hash = next
    }, [tour.pages.version.content, addresses.projects])
    await app.expectPlace(addresses.projects)
    await page.waitForTimeout(500)
    await page.goBack()
  }
  expect(errors).toEqual([])
})
