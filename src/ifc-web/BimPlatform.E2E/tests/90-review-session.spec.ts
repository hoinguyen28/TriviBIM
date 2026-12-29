import { expect, test } from '../support/fixtures.ts'
import { addresses } from '../support/addresses.ts'
import { answer, problem, to } from '../support/network/hold.ts'
import { button, field, heading } from '../pages/controls.ts'

test('A6.13 a late refusal of the earlier session does not end the new session', async ({ app, world }) => {
  const { account, project } = await world.member('manager')
  const { page } = app
  await app.openAs(account, addresses.project(project))
  await app.action('New model').click()
  await field(page, 'Name').fill('Late')
  let release = () => {}
  let waiting = false
  await answer(page, to('POST', '/projects/*/models'), async (route) => {
    waiting = true
    await new Promise<void>((done) => { release = done })
    await problem(401)(route)
  })
  await button(page, 'Create').click()
  await expect.poll(() => waiting).toBe(true)
  await app.endSession()
  await app.link('My account').click()
  await app.expectSignInPage()
  await app.signIn(account)
  await app.expectPlace(addresses.account)
  await expect(button(page, 'Change password')).toBeVisible()
  const refused = page.waitForResponse((r) => r.status() === 401 && r.url().endsWith('/models'))
  release()
  await refused
  await page.waitForTimeout(500)
  expect(app.place).toBe(addresses.account)
  await expect(button(page, 'Change password')).toBeVisible()
})

test('A6.10 an address opened after a sign-out opens after the next sign-in', async ({ app, world }) => {
  const { account, project } = await world.member('manager')
  await app.openAs(account, addresses.projects)
  await app.signOutButton().click()
  await app.expectSignInPage()
  await app.open(addresses.project(project))
  await app.expectSignInPage()
  await app.signIn(account)
  await expect(app.signOutButton()).toBeVisible()
  await app.expectPlace(addresses.project(project))
})

test('A6.12 a session made in another tab counts when a page is opened in this one', async ({ app, world }) => {
  const { account, project } = await world.member('manager')
  await app.open(addresses.signIn)
  await app.expectSignInPage()
  await app.useSessionOf(account)
  await app.open(addresses.project(project))
  await expect(app.action('New model')).toBeVisible()
})

test('A6.12 A6.13 a sign-in as another account in a second window is noticed in the first', async ({ app, world }) => {
  const { account: first, project } = await world.member('manager')
  const second = await world.account()
  await world.addMember(project, second, 'viewer')
  const { page } = app
  await app.openAs(first, addresses.projects)
  await expect(page.getByText(first.displayName).first()).toBeVisible()
  await app.useSessionOf(second)
  await page.getByRole('link', { name: project.name }).click()
  await expect(heading(page)).toContainText(project.name)
  await page.waitForLoadState('networkidle')
  // What the page shows now was answered for the second account.
  await expect(page.getByText(first.displayName)).toHaveCount(0)
})

test('A6.14 the link to the accounts goes when the administrator right is taken away', async ({ app, world }) => {
  const admin = await world.account({ isAdmin: true })
  await app.openAs(admin, addresses.projects)
  await expect(app.link('Accounts')).toBeVisible()
  await world.admin.put(`/users/${admin.userId}`, { displayName: admin.displayName, isAdmin: false, isDisabled: false })
  await app.link('Accounts').click()
  await expect(app.action('New account')).toHaveCount(0)
  await expect(heading(app.page)).toHaveText(/not found/i)
  await expect(app.link('Accounts')).toHaveCount(0)
})
