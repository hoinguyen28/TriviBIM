import type { Page } from '@playwright/test'
import { expect, test } from '../support/fixtures.ts'
import type { Account, Role } from '../support/api/types.ts'
import { addresses } from '../support/addresses.ts'
import { unique } from '../support/data/names.ts'
import { expectMessage } from '../support/checks/messages.ts'
import { answer, internalError, to } from '../support/network/hold.ts'
import { button, field, regionText, setField } from '../pages/controls.ts'
import { deleteItem } from '../pages/deletion.ts'

const roleSelect = (page: Page, { username }: Account) => page.getByRole('combobox', { name: username })
const chosenRole = (page: Page, account: Account) =>
  roleSelect(page, account).evaluate((select: HTMLSelectElement) => select.selectedOptions[0].text.trim())

async function addMember(page: Page, username: string, role?: string) {
  if (!await field(page, 'User name').isVisible()) await button(page, 'Add member').click()
  await field(page, 'User name').fill(username)
  if (role) await setField(field(page, 'Role'), role)
  await button(page, 'Add').click()
}

test('A6.30 everybody in the project sees the members', async ({ app, world }) => {
  const accounts = Object.fromEntries(await Promise.all((['manager', 'checker', 'engineer', 'viewer'] as const)
    .map(async (role) => [role, await world.account()]))) as Record<Role, Account>
  const project = await world.project({ members: accounts })
  await app.openAs(accounts.viewer, addresses.members(project))
  await expect(app.page.getByText(accounts.manager.username).first()).toBeVisible()
  for (const [role, { username, displayName }] of Object.entries(accounts)) {
    const region = await regionText(app.page, [displayName, username, role[0].toUpperCase() + role.slice(1)])
    expect(region, role).not.toBeNull()
    for (const other of Object.values(accounts)) if (other.username !== username) expect(region).not.toContain(other.username)
  }
  await expect(app.page.getByRole('combobox', { name: accounts.manager.username })).toHaveCount(0)
})

test('A6.30 a manager adds a member with a role', async ({ app, world }) => {
  const { account, project } = await world.member('manager')
  const added = await world.account()
  await app.openAs(account, addresses.members(project))
  await addMember(app.page, added.username.toUpperCase(), 'Checker')
  await expect(app.page.getByText(added.displayName).first()).toBeVisible()
  await expect(roleSelect(app.page, added)).toBeVisible()
  expect(await chosenRole(app.page, added)).toBe('Checker')
  expect(await world.members(project)).toContainEqual(expect.objectContaining({ username: added.username, role: 'checker' }))
})

test('A6.30 a new role is saved when it is chosen', async ({ app, world }) => {
  const { account, project } = await world.member('manager')
  const member = await world.account()
  await world.addMember(project, member, 'viewer')
  await app.openAs(account, addresses.members(project))
  await roleSelect(app.page, member).selectOption({ label: 'Engineer' })
  await expect.poll(async () => (await world.members(project)).find((m) => m.userId === member.userId)!.role).toBe('engineer')
  await app.page.reload()
  await expect(roleSelect(app.page, member)).toBeVisible()
  expect(await chosenRole(app.page, member)).toBe('Engineer')
})

test('A6.30 a refused role shows the old role again with a message', async ({ app, world }) => {
  const { account, project } = await world.member('manager')
  const member = await world.account()
  await world.addMember(project, member, 'viewer')
  await app.openAs(account, addresses.members(project))
  const failure = await answer(app.page, to('PUT', '/projects/*/members/*'), internalError)
  await roleSelect(app.page, member).selectOption({ label: 'Checker' })
  await expectMessage(app.page)
  await expect.poll(() => chosenRole(app.page, member)).toBe('Viewer')
  failure.stop()
  await roleSelect(app.page, member).selectOption({ label: 'Checker' })
  await expect.poll(async () => (await world.members(project)).find((m) => m.userId === member.userId)!.role).toBe('checker')
  await expect.poll(() => chosenRole(app.page, member)).toBe('Checker')
})

test('A6.31 the messages for an unknown account, a member and the last manager differ', async ({ app, world }) => {
  const { account, project } = await world.member('manager')
  const member = await world.account()
  await world.addMember(project, member, 'viewer')
  await world.removeCreator(project)
  const { page } = app
  const unknown = `nobody.${unique()}`
  const names = [unknown, member.username, member.displayName, account.username, account.displayName]
  const plain = (message: string) => names.reduce((text, name) => text.replaceAll(name, ''), message)

  await app.openAs(account, addresses.members(project))
  await addMember(page, unknown)
  const messages = [plain(await expectMessage(page, 'en', names))]
  await expect(field(page, 'User name')).toHaveValue(unknown)
  await page.reload()
  await addMember(page, member.username)
  messages.push(plain(await expectMessage(page, 'en', names)))
  await page.reload()
  await roleSelect(page, account).selectOption({ label: 'Viewer' })
  messages.push(plain(await expectMessage(page, 'en', names)))
  await expect.poll(() => chosenRole(page, account)).toBe('Manager')
  await page.reload()
  await deleteItem(page, account.username, 'Remove')
  const removal = plain(await expectMessage(page, 'en', names))

  expect(new Set(messages).size, messages.join('\n')).toBe(3)
  expect(messages.slice(0, 2)).not.toContain(removal)
  expect(await world.members(project)).toHaveLength(2)
})

test('A6.32 a manager who demotes themselves loses the buttons at once', async ({ app, world }) => {
  const { account, project } = await world.member('manager')
  await world.addMember(project, await world.account(), 'manager')
  await app.openAs(account, addresses.members(project))
  await roleSelect(app.page, account).selectOption({ label: 'Viewer' })
  await expect(app.action('Add member')).toHaveCount(0)
  await expect(app.action('Remove')).toHaveCount(0)
  await expect(app.page.getByRole('combobox')).toHaveCount(0)
  await expect(app.page.getByText(account.username).first()).toBeVisible()
  await expect(app.page.getByText('Viewer').first()).toBeVisible()
})

test('A6.32 a manager who removes themselves sees the project no more', async ({ app, world }) => {
  const { account, project } = await world.member('manager')
  const other = await world.account()
  await world.addMember(project, other, 'manager')
  await app.openAs(account, addresses.members(project))
  await deleteItem(app.page, account.username, 'Remove')
  await expect(app.page.getByText(other.username)).toHaveCount(0)
  await expect(app.action('Add member')).toHaveCount(0)
  await app.open(addresses.projects)
  await expect(app.signOutButton()).toBeVisible()
  await expect(app.page.getByText(project.name)).toHaveCount(0)
})

test('A6.32 two managers who remove each other at once leave one', async ({ app, anotherApp, world }) => {
  const { account: first, project } = await world.member('manager')
  const second = await world.account()
  await world.addMember(project, second, 'manager')
  await world.removeCreator(project)
  const other = await anotherApp()
  await app.openAs(first, addresses.members(project))
  await other.openAs(second, addresses.members(project))
  await Promise.all([deleteItem(app.page, second.username, 'Remove'), deleteItem(other.page, first.username, 'Remove')])
  await expect.poll(async () => (await world.members(project)).length).toBe(1)
  const [left] = await world.members(project)
  const loser = left.userId === first.userId ? other : app
  await loser.page.reload()
  await expect(loser.page.getByRole('heading', { level: 1 })).toBeVisible()
  await expect(loser.action('Add member')).toHaveCount(0)
  await expect(loser.page.getByText(project.name)).toHaveCount(0)
})
