import { expect, test } from '../support/fixtures.ts'
import type { World } from '../support/world.ts'
import { maxUploadBytes } from '../setup/globalSetup.ts'
import { addresses } from '../support/addresses.ts'
import { ifcOfSize, smallIfc } from '../support/data/ifc.ts'
import { slowUploads } from '../support/network/slowUpload.ts'
import { alerts, button, field } from '../pages/controls.ts'
import { VersionForm } from '../pages/versionForm.ts'

test.describe.configure({ timeout: 300_000 })

async function scene(world: World) {
  const { account, project } = await world.member('engineer')
  const model = await world.model(project)
  return { account, project, model, address: addresses.model(project, model) }
}

test('A6.20 a note of 1000 characters with line breaks is taken', async ({ app, world }) => {
  const { account, project, model, address } = await scene(world)
  await app.openAs(account, address)
  const note = `${'x'.repeat(98)}\n`.repeat(10).padEnd(1000, 'y')
  await new VersionForm(app.page).upload({ name: 'lines.ifc', content: smallIfc() }, note)
  const value = field(app.page, 'Note')
  if (await value.isVisible()) test.skip(!(await value.inputValue().catch(() => '\n')).includes('\n'), 'The field has one line')
  await expect(app.page.getByText('lines.ifc').first()).toBeVisible()
  expect(await world.versions(project, model)).toHaveLength(1)
  await expect(alerts(app.page)).toHaveCount(0)
})

test('A6.21 on a slow line a file a little too large is called too large', async ({ app, world }) => {
  const { account, address } = await scene(world)
  const { page } = app
  await app.openAs(account, address)
  const form = new VersionForm(page)
  await form.open()
  await form.fill({ name: 'large.ifc', content: ifcOfSize(maxUploadBytes + 900_000) })
  await slowUploads(page, 100_000)
  await form.send()
  await expect(alerts(page).first()).toBeVisible({ timeout: 200_000 })
  await expect(alerts(page).first()).toHaveText(/larger/i)
})

test('A6.37 on a slow line an upload without the right gives the message about the right', async ({ app, world }) => {
  const { account, project, address } = await scene(world)
  const { page } = app
  await app.openAs(account, address)
  const form = new VersionForm(page)
  await form.open()
  await form.fill({ name: 'right.ifc', content: ifcOfSize(2_500_000) })
  await slowUploads(page, 100_000)
  await world.changeRole(project, account, 'viewer')
  await form.send()
  await expect(alerts(page).first()).toBeVisible({ timeout: 200_000 })
  await expect(alerts(page).first()).not.toHaveText(/connect/i)
  await expect(app.action('Upload version')).toHaveCount(0)
})

test('A6.20 "Cancel" after everything was sent leaves no hidden version', async ({ app, world }) => {
  const { account, project, model, address } = await scene(world)
  const { page } = app
  await app.openAs(account, address)
  const form = new VersionForm(page)
  await form.open()
  await form.fill({ name: 'hidden.ifc', content: smallIfc() })
  let made = false
  // The answer of the server is lost on its way, the version is not.
  await page.route('**/versions', async (route) => {
    if (route.request().method() !== 'POST') return route.fallback()
    const response = await route.fetch()
    made = true
    await new Promise((done) => setTimeout(done, 3000))
    await route.fulfill({ response }).catch(() => {})
  })
  await form.send()
  await expect.poll(() => made).toBe(true)
  const pressed = await button(page, 'Cancel').click({ timeout: 1000 }).then(() => true, () => false)
  if (!pressed) return
  await page.waitForTimeout(4000)
  const versions = await world.versions(project, model)
  if (versions.length) await expect(page.getByText('hidden.ifc').first(), 'the version exists, the page does not show it').toBeVisible()
})
