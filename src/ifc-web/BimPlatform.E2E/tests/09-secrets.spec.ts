import type { Page } from '@playwright/test'
import { expect, test } from '../support/fixtures.ts'
import { addresses } from '../support/addresses.ts'
import { button, field } from '../pages/controls.ts'

const stored = (page: Page) => page.evaluate(() => JSON.stringify([
  ...Object.entries(localStorage), ...Object.entries(sessionStorage), document.cookie, location.href,
  JSON.stringify(history.state),
]))

test('A6.9 no password and no session is stored or written to the console', async ({ app, world }) => {
  const { account, project } = await world.member('manager')
  const newPassword = 'brand new secret 7'
  const { page } = app
  const written: string[] = []
  page.on('console', (message) => written.push(message.text()))

  await app.open(addresses.project(project))
  await app.expectSignInPage()
  await app.signIn({ username: account.username, password: 'wrong secret 123' })
  await expect(page.getByRole('alert').first()).toBeVisible()
  await app.signIn(account)
  await app.expectPlace(addresses.project(project))
  await app.open(addresses.account)
  await field(page, 'Current password').fill(account.password)
  await field(page, 'New password').fill(newPassword)
  await field(page, 'Repeat new password').fill(newPassword)
  const whileTyped = await stored(page)
  await button(page, 'Change password').click()
  await expect(page.getByRole('status').filter({ hasText: /\S/ }).first()).toBeVisible()

  const cookies = await page.context().cookies()
  const secrets = [account.password, 'wrong secret 123', newPassword, ...cookies.filter((c) => c.name.startsWith('__Host-')).map((c) => c.value)]
  expect(secrets.length, 'there is a session cookie').toBeGreaterThan(3)
  for (const place of [whileTyped, await stored(page), written.join('\n')])
    for (const secret of secrets) {
      expect(place).not.toContain(secret)
      expect(place).not.toContain(encodeURIComponent(secret))
    }
})

test('A6.9 the entries of the old application are deleted at the start', async ({ app }) => {
  await app.open(addresses.signIn)
  await expect(button(app.page, 'Sign in')).toBeVisible()
  for (const address of [addresses.signIn, addresses.localViewer]) {
    await app.page.evaluate(() => {
      for (const name of ['bim_token', 'bim_userId']) localStorage.setItem(name, 'old')
    })
    await app.open(address)
    await app.page.reload()
    await expect.poll(() => app.page.evaluate(() => [localStorage.getItem('bim_token'), localStorage.getItem('bim_userId')]))
      .toEqual([null, null])
  }
  // They must not count as a session either.
  await app.page.evaluate(() => localStorage.setItem('bim_token', 'old'))
  await app.open(addresses.projects)
  await app.expectSignInPage()
})
