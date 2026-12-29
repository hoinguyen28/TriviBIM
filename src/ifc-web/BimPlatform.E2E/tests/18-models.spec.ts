import { expect, test } from '../support/fixtures.ts'
import { addresses } from '../support/addresses.ts'
import { unreadableIfc } from '../support/data/ifc.ts'
import { unique } from '../support/data/names.ts'
import { expectMessage } from '../support/checks/messages.ts'
import { answer, internalError, to } from '../support/network/hold.ts'
import { button, field, itemAction, regionText } from '../pages/controls.ts'

test('A6.18 a model shows its number of versions and its latest version', async ({ app, world }) => {
  const { account, project } = await world.member('viewer')
  const model = await world.model(project)
  const versions = []
  for (let i = 0; i < 4; i++) versions.push(await world.upload(project, model))
  await world.readVersion(project, model, { content: unreadableIfc(), status: 'Failed' })
  for (const version of versions.slice(0, 2)) await world.admin.delete(`/projects/${project.id}/models/${model.id}/versions/${version.id}`)
  const empty = await world.model(project)

  await app.openAs(account, addresses.project(project))
  await expect(app.page.getByRole('link', { name: model.name })).toBeVisible()
  await expect(app.page.getByRole('link', { name: empty.name })).toBeVisible()
  const region = await regionText(app.page, [model.name, 'Failed'])
  expect(region).toMatch(/(^|\D)3(\D|$)/)
  expect(region).toMatch(/(^|\D)5(\D|$)/)
  expect(region).not.toContain(empty.name)
})

test('A6.18 an engineer creates a model', async ({ app, world }) => {
  const { account, project } = await world.member('engineer')
  const name = `Made ${unique()}`
  await app.openAs(account, addresses.project(project))
  await app.action('New model').click()
  await field(app.page, 'Name').fill(name)
  await button(app.page, 'Create').click()
  await app.page.getByRole('link', { name }).click()
  await expect(app.page.getByRole('heading', { level: 1 })).toContainText(name)
  expect((await world.models(project)).map((m) => m.name)).toEqual([name])
})

test('A6.18 a manager renames a model', async ({ app, world }) => {
  const { account, project } = await world.member('manager')
  const [model, other] = [await world.model(project), await world.model(project)]
  const name = `Renamed ${unique()}`
  await app.openAs(account, addresses.project(project))
  await (await itemAction(app.page, model.name, 'Rename')).click()
  await expect(field(app.page, 'Name')).toHaveValue(model.name)
  await field(app.page, 'Name').fill(name)
  await button(app.page, 'Save').click()
  await expect(app.page.getByRole('link', { name })).toBeVisible()
  await expect(app.page.getByText(model.name)).toHaveCount(0)
  expect((await world.models(project)).map((m) => m.name).sort()).toEqual([name, other.name].sort())
})

test('A6.18 an existing name gives its own message, for a new model and for a new name', async ({ app, world }) => {
  const { account, project } = await world.member('manager')
  const [model, other] = [await world.model(project), await world.model(project)]
  const { page } = app
  await app.openAs(account, addresses.project(project))
  await app.action('New model').click()
  await field(page, 'Name').fill(` ${model.name.toUpperCase()} `)

  const failure = await answer(page, to('POST', '/projects/*/models'), internalError)
  await button(page, 'Create').click()
  const other500 = await expectMessage(page)
  failure.stop()
  await button(page, 'Create').click()
  await expect.poll(async () => expectMessage(page, 'en', [model.name])).not.toBe(other500)
  await expect(field(page, 'Name')).toHaveValue(` ${model.name.toUpperCase()} `)

  await page.reload()
  await (await itemAction(page, other.name, 'Rename')).click()
  await field(page, 'Name').fill(model.name)
  await button(page, 'Save').click()
  await expectMessage(page, 'en', [model.name])
  expect((await world.models(project)).map((m) => m.name).sort()).toEqual([model.name, other.name].sort())
})
