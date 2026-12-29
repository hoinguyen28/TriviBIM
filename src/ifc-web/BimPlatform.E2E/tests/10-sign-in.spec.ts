import { expect, test } from '../support/fixtures.ts'
import { addresses } from '../support/addresses.ts'
import { goodPassword, unique } from '../support/data/names.ts'
import { expectMessage } from '../support/checks/messages.ts'
import { recordTexts } from '../support/checks/seenTexts.ts'
import { answer, hold, internalError, noConnection, to } from '../support/network/hold.ts'
import { tourPageNames } from '../support/tour.ts'
import { field } from '../pages/controls.ts'

test('A6.10 a sign-in leads to the projects, also with another case and the Enter key', async ({ app, world }) => {
  const { account, project } = await world.member('viewer')
  await app.open(addresses.signIn)
  await field(app.page, 'User name').fill(account.username.toUpperCase())
  await field(app.page, 'Password').fill(account.password)
  await field(app.page, 'Password').press('Enter')
  await app.expectPlace(addresses.projects)
  await expect(app.page.getByText(project.name).first()).toBeVisible()
})

test('A6.10 a password with spaces and Unicode is sent as it was typed', async ({ app, world }) => {
  const username = unique(10)
  const password = '  mật khẩu 🔑 "x"  '
  await world.admin.post('/users', { username, displayName: 'Somebody', password, isAdmin: false })
  await app.open(addresses.signIn)
  await app.signIn({ username, password })
  await app.expectPlace(addresses.projects)
})

test('A6.10 the password is not readable on the screen', async ({ app }) => {
  await app.open(addresses.signIn)
  await expect(field(app.page, 'Password')).toHaveAttribute('type', 'password')
})

for (const name of tourPageNames)
  test(`A6.10 A6.12 the page "${name}" asks for a sign-in first and opens afterwards`, async ({ app, tour }) => {
    const { account, address, content } = tour.pages[name]
    const seen = await recordTexts(app.page)
    await app.open(address)
    await app.expectSignInPage()
    for (const text of [content, 'Sign out', 'Try again', tour.project.name]) expect(seen.all()).not.toContain(text)
    await app.signIn(account)
    await app.expectPlace(address)
    await expect(app.page.getByText(content).first()).toBeVisible()
  })

test('A6.10 an unknown address leads to the projects after the sign-in', async ({ app, tour }) => {
  await app.open('/nonsense')
  await app.expectSignInPage()
  await app.signIn(tour.manager)
  await app.expectPlace(addresses.projects)
})

test('A6.10 an address outside of the application is never opened', async ({ app, tour }) => {
  const { page } = app
  await page.route((url) => !url.href.startsWith(app.server), (route) => route.fulfill({ contentType: 'text/html', body: 'outside' }))
  // The contract does not say how the wanted address is kept, so the name is learned from the application.
  await app.open(addresses.account)
  await app.expectSignInPage()
  const learned = [...new URLSearchParams(page.url().split('?')[1] ?? '').keys()]
  const names = new Set([...learned, 'returnTo', 'returnUrl', 'redirect', 'next', 'from'])
  for (const target of ['https://example.com/', '//example.com/', '/\\example.com/', 'javascript:window.injected=1', '/login']) {
    const values = new URLSearchParams([...names].map((name) => [name, target]))
    await page.context().clearCookies()
    await page.goto('about:blank')
    await app.open(`${addresses.signIn}?${values}`)
    await app.signIn(tour.manager)
    await expect(app.signOutButton()).toBeVisible()
    expect(page.url(), target).toContain(app.address)
    expect(await page.evaluate(() => 'injected' in window), target).toBe(false)
  }
})

test('A6.11 all refused sign-ins give the same message', async ({ app, world }) => {
  const [account, locked, disabled] = [await world.account(), await world.account(), await world.account()]
  for (let i = 0; i < 5; i++)
    await fetch(`${world.address}/api/v1/auth/login`, {
      method: 'POST', headers: { 'X-CSRF': '1', 'Content-Type': 'application/json' },
      body: JSON.stringify({ username: locked.username, password: 'wrong password 1' }),
    })
  await world.admin.put(`/users/${disabled.userId}`, { displayName: 'Off', isAdmin: false, isDisabled: true })

  const messages = []
  for (const credentials of [
    { username: account.username, password: goodPassword() }, { username: unique(), password: goodPassword() }, locked, disabled,
  ]) {
    await app.open(addresses.signIn)
    await app.page.reload()
    await app.signIn(credentials)
    messages.push(await expectMessage(app.page))
    await expect(field(app.page, 'User name')).toHaveValue(credentials.username)
    await app.expectPlace(addresses.signIn)
  }
  expect(new Set(messages).size, messages.join('\n')).toBe(1)
  expect(messages[0]).toMatch(/lock|block|minutes|while/i)
})

test('A6.11 a server that fails is not reported as a wrong password', async ({ app, world }) => {
  const account = await world.account()
  await app.open(addresses.signIn)
  await app.signIn({ ...account, password: goodPassword() })
  const wrong = await expectMessage(app.page)
  for (const reply of [internalError, noConnection]) {
    const failure = await answer(app.page, to('POST', '/auth/login'), reply)
    await app.page.reload()
    await app.signIn(account)
    expect(await expectMessage(app.page)).not.toBe(wrong)
    failure.stop()
  }
  await app.signIn(account)
  await app.expectPlace(addresses.projects)
})

test('A6.12 with a session the sign-in page leads to the projects', async ({ app, tour }) => {
  await app.openAs(tour.manager, addresses.signIn)
  await app.expectPlace(addresses.projects)
  await expect(app.signOutButton()).toBeVisible()
})

test('A6.12 nothing of a protected page is visible before the session is checked', async ({ app, tour }) => {
  const { page } = app
  const seen = await recordTexts(page)
  const requests = await hold(page, to('GET', '/auth/me'))
  await app.open(addresses.accounts)
  await expect.poll(() => requests.held.length).toBeGreaterThan(0)
  for (const name of ['Sign out', 'New account', 'Projects', 'My account', 'Accounts'])
    await expect(app.action(name), name).toHaveCount(0)
  requests.release()
  await app.expectSignInPage()
  for (const text of ['Sign out', 'New account', 'My account', tour.administrator.username]) expect(seen.all()).not.toContain(text)
})

test('A6.12 the local file page needs no sign-in', async ({ app }) => {
  await app.open(addresses.localViewer)
  await expect(app.page.getByRole('heading', { level: 1 })).toBeVisible()
  await app.expectPlace(addresses.localViewer)
  await expect(app.signOutButton()).toHaveCount(0)
})
