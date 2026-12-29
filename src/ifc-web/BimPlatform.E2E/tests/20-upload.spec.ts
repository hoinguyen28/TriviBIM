import { expect, test } from '../support/fixtures.ts'
import type { World } from '../support/world.ts'
import { maxUploadBytes } from '../setup/globalSetup.ts'
import { addresses } from '../support/addresses.ts'
import { ifcOfSize, smallIfc, unreadableIfc } from '../support/data/ifc.ts'
import { unique } from '../support/data/names.ts'
import { expectMessage } from '../support/checks/messages.ts'
import { answer, noConnection, to } from '../support/network/hold.ts'
import { slowUploads } from '../support/network/slowUpload.ts'
import { alerts, button, field, regionText } from '../pages/controls.ts'
import { VersionForm } from '../pages/versionForm.ts'

async function scene(world: World) {
  const { account, project } = await world.member('engineer')
  const model = await world.model(project)
  return { account, project, model, address: addresses.model(project, model) }
}

test('A6.20 A6.22 an upload appears in the list without a reload and becomes ready', async ({ app, world }) => {
  const { account, project, model, address } = await scene(world)
  const [fileName, note] = [`Tòa nhà ${unique()}.ifc`, `Note ${unique()}`]
  await app.openAs(account, address)
  await expect(app.action('Upload version').first()).toBeVisible()
  await app.page.evaluate(() => { Object.assign(window, { sameDocument: true }) })
  const content = smallIfc()
  await new VersionForm(app.page).upload({ name: fileName, content }, note)
  await expect(app.page.getByText(fileName).first()).toBeVisible()
  await expect(app.page.getByText(note).first()).toBeVisible()
  await expect.poll(() => regionText(app.page, [fileName, note, 'Ready']), { timeout: 20_000 }).not.toBeNull()
  expect(await app.page.evaluate(() => 'sameDocument' in window)).toBe(true)
  expect(await world.versions(project, model)).toMatchObject([{ number: 1, fileName, note, sizeInBytes: content.length }])
})

test('A6.20 a second upload does not start with the file and the note of the first', async ({ app, world }) => {
  const { account, address } = await scene(world)
  await app.openAs(account, address)
  const form = new VersionForm(app.page)
  await form.upload({ name: 'first.ifc', content: smallIfc() }, 'First note')
  await expect(app.page.getByText('first.ifc').first()).toBeVisible()
  if (!await field(app.page, 'Note').isVisible()) await form.open()
  await expect(field(app.page, 'Note')).toHaveValue('')
  expect(await field(app.page, 'IFC file').evaluate((input: HTMLInputElement) => input.files!.length)).toBe(0)
})

test('A6.20 the progress grows during the upload, and "Cancel" stops it', async ({ app, world }) => {
  const { account, project, model, address } = await scene(world)
  const { page } = app
  await app.openAs(account, address)
  const form = new VersionForm(page)
  await form.open()
  await form.fill({ name: 'cancelled.ifc', content: ifcOfSize(2_500_000) })
  const network = await slowUploads(page, 150_000)
  await form.send()

  const bar = page.getByRole('progressbar').first()
  await expect(bar).toBeVisible()
  const progress = () => bar.evaluate((element) => {
    const [value, max] = [element.getAttribute('aria-valuenow') ?? element.getAttribute('value'),
      element.getAttribute('aria-valuemax') ?? element.getAttribute('max')]
    return value === null ? -1 : Number(value) / Number(max ?? 100)
  })
  await expect.poll(progress, { message: 'progress' }).toBeGreaterThan(0)
  const before = await progress()
  expect(before).toBeLessThan(1)
  await expect.poll(progress, { message: 'later progress' }).toBeGreaterThan(before)

  // Checked before the reload, which would stop the upload by itself.
  const stopped = page.waitForEvent('requestfailed', {
    predicate: (request) => request.method() === 'POST' && request.url().endsWith('/versions'), timeout: 5_000,
  })
  await button(page, 'Cancel').click()
  await stopped
  await expect(bar).toHaveCount(0)
  await network.stop()
  await page.reload()
  await expect(app.action('Upload version').first()).toBeVisible()
  await expect(page.getByText('cancelled.ifc')).toHaveCount(0)
  expect(await world.versions(project, model)).toEqual([])
})

test('A6.20 after a cancelled upload the same file can be uploaded', async ({ app, world }) => {
  const { account, project, model, address } = await scene(world)
  await app.openAs(account, address)
  const form = new VersionForm(app.page)
  const file = { name: 'again.ifc', content: ifcOfSize(2_000_000) }
  const network = await slowUploads(app.page, 100_000)
  await form.upload(file)
  await expect(app.page.getByRole('progressbar').first()).toBeVisible()
  await button(app.page, 'Cancel').click()
  await expect(app.page.getByRole('progressbar')).toHaveCount(0)
  await network.stop()
  if (!await field(app.page, 'IFC file').isVisible()) await form.open()
  await form.fill(file)
  await form.send()
  await expect(app.page.getByText(file.name).first()).toBeVisible()
  await expect.poll(async () => (await world.versions(project, model)).map((v) => v.number)).toEqual([1])
})

test('A6.20 nothing is sent without a file', async ({ app, world }) => {
  const { account, project, model, address } = await scene(world)
  await app.openAs(account, address)
  const form = new VersionForm(app.page)
  await form.open()
  await expect(field(app.page, 'IFC file')).toBeAttached()
  if (await button(app.page, 'Upload').isEnabled()) {
    await form.send()
    // The browser may point at the empty field in place of a message.
    const pointed = await field(app.page, 'IFC file').evaluate((input: HTMLInputElement) => input.required)
    if (!pointed) await expectMessage(app.page)
  }
  expect(await world.versions(project, model)).toEqual([])
})

test('A6.21 the messages for refused uploads differ', async ({ app, world }) => {
  const { account, project, model, address } = await scene(world)
  const newest = smallIfc()
  await world.upload(project, model, { content: newest })
  const { page } = app

  const refusal = async (name: string, content: Buffer) => {
    await app.openAs(account, address)
    await page.reload()
    await new VersionForm(page).upload({ name, content })
    const message = await expectMessage(page, 'en', [name])
    await expect(field(page, 'IFC file'), 'the form stays').toBeAttached()
    return message.replaceAll(name, '')
  }
  const messages = {
    'not an IFC file': await refusal('text.ifc', Buffer.from('Only a text')),
    'cut off': await refusal('cut.ifc', newest.subarray(0, newest.length - 40)),
    'too large': await refusal('large.ifc', ifcOfSize(maxUploadBytes + 1)),
    'same content': await refusal('same.ifc', newest),
    'no connection': await (async () => {
      const failure = await answer(page, to('POST', '/projects/*/models/*/versions'), noConnection)
      const message = await refusal('offline.ifc', smallIfc())
      failure.stop()
      return message
    })(),
  }
  const { 'cut off': cut, ...different } = messages
  expect(cut).toBe(messages['not an IFC file'])
  expect(new Set(Object.values(different)).size, JSON.stringify(messages, null, 1)).toBe(4)
  expect(await world.versions(project, model)).toHaveLength(1)
})

test('A6.21 a file that is several times too large gets the same message', async ({ app, world }) => {
  const { account, project, model, address } = await scene(world)
  await app.openAs(account, address)
  const form = new VersionForm(app.page)
  await form.upload({ name: 'large.ifc', content: ifcOfSize(maxUploadBytes + 1) })
  const message = await expectMessage(app.page, 'en', ['large.ifc', 'huge.ifc'])
  await app.page.reload()
  await form.upload({ name: 'huge.ifc', content: ifcOfSize(maxUploadBytes * 6) })
  await expect(alerts(app.page).first()).toBeVisible({ timeout: 30_000 })
  expect((await expectMessage(app.page, 'en', ['large.ifc', 'huge.ifc'])).replace('huge.ifc', 'large.ifc')).toBe(message)
  expect(await world.versions(project, model)).toEqual([])
})

test('A6.21 after a refused upload another file can be sent', async ({ app, world }) => {
  const { account, project, model, address } = await scene(world)
  await app.openAs(account, address)
  const form = new VersionForm(app.page)
  await form.upload({ name: 'wrong.ifc', content: Buffer.from('Only a text') }, 'Kept note')
  await expectMessage(app.page, 'en', ['wrong.ifc'])
  await expect(field(app.page, 'Note')).toHaveValue('Kept note')
  await form.fill({ name: 'right.ifc', content: unreadableIfc() })
  await form.send()
  await expect(app.page.getByText('right.ifc').first()).toBeVisible()
  await expect(alerts(app.page)).toHaveCount(0)
  expect(await world.versions(project, model)).toMatchObject([{ number: 1, fileName: 'right.ifc', note: 'Kept note' }])
})
