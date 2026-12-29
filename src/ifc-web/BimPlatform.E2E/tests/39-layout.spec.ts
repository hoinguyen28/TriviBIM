import { expect, test } from '../support/fixtures.ts'
import { addresses } from '../support/addresses.ts'
import { ifcFile } from '../support/data/ifc.ts'
import { longName } from '../support/data/names.ts'
import { expectGoodLayout } from '../support/checks/layout.ts'
import { pageStates } from '../support/pageStates.ts'

const sizes = [{ width: 1280, height: 800 }, { width: 768, height: 1024 }]

for (const { name, show } of pageStates)
  test(`A6.39 ${name} fits at 1280 and 768 pixels`, async ({ app, tour }) => {
    await show(app, tour)
    for (const size of sizes) {
      await app.page.setViewportSize(size)
      await expectGoodLayout(app.page)
    }
  })

test('A6.39 the pages fit in Vietnamese too', async ({ app, tour }) => {
  await app.openAs(tour.manager, addresses.projects)
  await app.switchTo('vi')
  for (const { address, account, content } of Object.values(tour.pages)) {
    await app.openAs(account, address)
    await app.page.reload()
    await expect(app.page.getByText(content).first()).toBeVisible()
    for (const size of sizes) {
      await app.page.setViewportSize(size)
      await expectGoodLayout(app.page)
    }
  }
})

test('A6.39 the longest names fit', async ({ app, world }) => {
  const manager = await world.account({ displayName: longName(100), username: longName(64), isAdmin: true })
  const project = await world.project({ name: longName(200), description: longName(1000), members: { manager } })
  const element = longName(200)
  const content = ifcFile([{ type: 'IFCWALL', name: element, tag: longName(200) }], [longName(200)])
  const { model, version } = await world.readyModel(project, { name: longName(200), fileName: `${longName(200)}.ifc`, note: longName(1000), content })
  await world.device(manager, longName(100))
  await app.useSessionOf(manager)
  for (const [address, text] of [
    [addresses.projects, project.name], [addresses.project(project), model.name], [addresses.members(project), manager.username],
    [addresses.model(project, model), version.fileName], [addresses.version(project, model, version), element],
    [addresses.accounts, manager.username], [addresses.account, manager.displayName],
  ]) {
    await app.open(address)
    await expect(app.page.getByText(text).first()).toBeAttached()
    for (const size of sizes) {
      await app.page.setViewportSize(size)
      await test.step(`${address} ${size.width}`, () => expectGoodLayout(app.page))
    }
  }
})
