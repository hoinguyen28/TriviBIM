import type { Page } from '@playwright/test'
import { expect, test } from '../support/fixtures.ts'
import { addresses } from '../support/addresses.ts'
import { ifcFile } from '../support/data/ifc.ts'
import { html, longName, unique, vietnamese } from '../support/data/names.ts'
import { alerts, dialog, itemAction } from '../pages/controls.ts'
import { ModelView } from '../pages/modelView.ts'

const expectText = async (page: Page, text: string) => {
  await expect(page.getByText(text).first()).toBeVisible()
  expect(await page.evaluate(() => 'injected' in window), 'a name ran as a script').toBe(false)
}

for (const [kind, make] of [['HTML', html], ['Unicode', vietnamese]] as const)
  test(`A6.7 names with ${kind} are shown as they were entered`, async ({ app, world }) => {
    const manager = await world.account({ displayName: make(unique()) })
    const project = await world.project({ name: make(unique()), description: make(unique()), members: { manager } })
    const [element, property, value] = [make(unique()), `Property ${unique()}`, make(unique())]
    const content = ifcFile([{ type: 'IFCWALL', name: element, tag: 'T-1', properties: [{ name: property, type: 'IFCLABEL', value }] }])
    const fileName = kind === 'HTML' ? '<img src=x onerror=window.injected=1>.ifc' : `${make(unique())}.ifc`
    const { model, version } = await world.readyModel(project, { name: make(unique()), content, fileName, note: make(unique()) })
    const { page } = app

    await app.openAs(manager, addresses.projects)
    for (const text of [project.name, project.description, manager.displayName]) await expectText(page, text)
    await (await itemAction(page, project.name, 'Delete')).click()
    await expect(dialog(page)).toContainText(project.name)
    await page.reload()

    await app.open(addresses.project(project))
    for (const text of [project.name, model.name]) await expectText(page, text)
    await app.open(addresses.members(project))
    await expectText(page, manager.displayName)
    await app.open(addresses.model(project, model))
    for (const text of [model.name, version.fileName, version.note]) await expectText(page, text)
    await app.open(addresses.version(project, model, version))
    await expectText(page, element)
    await new ModelView(page).element(element).click()
    await expectText(page, value)
  })

test('A6.7 a message that repeats an entered name shows it as text', async ({ app, world }) => {
  const { account, project } = await world.member('manager')
  const model = await world.model(project, html(unique()))
  await app.openAs(account, addresses.project(project))
  await app.action('New model').click()
  await app.page.getByLabel('Name', { exact: true }).fill(model.name)
  await app.page.getByRole('button', { name: 'Create', exact: true }).click()
  await expect(alerts(app.page).first()).toBeVisible()
  expect(await app.page.evaluate(() => 'injected' in window)).toBe(false)
  await expect(app.page.getByRole('img', { name: '' }).and(app.page.locator('[src="x"]'))).toHaveCount(0)
})

test('A6.7 a text with line breaks and spaces does not break the list', async ({ app, world }) => {
  const { account, project } = await world.member('viewer', { description: `first ${unique()}\nsecond & "third" 'fourth' \\ %20 &amp;` })
  await app.openAs(account, addresses.projects)
  await expect(app.page.getByText(`second & "third" 'fourth' \\ %20 &amp;`).first()).toBeVisible()
  await expect(app.page.getByText(project.name).first()).toBeVisible()
})

test('A6.7 the longest allowed names can be read and used', async ({ app, world }) => {
  const { account, project } = await world.member('manager', { name: longName(200), description: longName(1000) })
  const model = await world.model(project, longName(200))
  await app.openAs(account, addresses.projects)
  await app.page.getByRole('link', { name: project.name }).click()
  await app.page.getByRole('link', { name: model.name }).click()
  await app.expectPlace(addresses.model(project, model))
  await expect(app.page.getByRole('heading', { level: 1 })).toContainText(model.name)
})
