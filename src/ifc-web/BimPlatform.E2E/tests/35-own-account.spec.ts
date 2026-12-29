import type { Page } from '@playwright/test'
import { expect, test } from '../support/fixtures.ts'
import type { Device } from '../support/api/types.ts'
import { addresses } from '../support/addresses.ts'
import { goodPassword, unique } from '../support/data/names.ts'
import { checkMessage, expectMessage } from '../support/checks/messages.ts'
import { countRequests, to } from '../support/network/hold.ts'
import { button, field, regionText } from '../pages/controls.ts'
import { deleteItem } from '../pages/deletion.ts'

async function change(page: Page, current: string, next: string, repeated = next) {
  await field(page, 'Current password').fill(current)
  await field(page, 'New password').fill(next)
  await field(page, 'Repeat new password').fill(repeated)
  await button(page, 'Change password').click()
}

test('A6.35 a new password works, the session goes on, and other sessions end', async ({ app, anotherApp, world }) => {
  const account = await world.account()
  const password = goodPassword()
  const deviceName = `Laptop ${unique()}`
  await world.device(account, deviceName)
  const other = await anotherApp()
  await other.openAs(account, addresses.projects)
  await expect(other.signOutButton()).toBeVisible()

  await app.openAs(account, addresses.account)
  await expect(app.page.getByText(deviceName).first()).toBeVisible()
  await change(app.page, account.password, password)
  const done = app.page.getByRole('status').filter({ hasText: /\S/ }).first()
  await expect(done).toBeVisible()
  checkMessage(await done.innerText())
  await expect(done).toContainText(/device|session|signed out/i)
  // The tokens are gone with the other sessions, and the list must not claim something else.
  await expect(app.page.getByText(deviceName)).toHaveCount(0)
  await app.link('Projects').first().click()
  await app.expectPlace(addresses.projects)
  await expect(app.signOutButton()).toBeVisible()

  await other.link('My account').click()
  await other.expectSignInPage()
  await other.signIn({ username: account.username, password })
  await other.expectPlace(addresses.account)
})

test('A6.35 two different new passwords are not sent', async ({ app, world }) => {
  const account = await world.account()
  await app.openAs(account, addresses.account)
  const sent = countRequests(app.page, to('POST', '/auth/change-password'))
  await change(app.page, account.password, goodPassword(), goodPassword())
  await expectMessage(app.page)
  expect(sent).toHaveLength(0)
  await world.as(account)
})

test('A6.35 A6.5 a wrong current password is named, and a weak new one is refused', async ({ app, world }) => {
  const account = await world.account()
  await app.openAs(account, addresses.account)
  await change(app.page, goodPassword(), goodPassword())
  const wrong = await expectMessage(app.page)
  const marked = await field(app.page, 'Current password').getAttribute('aria-invalid') === 'true'
  expect(marked || /current password/i.test(wrong)).toBe(true)
  await change(app.page, account.password, 'short')
  await expect.poll(() => expectMessage(app.page)).not.toBe(wrong)
  await expect(app.page.getByRole('status').filter({ hasText: /signed out/i })).toHaveCount(0)
  await world.as(account)
})

test('A6.35 the devices are listed with creation and end, and a removed one stops working', async ({ app, world }) => {
  const account = await world.account()
  const [name, other] = [`Laptop ${unique()}`, `Tablet ${unique()}`]
  const { token } = await world.device(account, name)
  await world.device(account, other)
  const [device] = await (await world.as(account)).get<Device[]>('/auth/tokens')
  const me = () => fetch(`${world.address}/api/v1/auth/me`, { headers: { Authorization: `Bearer ${token}` } }).then((r) => r.status)
  expect(await me()).toBe(200)

  await app.openAs(account, addresses.account)
  await expect(app.page.getByText(name).first()).toBeVisible()
  const region = await regionText(app.page, [name, String(new Date(device.expiresAt).getFullYear())])
  expect(region, 'the end is shown').not.toBeNull()
  expect(region).not.toContain(other)
  const dates = region!.match(/\d{1,4}[/.-]\d{1,2}[/.-]\d{1,4}|\w{3,9}\.? \d{1,2}, \d{4}|\d{1,2} \w{3,9}\.? \d{4}/g) ?? []
  expect(new Set(dates).size, `two dates in "${region}"`).toBeGreaterThanOrEqual(2)

  await deleteItem(app.page, name, 'Remove')
  await expect(app.page.getByText(name)).toHaveCount(0)
  expect(await me()).toBe(401)
})

test('A6.36 the rules of a password are shown at the new password', async ({ app, tour }) => {
  await app.openAs(tour.manager, addresses.account)
  await expect(field(app.page, 'New password')).toBeVisible()
  expect(await app.page.locator('body').innerText()).toMatch(/\b10\b/)
})
