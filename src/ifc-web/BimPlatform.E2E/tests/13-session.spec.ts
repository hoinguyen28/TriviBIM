import { expect, test } from '../support/fixtures.ts'
import { addresses } from '../support/addresses.ts'
import { unique } from '../support/data/names.ts'
import { expectMessage } from '../support/checks/messages.ts'
import { recordTexts } from '../support/checks/seenTexts.ts'
import { answer, everything, noConnection, to } from '../support/network/hold.ts'
import { button, field } from '../pages/controls.ts'

test('A6.13 after the end of the session the next request leads to the sign-in and back', async ({ app, world }) => {
  const { account, project } = await world.member('manager')
  await app.openAs(account, addresses.project(project))
  await app.action('New model').click()
  await app.endSession()
  await field(app.page, 'Name').fill('Too late')
  await button(app.page, 'Create').click()
  await app.expectSignInPage()
  expect(await world.models(project)).toHaveLength(0)
  await app.signIn(account)
  await app.expectPlace(addresses.project(project))
  await expect(app.action('New model')).toBeVisible()
})

test('A6.13 opening another page after the end of the session leads to the sign-in', async ({ app, tour }) => {
  await app.openAs(tour.manager, addresses.projects)
  await expect(app.page.getByText(tour.project.name).first()).toBeVisible()
  await app.endSession()
  await app.page.getByRole('link', { name: tour.project.name }).click()
  await app.expectSignInPage()
  await expect(app.page.getByText(tour.project.name)).toHaveCount(0)
})

test('A6.13 the filter of the 3D view leads to the sign-in after the end of the session', async ({ app, tour }) => {
  const { address, content } = tour.pages.version
  await app.openAs(tour.manager, address)
  await expect(app.page.getByText(content).first()).toBeVisible()
  await app.endSession()
  await field(app.page, 'Search').fill('something')
  await app.expectSignInPage()
  await app.signIn(tour.manager)
  await app.expectPlace(address)
})

test('A6.13 another account sees nothing of the earlier one', async ({ app, world }) => {
  const { account: first, project } = await world.member('manager', { description: `Text ${unique()}` })
  const { account: second, project: own } = await world.member('viewer')
  const model = await world.model(project)
  const { page } = app
  await app.openAs(first, addresses.projects)
  await page.getByRole('link', { name: project.name }).click()
  await expect(page.getByText(model.name).first()).toBeVisible()
  await app.endSession()
  await app.action('New model').click()
  await field(page, 'Name').fill('Too late')
  await button(page, 'Create').click()
  await app.expectSignInPage()

  // From here on, also for a moment, nothing of the first account may appear. No reload: the memory of the page counts.
  await page.exposeBinding('noteText', (_, text: string) => { seen.push(text) })
  const seen: string[] = []
  await page.evaluate(() => {
    const note = () => (window as unknown as { noteText(text: string): void }).noteText(document.body.innerText)
    new MutationObserver(note).observe(document.body, { subtree: true, childList: true, characterData: true, attributes: true })
  })
  await app.signIn(second)
  await expect(page.getByText(second.displayName).first()).toBeVisible()
  await app.link('Projects').first().click()
  await app.expectPlace(addresses.projects)
  await expect(page.getByText(own.name).first()).toBeVisible()
  for (const text of [first.displayName, project.name, project.description, model.name])
    expect(seen.join('\n')).not.toContain(text)
})

test('A6.14 the top bar shows the user and links for the pages', async ({ app, tour }) => {
  const { page } = app
  await app.openAs(tour.manager, addresses.account)
  await expect(page.getByText(tour.manager.displayName).first()).toBeVisible()
  await expect(app.link('Accounts')).toHaveCount(0)
  await app.link('Projects').first().click()
  await app.expectPlace(addresses.projects)
  await app.link('My account').click()
  await app.expectPlace(addresses.account)

  await app.useSessionOf(tour.administrator)
  await page.reload()
  await expect(page.getByText(tour.administrator.displayName).first()).toBeVisible()
  await app.link('Accounts').click()
  await app.expectPlace(addresses.accounts)
})

test('A6.14 signing out ends the session on the server and hides everything', async ({ app, world }) => {
  const { account, project } = await world.member('manager')
  const { page } = app
  await app.openAs(account, addresses.projects)
  await page.getByRole('link', { name: project.name }).click()
  await expect(app.action('New model')).toBeVisible()
  const cookies = (await page.context().cookies()).map(({ name, value }) => `${name}=${value}`).join('; ')
  const me = () => fetch(`${world.address}/api/v1/auth/me`, { headers: { Cookie: cookies } }).then((r) => r.status)
  expect(await me()).toBe(200)

  await app.signOutButton().click()
  await app.expectSignInPage()
  expect(await me()).toBe(401)
  const seen = await recordTexts(page)
  await page.goBack()
  await expect(button(page, 'Sign in')).toBeVisible()
  await expect(page.getByText(project.name)).toHaveCount(0)
  await page.goto('about:blank')
  await app.open(addresses.project(project))
  await app.expectSignInPage()
  expect(seen.all()).not.toContain(project.name)
})

test('A6.14 without a connection the page does not say that the user is signed out', async ({ app, tour }) => {
  const { address, content } = tour.pages.project
  await app.useSessionOf(tour.manager)
  const failure = await answer(app.page, everything, noConnection)
  await app.open(address)
  await expectMessage(app.page)
  await expect(button(app.page, 'Sign in')).toHaveCount(0)
  await app.expectPlace(address)
  failure.stop()
  await button(app.page, 'Try again').first().click()
  await expect(app.page.getByText(content).first()).toBeVisible()
})

test('A6.14 a failed sign-out gives a message and the session goes on', async ({ app, tour }) => {
  await app.openAs(tour.manager, addresses.projects)
  await expect(app.signOutButton()).toBeVisible()
  const failure = await answer(app.page, to('POST', '/auth/logout'), noConnection)
  await app.signOutButton().click()
  await expectMessage(app.page)
  await expect(button(app.page, 'Sign in')).toHaveCount(0)
  failure.stop()
  await app.signOutButton().click()
  await app.expectSignInPage()
})

test('A6.14 a server that is stopped and started again keeps the user signed in', async ({ startServer }) => {
  test.setTimeout(120_000)
  const { server, world, app } = await startServer()
  const { account, project } = await world.member('manager')
  await app.openAs(account, addresses.projects)
  await expect(app.page.getByText(project.name).first()).toBeVisible()
  await server.stop()
  await app.link('My account').click()
  await expectMessage(app.page)
  await expect(button(app.page, 'Sign in')).toHaveCount(0)
  await server.resume()
  await button(app.page, 'Try again').first().click()
  await expect(button(app.page, 'Change password')).toBeVisible()
})
