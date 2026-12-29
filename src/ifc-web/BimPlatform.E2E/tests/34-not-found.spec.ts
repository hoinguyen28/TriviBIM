import { expect, test } from '../support/fixtures.ts'
import { addresses } from '../support/addresses.ts'
import { recordTexts } from '../support/checks/seenTexts.ts'
import { answer, everyRead, internalError } from '../support/network/hold.ts'
import type { App } from '../pages/app.ts'
import { button, heading } from '../pages/controls.ts'

const unknown = { id: '00000000-0000-4000-8000-000000000000' }

async function expectNotFound(app: App): Promise<string> {
  await expect(heading(app.page)).toHaveText(/not found|could not be found/i)
  await expect(heading(app.page)).toHaveCount(1)
  const links = app.page.getByRole('link')
  expect(await links.evaluateAll((all) => all.some((a) => (a as HTMLAnchorElement).hash === '#/projects'))).toBe(true)
  return app.page.locator('body').innerText()
}

test('A6.34 a hidden project looks like one that does not exist', async ({ app, world, tour }) => {
  const stranger = await world.account()
  const seen = await recordTexts(app.page)
  for (const make of [addresses.project, addresses.members]) {
    await app.openAs(stranger, make(tour.project))
    await app.page.reload()
    const hidden = await expectNotFound(app)
    await app.open(make(unknown))
    await app.page.reload()
    expect(await expectNotFound(app)).toBe(hidden)
  }
  await app.open(tour.pages.model.address)
  await expectNotFound(app)
  await app.open(tour.pages.version.address)
  await expectNotFound(app)
  for (const text of [tour.project.name, tour.model.name, tour.version.fileName]) expect(seen.all()).not.toContain(text)
})

for (const [name, address] of [
  ['a project', () => addresses.project(unknown)],
  ['the members of an unknown project', () => addresses.members(unknown)],
  ['an address that is no id', () => addresses.project({ id: 'not-an-id' })],
] as const)
  test(`A6.34 ${name}`, async ({ app, tour }) => {
    await app.openAs(tour.manager, address())
    await expectNotFound(app)
  })

test('A6.34 an unknown model, an unknown version and a model of another project', async ({ app, tour, world }) => {
  const other = await world.project({ members: { manager: tour.manager } })
  const { project, model, version } = tour
  await app.useSessionOf(tour.manager)
  for (const address of [
    addresses.model(project, unknown), addresses.version(project, model, unknown),
    addresses.model(other, model), addresses.version(other, model, version),
  ]) {
    await app.open(address)
    await app.page.reload()
    await expectNotFound(app)
  }
})

test('A6.33 A6.34 the accounts are not found for somebody who is no administrator', async ({ app, tour }) => {
  await app.openAs(tour.manager, addresses.accounts)
  await expectNotFound(app)
  await expect(app.action('New account')).toHaveCount(0)
  await app.page.getByRole('link').evaluateAll((all) =>
    (all.find((a) => (a as HTMLAnchorElement).hash === '#/projects') as HTMLAnchorElement).click())
  await app.expectPlace(addresses.projects)
})

test('A6.34 a failing server is not reported as a missing project', async ({ app, tour }) => {
  await app.useSessionOf(tour.manager)
  await answer(app.page, everyRead, internalError)
  await app.open(tour.pages.project.address)
  await expect(button(app.page, 'Try again').first()).toBeVisible()
  await expect(app.page.getByText(/not found/i)).toHaveCount(0)
})
