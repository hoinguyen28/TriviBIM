import type { Route } from '@playwright/test'
import { expect, test } from '../support/fixtures.ts'
import { addresses } from '../support/addresses.ts'
import { ifcFile, oneBox, type IfcProperty } from '../support/data/ifc.ts'
import { unique } from '../support/data/names.ts'
import { expectMessage } from '../support/checks/messages.ts'
import { answer, hold, internalError, noConnection, to } from '../support/network/hold.ts'
import { pretendStatus } from '../support/network/versionStatus.ts'
import { alerts, regionText } from '../pages/controls.ts'
import { ModelView } from '../pages/modelView.ts'

test.describe.configure({ timeout: 120_000 })

const download = to('GET', '/projects/*/models/*/versions/*/download')
const properties = (marker: string): IfcProperty[] => [
  { name: 'Marker', type: 'IFCLABEL', value: marker },
  { name: 'Reach', type: 'IFCLENGTHMEASURE', value: 7.25 },
  { name: 'Surface', type: 'IFCAREAMEASURE', value: 31.5 },
  { name: 'Pieces', type: 'IFCINTEGER', value: '417' },
]

test('A6.25 A6.28 the file is shown, and both kinds of click show the same properties with units', async ({ app, world }) => {
  const { account, project } = await world.member('viewer')
  const [name, marker] = [`Box ${unique()}`, `Marker ${unique()}`]
  const { model, version } = await world.readyModel(project, { content: oneBox(name, properties(marker)) })
  const view = new ModelView(app.page)
  await app.openAs(account, addresses.version(project, model, version))
  await view.waitUntilShown()

  /** The part of the page with the properties, without white space, which the list and the 3D view may set apart. */
  const shown = async () => (await regionText(app.page, [marker, 'Reach', 'Surface', 'Pieces']))?.replace(/\s+/g, ' ')
  const expectProperties = async () => {
    await expect(app.page.getByText(marker).first()).toBeVisible()
    const text = await shown()
    expect(text).toMatch(/7[.,]25\s*m(?![²³a-z])/)
    expect(text).toMatch(/31[.,]5\s*m²/)
    expect(text).not.toMatch(/417\s*m/)
    return text
  }
  await expect(app.page.getByText(marker)).toHaveCount(0)
  await view.clickMiddleUntil(marker)
  const afterPicture = await expectProperties()

  await app.page.reload()
  await view.waitUntilShown()
  await expect(app.page.getByText(marker)).toHaveCount(0)
  const before = await view.canvas().screenshot()
  await view.element(name).click()
  expect(await expectProperties()).toBe(afterPicture)
  await expect.poll(async () => before.equals(await view.canvas().screenshot()), { message: 'the picture shows the selection' }).toBe(false)
})

test('A6.25 the progress is shown until the file is there', async ({ app, tour }) => {
  const { page } = app
  await app.useSessionOf(tour.manager)
  const requests = await hold(page, download)
  await app.open(tour.pages.version.address)
  await expect(page.getByText(tour.pages.version.content).first()).toBeVisible()
  await expect.poll(() => requests.held.length).toBe(1)
  await expect(page.getByRole('progressbar').or(page.getByText(/loading|download|\d\s*%/i)).filter({ visible: true }).first()).toBeVisible()
  requests.release()
  await new ModelView(page).waitUntilShown()
  expect(requests.held, 'the file is downloaded once').toHaveLength(1)
})

for (const [what, reply] of [
  ['the server fails', internalError],
  ['there is no connection', noConnection],
  ['the bytes are no IFC file', (route: Route) => route.fulfill({ contentType: 'application/octet-stream', body: 'broken' })],
] as const)
  test(`A6.25 when ${what}, an alert says so and the list stays usable`, async ({ app, tour }) => {
    await app.useSessionOf(tour.manager)
    await answer(app.page, download, reply)
    await app.open(tour.pages.version.address)
    await expect(alerts(app.page).first()).toBeVisible({ timeout: 45_000 })
    await expectMessage(app.page)
    const view = new ModelView(app.page)
    await expect(view.element(tour.pages.version.content)).toBeVisible()
    await view.filter('Search', 'nothing like this')
    await expect(app.page.getByText(tour.pages.version.content)).toHaveCount(0)
    await view.filter('Search', tour.pages.version.content)
    await view.element(tour.pages.version.content).click()
    await expect(app.page.getByText(tour.propertyValue).first()).toBeVisible()
  })

test('A6.26 the heading area shows the model, the number of the version and of the elements', async ({ app, world }) => {
  const { account, project } = await world.member('viewer')
  const model = await world.model(project)
  await world.upload(project, model)
  await world.upload(project, model)
  const items = Array.from({ length: 73 }, () => ({ type: 'IFCWALL' as const, name: `Wall ${unique()}` }))
  const version = await world.readVersion(project, model, { content: ifcFile(items) })
  await app.openAs(account, addresses.version(project, model, version))
  await expect(app.page.getByRole('heading', { level: 1 })).toContainText(model.name)
  await expect.poll(async () => await regionText(app.page, [model.name, '73'])).toMatch(/(^|\D)3(\D|$)/)
})

test('A6.29 a version that is not ready shows its status and opens by itself', async ({ app, tour }) => {
  const { page } = app
  const { address, content } = tour.pages.version
  await app.useSessionOf(tour.manager)
  const status = await pretendStatus(page, tour.version, 'Uploaded')
  await app.open(address)
  await expect(page.getByText('Waiting').first()).toBeVisible()
  await expect(page.getByLabel('Storey', { exact: true })).toHaveCount(0)
  await expect(alerts(page)).toHaveCount(0)
  status.set('Parsing')
  await expect(page.getByText('Reading').first()).toBeVisible()
  status.showReal()
  await expect(page.getByText(content).first()).toBeVisible()
  await app.expectPlace(address)
  await new ModelView(page).waitUntilShown()
})

test('A6.29 a failed version shows why', async ({ app, tour }) => {
  const message = 'The file could not be read, says the server.'
  await app.useSessionOf(tour.manager)
  await pretendStatus(app.page, tour.version, 'Failed', message)
  await app.open(tour.pages.version.address)
  await expect(app.page.getByText('Failed').first()).toBeVisible()
  await expect(app.page.getByText(message).first()).toBeVisible()
  await expect(app.page.getByRole('heading', { level: 1 })).toContainText(tour.model.name)
})
