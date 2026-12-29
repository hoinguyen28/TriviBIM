import type { Page } from '@playwright/test'
import { expect, test } from '../support/fixtures.ts'
import type { UserItem } from '../support/api/types.ts'
import type { World } from '../support/world.ts'
import { addresses } from '../support/addresses.ts'
import { goodPassword, unique } from '../support/data/names.ts'
import { expectMessage } from '../support/checks/messages.ts'
import { button, field, itemAction, regionText } from '../pages/controls.ts'

const userOf = async (world: World, username: string) =>
  (await world.admin.get<UserItem[]>('/users')).find((user) => user.username === username)

const checked = (page: Page, label: string) => field(page, label).isChecked()

async function newAccount(page: Page, values: { username: string; displayName: string; password: string; isAdmin?: boolean }) {
  if (!await field(page, 'Display name').isVisible()) await button(page, 'New account').click()
  await field(page, 'User name').fill(values.username)
  await field(page, 'Display name').fill(values.displayName)
  await field(page, 'Password').fill(values.password)
  await field(page, 'Administrator').setChecked(values.isAdmin ?? false)
  await button(page, 'Create').click()
}

test('A6.33 the list shows user name, display name, administrator and disabled', async ({ app, tour, world }) => {
  const [normal, administrator, disabled] = [await world.account(), await world.account({ isAdmin: true }), await world.account()]
  await world.admin.put(`/users/${disabled.userId}`, { displayName: disabled.displayName, isAdmin: false, isDisabled: true })
  await app.openAs(tour.administrator, addresses.accounts)
  const looks = []
  for (const user of [normal, administrator, disabled]) {
    await expect(app.page.getByText(user.username).first()).toBeVisible()
    const region = await app.page.evaluate(([name, display]) => {
      const area = [...document.querySelectorAll<HTMLElement>('body *')]
        .filter((e) => e.innerText?.includes(name) && e.innerText.includes(display)).at(-1)!
      const marks = [...area.querySelectorAll<HTMLElement>('input,[aria-label],[title],svg,img')].map((e) =>
        `${e.getAttribute('aria-label') ?? ''}${e.getAttribute('title') ?? ''}${e.getAttribute('alt') ?? ''}${(e as HTMLInputElement).checked ?? ''}`)
      return `${area.innerText} ${marks.join(' ')}`.replaceAll(name, '').replaceAll(display, '')
    }, [user.username, user.displayName])
    looks.push(region.replace(/\s+/g, ' '))
  }
  expect(new Set(looks).size, looks.join('\n')).toBe(3)
})

test('A6.33 a new account can sign in', async ({ app, anotherApp, tour, world }) => {
  const values = { username: `new.${unique()}`, displayName: `Người mới ${unique()}`, password: goodPassword(), isAdmin: true }
  await app.openAs(tour.administrator, addresses.accounts)
  await newAccount(app.page, values)
  await expect(app.page.getByText(values.username).first()).toBeVisible()
  await expect(app.page.getByText(values.displayName).first()).toBeVisible()
  expect(await userOf(world, values.username)).toMatchObject({ displayName: values.displayName, isAdmin: true, isDisabled: false })
  const other = await anotherApp()
  await other.open(addresses.signIn)
  await other.signIn(values)
  await other.expectPlace(addresses.projects)
})

test('A6.33 an existing user name gives a message that says so', async ({ app, tour, world }) => {
  const existing = await world.account()
  const values = { username: existing.username.toUpperCase(), displayName: 'Somebody', password: goodPassword() }
  await app.openAs(tour.administrator, addresses.accounts)
  await newAccount(app.page, values)
  const message = await expectMessage(app.page, 'en', [values.username, existing.username])
  expect(message).toMatch(/exist|taken|use|already/i)
  await expect(field(app.page, 'User name')).toHaveValue(values.username)
  await expect(field(app.page, 'Display name')).toHaveValue(values.displayName)
})

test('A6.33 display name and administrator are edited', async ({ app, tour, world }) => {
  const user = await world.account()
  const displayName = `Changed ${unique()}`
  await app.openAs(tour.administrator, addresses.accounts)
  await (await itemAction(app.page, user.username, 'Edit')).click()
  await expect(field(app.page, 'Display name')).toHaveValue(user.displayName)
  expect([await checked(app.page, 'Administrator'), await checked(app.page, 'Disabled')]).toEqual([false, false])
  await field(app.page, 'Display name').fill(displayName)
  await field(app.page, 'Administrator').check()
  await button(app.page, 'Save').click()
  await expect.poll(() => regionText(app.page, [user.username, displayName])).not.toBeNull()
  expect(await userOf(world, user.username)).toMatchObject({ displayName, isAdmin: true, isDisabled: false })
})

test('A6.33 disabling an account ends its session, and it can be enabled again', async ({ app, anotherApp, tour, world }) => {
  const { account: user } = await world.member('viewer')
  const other = await anotherApp()
  await other.openAs(user, addresses.projects)
  await expect(other.signOutButton()).toBeVisible()

  await app.openAs(tour.administrator, addresses.accounts)
  for (const disabled of [true, false]) {
    await (await itemAction(app.page, user.username, 'Edit')).click()
    expect(await checked(app.page, 'Disabled')).toBe(!disabled)
    await field(app.page, 'Disabled').setChecked(disabled)
    await button(app.page, 'Save').click()
    await expect.poll(async () => (await userOf(world, user.username))!.isDisabled).toBe(disabled)
    await expect(button(app.page, 'Save')).toHaveCount(0)
    if (disabled) {
      await other.link('My account').click()
      await other.expectSignInPage()
    }
  }
})

test('A6.33 a password is reset', async ({ app, anotherApp, tour, world }) => {
  const user = await world.account()
  const password = goodPassword()
  await app.openAs(tour.administrator, addresses.accounts)
  await (await itemAction(app.page, user.username, 'Reset password')).click()
  await field(app.page, 'New password').fill('short')
  await button(app.page, 'Save').click()
  await expectMessage(app.page)
  await field(app.page, 'New password').fill(password)
  await button(app.page, 'Save').click()
  await expect(field(app.page, 'New password')).toHaveCount(0)
  const other = await anotherApp()
  await other.open(addresses.signIn)
  await other.signIn({ username: user.username, password })
  await other.expectPlace(addresses.projects)
})

test('A6.33 the last administrator gives a message that says so', async ({ startServer }) => {
  test.setTimeout(120_000)
  const { world, app } = await startServer()
  const { username } = world.adminCredentials
  await world.account()
  for (const label of ['Administrator', 'Disabled']) {
    await app.openAs(world.adminCredentials, addresses.accounts)
    await app.page.reload()
    await (await itemAction(app.page, username, 'Edit')).click()
    await field(app.page, label).setChecked(label === 'Disabled')
    await button(app.page, 'Save').click()
    expect(await expectMessage(app.page, 'en', [username])).toMatch(/administrator/i)
  }
  expect(await userOf(world, username)).toMatchObject({ isAdmin: true, isDisabled: false })
})

test('A6.33 administrators who give up their right lose the page', async ({ app, world }) => {
  const administrator = await world.account({ isAdmin: true })
  await app.openAs(administrator, addresses.accounts)
  await (await itemAction(app.page, administrator.username, 'Edit')).click()
  await field(app.page, 'Administrator').uncheck()
  await button(app.page, 'Save').click()
  await expect(app.action('New account')).toHaveCount(0)
  await app.open(addresses.projects)
  await expect(app.signOutButton()).toBeVisible()
  await expect(app.link('Accounts')).toHaveCount(0)
})

test('A6.36 the rules are shown where a user name or a password is chosen', async ({ app, tour, world }) => {
  const user = await world.account()
  await app.openAs(tour.administrator, addresses.accounts)
  await button(app.page, 'New account').click()
  await expect(field(app.page, 'Password')).toBeVisible()
  const form = await app.page.locator('body').innerText()
  expect(form, 'length of a user name').toMatch(/\b3\b[^\n]*\b64\b/)
  expect(form, 'length of a password').toMatch(/\b10\b/)
  await app.page.reload()
  await (await itemAction(app.page, user.username, 'Reset password')).click()
  await expect(field(app.page, 'New password')).toBeVisible()
  expect(await app.page.locator('body').innerText()).toMatch(/\b10\b/)
})
