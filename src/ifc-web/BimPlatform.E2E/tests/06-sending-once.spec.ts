import type { Locator, Page } from '@playwright/test'
import { expect, test } from '../support/fixtures.ts'
import type { World } from '../support/world.ts'
import type { Account, Model, Project, Version } from '../support/api/types.ts'
import { addresses } from '../support/addresses.ts'
import { smallIfc } from '../support/data/ifc.ts'
import { unique } from '../support/data/names.ts'
import { hold, to, type Matcher } from '../support/network/hold.ts'
import { button, field } from '../pages/controls.ts'
import { askToDelete, type Removal } from '../pages/deletion.ts'
import { VersionForm } from '../pages/versionForm.ts'

interface Scene { manager: Account; member: Account; project: Project; model: Model; version: Version }

async function createScene(world: World): Promise<Scene> {
  const manager = await world.account({ isAdmin: true })
  const member = await world.account()
  const project = await world.project({ members: { manager, viewer: member } })
  const model = await world.model(project)
  return { manager, member, project, model, version: await world.upload(project, model) }
}

/** Presses as an impatient person does and counts what reaches the network. */
async function expectSentOnce(page: Page, send: Locator, request: Matcher, enterIn?: Locator) {
  const requests = await hold(page, request)
  await send.dblclick()
  await expect.poll(() => requests.held.length).toBeGreaterThan(0)
  // The button may be disabled, renamed or gone by now, and each of these is fine.
  const impatient = { timeout: 500, force: true }
  await send.click(impatient).catch(() => {})
  await enterIn?.press('Enter', { timeout: 500 }).catch(() => {})
  const answered = page.waitForResponse((response) => response.request() === requests.held[0])
  requests.release()
  await answered
  expect(requests.held).toHaveLength(1)
}

const type = async (page: Page, values: Record<string, string>) => {
  for (const [label, value] of Object.entries(values)) await field(page, label).fill(value)
}

for (const { name, address, open, values, send, request } of [
  { name: 'New project', address: () => addresses.projects, open: 'New project', values: { Name: `Once ${unique()}` }, send: 'Create', request: to('POST', '/projects') },
  { name: 'New model', address: (s: Scene) => addresses.project(s.project), open: 'New model', values: { Name: 'Once' }, send: 'Create', request: to('POST', '/projects/*/models') },
  { name: 'New account', address: () => addresses.accounts, open: 'New account', values: { 'User name': unique(12), 'Display name': 'Once', Password: 'once and only 1' }, send: 'Create', request: to('POST', '/users') },
])
  test(`A6.6 "${name}" is sent once`, async ({ app, world }) => {
    const scene = await createScene(world)
    await app.openAs(scene.manager, address(scene))
    await app.action(open).first().click()
    await type(app.page, values)
    await expectSentOnce(app.page, button(app.page, send), request, field(app.page, Object.keys(values)[0]))
  })

test('A6.6 a sign-in is sent once', async ({ app, world }) => {
  const account = await world.account()
  await app.open(addresses.signIn)
  await type(app.page, { 'User name': account.username, Password: account.password })
  await expectSentOnce(app.page, button(app.page, 'Sign in'), to('POST', '/auth/login'), field(app.page, 'Password'))
  await app.expectPlace(addresses.projects)
})

test('A6.6 a new member is sent once', async ({ app, world }) => {
  const { manager, project } = await createScene(world)
  const added = await world.account()
  await app.openAs(manager, addresses.members(project))
  await app.action('Add member').click()
  await type(app.page, { 'User name': added.username })
  await expectSentOnce(app.page, button(app.page, 'Add'), to('POST', '/projects/*/members'), field(app.page, 'User name'))
})

test('A6.6 a password change is sent once', async ({ app, world }) => {
  const account = await world.account()
  await app.openAs(account, addresses.account)
  await type(app.page, { 'Current password': account.password, 'New password': 'once and only 1', 'Repeat new password': 'once and only 1' })
  await expectSentOnce(app.page, button(app.page, 'Change password'), to('POST', '/auth/change-password'), field(app.page, 'Repeat new password'))
})

test('A6.6 an upload is sent once', async ({ app, world }) => {
  const { manager, project, model } = await createScene(world)
  await app.openAs(manager, addresses.model(project, model))
  const form = new VersionForm(app.page)
  await form.open()
  await form.fill({ name: 'once.ifc', content: smallIfc() }, 'Once')
  await expectSentOnce(app.page, button(app.page, 'Upload'), to('POST', '/projects/*/models/*/versions'), field(app.page, 'Note'))
  await expect.poll(async () => (await world.versions(project, model)).map((v) => v.number)).toEqual([2, 1])
})

for (const { name, address, item, removal, request } of [
  { name: 'a project', address: () => addresses.projects, item: (s: Scene) => s.project.name, removal: 'Delete', request: to('DELETE', '/projects/*') },
  { name: 'a model', address: (s: Scene) => addresses.project(s.project), item: (s: Scene) => s.model.name, removal: 'Delete', request: to('DELETE', '/projects/*/models/*') },
  { name: 'a version', address: (s: Scene) => addresses.model(s.project, s.model), item: (s: Scene) => s.version.fileName, removal: 'Delete', request: to('DELETE', '/projects/*/models/*/versions/*') },
  { name: 'a member', address: (s: Scene) => addresses.members(s.project), item: (s: Scene) => s.member.username, removal: 'Remove', request: to('DELETE', '/projects/*/members/*') },
] as const)
  test(`A6.6 deleting ${name} is sent once`, async ({ app, world }) => {
    const scene = await createScene(world)
    await app.openAs(scene.manager, address(scene))
    const question = await askToDelete(app.page, item(scene), removal as Removal)
    await expectSentOnce(app.page, button(question, removal), request)
  })
