import type { Page } from '@playwright/test'
import { expect, test } from '../support/fixtures.ts'
import type { World } from '../support/world.ts'
import { addresses } from '../support/addresses.ts'
import { ifcFile, type IfcItem } from '../support/data/ifc.ts'
import { unique } from '../support/data/names.ts'
import { checkMessage } from '../support/checks/messages.ts'
import { answer, hold, internalError, to } from '../support/network/hold.ts'
import { alerts, button, field } from '../pages/controls.ts'
import { ModelView } from '../pages/modelView.ts'

const elements = to('GET', '/projects/*/models/*/versions/*/content/elements')

async function openFile(app: import('../pages/app.ts').App, world: World, items: IfcItem[], storeys?: string[]) {
  const { account, project } = await world.member('viewer')
  const { model, version } = await world.readyModel(project, { content: ifcFile(items, storeys) })
  await app.openAs(account, addresses.version(project, model, version))
  return new ModelView(app.page)
}

const expectNumber = (page: Page, number: number) =>
  expect.poll(() => page.locator('body').innerText(), { message: `the number ${number}` })
    .toMatch(new RegExp(`(^|[^\\d.,-])${number}([^\\d.,-]|$|[.,]\\s)`))

const house = () => {
  const id = unique()
  const items: IfcItem[] = [
    ...Array.from({ length: 11 }, (_, i) => ({ type: 'IFCWALL' as const, name: `North ${id}-${letter(i)}`, tag: 'same', storey: 0 })),
    ...Array.from({ length: 13 }, (_, i) => ({ type: 'IFCWALL' as const, name: `South ${id}-${letter(i)}`, tag: 'same', storey: 1 })),
    ...Array.from({ length: 17 }, (_, i) => ({ type: 'IFCDOOR' as const, name: `North ${id}-${letter(i)}${letter(i)}`, tag: `D${letter(i)}`, storey: 1 })),
  ]
  return { id, items, storeys: ['Tầng trệt', 'Upper Floor'] }
}
const letter = (i: number) => String.fromCharCode(65 + i)

test('A6.27 the list shows name, IFC type, storey and tag of every element', async ({ app, world }) => {
  const [wall, door] = [`Wall ${unique()}`, `Door ${unique()}`]
  await openFile(app, world, [
    { type: 'IFCWALL', name: wall, tag: 'tag-wall', storey: 0 }, { type: 'IFCDOOR', name: door, tag: 'tag-door', storey: 1 },
  ], ['Tầng trệt', 'Upper Floor'])
  for (const text of [wall, door, 'tag-wall', 'tag-door']) await expect(app.page.getByText(text, { exact: true }).first()).toBeVisible()
  const text = await app.page.locator('body').innerText()
  expect(text).toMatch(/IfcWall/i)
  expect(text).toMatch(/IfcDoor/i)
  for (const storey of ['Tầng trệt', 'Upper Floor']) expect(text).toContain(storey)
})

test('A6.27 the filters work alone and together, and the number of results is shown', async ({ app, world }) => {
  const { items, storeys } = house()
  const view = await openFile(app, world, items, storeys)
  const { page } = app
  const shown = (name: string) => expect(page.getByText(name, { exact: true }))
  const [northWall, southWall, door] = [items[0].name, items[11].name, items[24].name]

  await expectNumber(page, 41)
  await view.filter('Search', 'South')
  await shown(northWall).toHaveCount(0)
  await shown(southWall).toHaveCount(1)
  await expectNumber(page, 13)
  await view.filter('Search', '')
  await shown(northWall).toHaveCount(1)

  await view.filter('Type', 'Door')
  await shown(northWall).toHaveCount(0)
  await shown(door).toHaveCount(1)
  await expectNumber(page, 17)
  await view.filter('Search', 'South')
  await shown(door).toHaveCount(0)
  await view.filter('Search', '')
  await clear(page, 'Type')

  await view.filter('Storey', 'Tầng trệt')
  await shown(southWall).toHaveCount(0)
  await expectNumber(page, 11)
  await clear(page, 'Storey')
  await view.filter('Storey', 'Upper Floor')
  await shown(northWall).toHaveCount(0)
  await expectNumber(page, 30)
  await view.filter('Tag', 'same')
  await shown(door).toHaveCount(0)
  await expectNumber(page, 13)
  await view.filter('Tag', 'DC')
  await shown(items[26].name).toHaveCount(1)
  await shown(southWall).toHaveCount(0)
})

/** Empties a filter, also when it is a list, whose first entry means "all". */
async function clear(page: Page, label: 'Type' | 'Storey') {
  const control = field(page, label)
  if (await control.evaluate((element) => element.tagName) === 'SELECT') await control.selectOption({ index: 0 })
  else await control.fill('')
}

test('A6.27 more than 50 results are divided into pages', async ({ app, world }) => {
  const names = Array.from({ length: 107 }, (_, i) => `Part ${String(i + 1).padStart(3, '0')}`)
  const view = await openFile(app, world, names.map((name) => ({ type: 'IFCWALL', name })))
  const { page } = app
  const visible = () => page.getByText(/^Part \d{3}$/).allTextContents()
  const pages: string[][] = []
  await expect.poll(async () => (await visible()).length).toBe(50)
  await expectNumber(page, 107)
  await expect(button(page, 'Previous')).toBeDisabled()
  pages.push(await visible())
  for (const length of [50, 7]) {
    await button(page, 'Next').click()
    await expect.poll(visible).not.toEqual(pages.at(-1))
    await expect.poll(async () => (await visible()).length).toBe(length)
    pages.push(await visible())
  }
  await expect(button(page, 'Next')).toBeDisabled()
  expect(pages.flat().toSorted()).toEqual(names)
  await button(page, 'Previous').click()
  await expect.poll(visible).toEqual(pages[1])

  // A filter that leaves less than one page must not leave the user on page 2.
  await view.filter('Search', 'Part 00')
  await expect.poll(async () => (await visible()).toSorted()).toEqual(names.slice(0, 9))
})

test('A6.27 exactly 50 results need no second page', async ({ app, world }) => {
  await openFile(app, world, Array.from({ length: 50 }, (_, i) => ({ type: 'IFCWALL', name: `Part ${100 + i}` })))
  await expect(app.page.getByText(/^Part \d{3}$/)).toHaveCount(50)
  const next = button(app.page, 'Next')
  if (await next.count()) await expect(next).toBeDisabled()
})

test('A6.27 the results of an earlier text never replace those of the last one', async ({ app, world }) => {
  const { items, storeys } = house()
  const view = await openFile(app, world, items, storeys)
  const { page } = app
  await expect(page.getByText(items[0].name, { exact: true })).toBeVisible()
  const slow = await hold(page, (request) => elements(request) && new URL(request.url()).searchParams.get('search') === 'North')
  await view.filter('Search', 'North')
  await expect.poll(() => slow.held.length).toBeGreaterThan(0)
  await view.filter('Search', 'South')
  await expect(page.getByText(items[11].name, { exact: true })).toBeVisible()
  await expect(page.getByText(items[0].name, { exact: true })).toHaveCount(0)
  slow.release()
  await page.waitForLoadState('networkidle')
  await page.evaluate(() => new Promise((done) => requestAnimationFrame(() => requestAnimationFrame(done))))
  await expect(page.getByText(items[0].name, { exact: true })).toHaveCount(0)
  await expect(page.getByText(items[11].name, { exact: true })).toBeVisible()
  await expectNumber(page, 13)
})

test('A6.27 typing letter by letter ends with the results of the whole text', async ({ app, world }) => {
  const { items, storeys } = house()
  await openFile(app, world, items, storeys)
  await expect(app.page.getByText(items[0].name, { exact: true })).toBeVisible()
  await field(app.page, 'Search').pressSequentially(items[13].name)
  await expect(app.page.getByText(items[0].name, { exact: true })).toHaveCount(0)
  await expect(app.page.getByText(items[13].name, { exact: true })).toBeVisible()
  await expect(field(app.page, 'Search')).toHaveValue(items[13].name)
  await expectNumber(app.page, 1)
})

test('A6.27 unknown and strange filters give an empty list or a message', async ({ app, world }) => {
  const { items, storeys } = house()
  const view = await openFile(app, world, items, storeys)
  const { page } = app
  const first = page.getByText(items[0].name, { exact: true })
  await expect(first).toBeVisible()
  const isList = await field(page, 'Type').evaluate((element) => element.tagName === 'SELECT')
  for (const [label, value] of [
    ['Type', 'IfcSpaceship'], ['Type', '%&?#'], ['Search', '%_\\\'"<b>&search=x'], ['Search', 'x'.repeat(501)], ['Tag', '#&%'],
  ] as const) {
    if (label === 'Type' && isList) continue
    await view.filter(label, value)
    await expect(first, `${label} ${value}`).toHaveCount(0)
    for (const message of await alerts(page).allInnerTexts()) checkMessage(message, 'en', [value])
    await expect(page.getByRole('heading', { level: 1 })).toBeVisible()
    await view.filter(label, '')
    await expect(first).toBeVisible()
    await expect(alerts(page)).toHaveCount(0)
  }
})

test('A6.28 rooms are in the list, and one without geometry can be selected', async ({ app, world }) => {
  const [number, marker, wall] = [`R${unique()}`, `Marker ${unique()}`, `Wall ${unique()}`]
  const errors: string[] = []
  app.page.on('pageerror', (error) => errors.push(error.message))
  app.page.on('console', (message) => { if (message.type() === 'error') errors.push(message.text()) })
  const view = await openFile(app, world, [
    { type: 'IFCWALL', name: wall, box: { x: 0, y: 0, z: 0, width: 4000, depth: 4000, height: 4000 } },
    { type: 'IFCSPACE', name: number, longName: 'Phòng khách', properties: [{ name: 'Marker', type: 'IFCLABEL', value: marker }] },
  ])
  await view.filter('Type', 'Space')
  await expect(app.page.getByText(wall, { exact: true })).toHaveCount(0)
  await view.waitUntilShown()
  await view.element(number).click()
  await expect(app.page.getByText(marker).first()).toBeVisible()
  await expect(alerts(app.page)).toHaveCount(0)
  expect(errors).toEqual([])
})

test('A6.28 the properties belong to the element that was clicked last', async ({ app, world }) => {
  const parts = Array.from({ length: 2 }, () => ({ name: `Part ${unique()}`, value: `Value ${unique()}` }))
  const view = await openFile(app, world, parts.map(({ name, value }) => (
    { type: 'IFCWALL', name, properties: [{ name: 'Marker', type: 'IFCLABEL', value }] })))
  const { page } = app
  await expect(view.element(parts[0].name)).toBeVisible()

  let first = true
  let late = () => {}
  // The answer for the first element comes after the one for the second.
  await page.route(/\/elements\/[0-9a-f-]{36}$/, async (route) => {
    if (first) {
      first = false
      await new Promise<void>((done) => { late = done })
    }
    await route.fallback().catch(() => {})
  })
  await view.element(parts[0].name).click()
  await expect.poll(() => first).toBe(false)
  await view.element(parts[1].name).click()
  await expect(page.getByText(parts[1].value).first()).toBeVisible()
  late()
  await page.waitForLoadState('networkidle')
  await page.evaluate(() => new Promise((done) => requestAnimationFrame(() => requestAnimationFrame(done))))
  await expect(page.getByText(parts[1].value).first()).toBeVisible()
  await expect(page.getByText(parts[0].value)).toHaveCount(0)
})

test('A6.5 A6.28 properties that cannot be loaded give a message', async ({ app, tour }) => {
  const { page } = app
  await app.openAs(tour.manager, tour.pages.version.address)
  const view = new ModelView(page)
  await expect(view.element(tour.pages.version.content)).toBeVisible()
  await answer(page, to('GET', '/projects/*/elements/*'), internalError)
  await view.element(tour.pages.version.content).click()
  await expect(alerts(page).first()).toBeVisible()
  checkMessage(await alerts(page).first().innerText())
})
