import { expect, test } from '../support/fixtures.ts'
import type { World } from '../support/world.ts'
import type { Account, Model, Project, Role, Version } from '../support/api/types.ts'
import { addresses } from '../support/addresses.ts'
import { smallIfc } from '../support/data/ifc.ts'
import { expectMessage } from '../support/checks/messages.ts'
import type { App } from '../pages/app.ts'
import { button, field, itemAction } from '../pages/controls.ts'
import { VersionForm } from '../pages/versionForm.ts'

type Actor = Role | 'administrator'
interface Scene { account: Account; project: Project; model: Model; version: Version }

const everybody: Actor[] = ['manager', 'checker', 'engineer', 'viewer', 'administrator']
const managers: Actor[] = ['manager', 'administrator']
const uploaders: Actor[] = ['manager', 'engineer', 'administrator']

/** Who sees which button (A3.2, A4.1). An administrator who is no member has the rights of a manager (A3.5). */
const table: { page: string; address: (scene: Scene) => string; content: (scene: Scene) => string; buttons: Record<string, Actor[]> }[] = [
  {
    page: 'projects', address: () => addresses.projects, content: (s) => s.project.name,
    buttons: { 'New project': ['administrator'], Edit: managers, Delete: managers },
  },
  {
    page: 'project', address: (s) => addresses.project(s.project), content: (s) => s.model.name,
    buttons: { 'New model': uploaders, Rename: managers, Delete: managers },
  },
  {
    page: 'model', address: (s) => addresses.model(s.project, s.model), content: (s) => s.version.fileName,
    buttons: { 'Upload version': uploaders, Delete: managers, Download: everybody, Open: everybody },
  },
  {
    page: 'members', address: (s) => addresses.members(s.project), content: () => 'first.admin',
    buttons: { 'Add member': managers, Remove: managers },
  },
]

async function createScene(world: World, actor: Actor): Promise<Scene> {
  const account = await world.account({ isAdmin: actor === 'administrator' })
  const project = await world.project({ members: actor === 'administrator' ? {} : { [actor]: account } })
  return { account, project, ...await world.readyModel(project) }
}

for (const actor of everybody)
  test(`A6.37 ${actor}: exactly the allowed buttons are visible`, async ({ app, world }) => {
    const scene = await createScene(world, actor)
    await app.useSessionOf(scene.account)
    for (const { page, address, content, buttons } of table) {
      await app.open(address(scene))
      await expect(app.page.getByText(content(scene)).first()).toBeVisible()
      await app.page.waitForLoadState('networkidle')
      for (const [name, allowed] of Object.entries(buttons)) {
        const found = app.action(name)
        if (allowed.includes(actor)) await expect(found.first(), `${name} on ${page}`).toBeVisible()
        else await expect(found, `${name} on ${page}`).toHaveCount(0)
      }
      await expect(app.page.getByRole('combobox', { name: 'first.admin' }))
        .toHaveCount(page === 'members' && managers.includes(actor) ? 1 : 0)
    }
  })

const loses = async (app: App, names: string[]) => {
  for (const name of names) await expect(app.action(name), name).toHaveCount(0)
}

test('A6.37 a manager who became a viewer gets a message and loses the buttons', async ({ app, world }) => {
  const { account, project, model } = await createScene(world, 'manager')
  await app.openAs(account, addresses.project(project))
  await (await itemAction(app.page, model.name, 'Rename')).click()
  await world.changeRole(project, account, 'viewer')
  await field(app.page, 'Name').fill('Not allowed')
  await button(app.page, 'Save').click()
  await expectMessage(app.page)
  await loses(app, ['New model', 'Rename', 'Delete'])
  await expect(app.page.getByText(model.name).first()).toBeVisible()
  expect((await world.models(project))[0].name).toBe(model.name)
})

test('A6.37 an engineer who became a checker cannot upload any more', async ({ app, world }) => {
  const { account, project, model, version } = await createScene(world, 'engineer')
  await app.openAs(account, addresses.model(project, model))
  const form = new VersionForm(app.page)
  await form.open()
  await world.changeRole(project, account, 'checker')
  await form.fill({ name: 'late.ifc', content: smallIfc() })
  await form.send()
  await expectMessage(app.page)
  await loses(app, ['Upload version'])
  await expect(app.page.getByText(version.fileName).first()).toBeVisible()
  expect(await world.versions(project, model)).toHaveLength(1)
})

test('A6.37 a manager who became an engineer keeps the buttons of an engineer', async ({ app, world }) => {
  const { account, project, model } = await createScene(world, 'manager')
  await app.openAs(account, addresses.project(project))
  await (await itemAction(app.page, model.name, 'Delete')).click()
  await world.changeRole(project, account, 'engineer')
  await button(app.page.getByRole('dialog').or(app.page.getByRole('alertdialog')), 'Delete').click()
  await expectMessage(app.page)
  await loses(app, ['Rename', 'Delete'])
  await expect(app.action('New model')).toBeVisible()
  await expect(app.page.getByText(model.name).first()).toBeVisible()
})

test('A6.37 a former manager on the page of the members loses the buttons there', async ({ app, world }) => {
  const { account, project } = await createScene(world, 'manager')
  await app.openAs(account, addresses.members(project))
  await expect(app.action('Add member')).toBeVisible()
  await world.changeRole(project, account, 'checker')
  await app.page.getByRole('combobox', { name: 'first.admin' }).selectOption({ label: 'Viewer' })
  await expectMessage(app.page)
  await loses(app, ['Add member', 'Remove'])
  await expect(app.page.getByRole('combobox', { name: 'first.admin' })).toHaveCount(0)
})

test('A6.37 somebody who was removed keeps no button', async ({ app, world }) => {
  const { account, project, model } = await createScene(world, 'engineer')
  await app.openAs(account, addresses.project(project))
  await app.action('New model').click()
  await field(app.page, 'Name').fill('Not allowed')
  await world.removeMember(project, account)
  await button(app.page, 'Create').click()
  await loses(app, ['New model', 'Create'])
  await expect(app.page.getByText(/not found|no longer|not allowed|right/i).first()).toBeVisible()
  expect((await world.models(project)).map((m) => m.name)).toEqual([model.name])
})
