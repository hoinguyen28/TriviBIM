import { readFile } from 'node:fs/promises'
import { expect, test } from '../support/fixtures.ts'
import { settings } from '../setup/settings.ts'
import { addresses } from '../support/addresses.ts'
import { unique } from '../support/data/names.ts'
import { itemAction, regionText } from '../pages/controls.ts'

test('A6.19 the versions are listed with all their data, highest number first', async ({ app, world }) => {
  const { account, project } = await world.member('viewer')
  const uploader = await world.account()
  await world.addMember(project, uploader, 'engineer')
  const by = await world.as(uploader)
  const model = await world.model(project)
  const versions = []
  for (let i = 0; i < 3; i++) versions.push(await world.readVersion(project, model, { note: `Note ${unique()}`, by }))

  await app.openAs(account, addresses.model(project, model))
  await expect(app.page.getByText(versions[0].fileName).first()).toBeVisible()
  const page = await app.page.locator('body').innerText()
  const places = versions.map((version) => page.indexOf(version.fileName))
  expect(places).toEqual([...places].sort((a, b) => b - a))
  for (const version of versions) {
    const region = await regionText(app.page, [version.fileName, version.note, uploader.displayName, 'Ready'])
    expect(region, version.fileName).not.toBeNull()
    for (const other of versions) if (other !== version) expect(region).not.toContain(other.fileName)
    expect(region).toMatch(new RegExp(`(^|\\D)${version.number}(\\D|$)`))
    expect(region, 'size').toMatch(/\d\s*(B|bytes?|[KMk]i?B)\b/)
    expect(region, 'time').toMatch(/\b20\d\d\b|\d{1,2}[:.]\d{2}|\bago\b|\bnow\b/)
  }
})

for (const fileName of ['Nhà phố – tầng 1 (最終).ifc', "It's 100% #1 & more+.IFC"])
  test(`A6.23 "${fileName}" is saved with its name and the same bytes`, async ({ app, world }) => {
    const { account, project } = await world.member('viewer')
    const content = await readFile(settings.sampleFile('house-v1.ifc'))
    const { model } = await world.readyModel(project, { content, fileName })
    await world.upload(project, model)
    await app.openAs(account, addresses.model(project, model))
    const download = app.page.waitForEvent('download')
    await (await itemAction(app.page, fileName, 'Download')).click()
    const saved = await download
    expect(saved.suggestedFilename()).toBe(fileName)
    expect(content.equals(await readFile(await saved.path())), 'the same bytes').toBe(true)
  })

test('A6.23 a failed download does not take the user away from the application', async ({ app, world }) => {
  const { account, project } = await world.member('viewer')
  const { model, version } = await world.readyModel(project)
  await app.openAs(account, addresses.model(project, model))
  const download = await itemAction(app.page, version.fileName, 'Download')
  await world.admin.delete(`/projects/${project.id}/models/${model.id}/versions/${version.id}`)
  await download.click()
  await expect(app.signOutButton()).toBeVisible()
  await app.expectPlace(addresses.model(project, model))
})

test('A6.24 "Open" is there for every version that is ready', async ({ app, world }) => {
  const { account, project } = await world.member('viewer')
  const { model, version: first } = await world.readyModel(project)
  const second = await world.readVersion(project, model)
  for (const version of [first, second]) {
    await app.openAs(account, addresses.model(project, model))
    const others = [first, second].filter((v) => v !== version).map((v) => v.fileName)
    await (await itemAction(app.page, version.fileName, 'Open', others)).click()
    await app.expectPlace(addresses.version(project, model, version))
  }
})
