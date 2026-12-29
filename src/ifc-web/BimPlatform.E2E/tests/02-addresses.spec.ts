import { expect, test } from '../support/fixtures.ts'
import { addresses } from '../support/addresses.ts'
import { tourPageNames } from '../support/tour.ts'
import { button, heading } from '../pages/controls.ts'

for (const name of tourPageNames)
  test(`A6.2 A6.3 the page "${name}" opens directly and after a reload with one heading`, async ({ app, tour }) => {
    const { account, address, content, heading: title } = tour.pages[name]
    await app.openAs(account, address)
    for (const step of ['opened', 'reloaded']) {
      if (step === 'reloaded') await app.page.reload()
      await expect(app.page.getByText(content).first()).toBeVisible()
      await expect(heading(app.page)).toHaveCount(1)
      await expect(heading(app.page)).toHaveText(/\S/)
      if (title) await expect(heading(app.page)).toContainText(title)
      await app.expectPlace(address)
    }
  })

test('A6.2 A6.3 the pages without sign-in have one heading, also after a reload', async ({ app }) => {
  for (const address of [addresses.signIn, addresses.localViewer]) {
    await app.open(address)
    await app.page.reload()
    await expect(heading(app.page)).toHaveCount(1)
    await expect(heading(app.page)).toHaveText(/\S/)
    await app.expectPlace(address)
  }
})

test('A6.2 the back and forward buttons go through all pages', async ({ app, tour }) => {
  const pages = (['projects', 'project', 'model', 'version', 'members', 'account'] as const).map((name) => tour.pages[name])
  await app.useSessionOf(tour.manager)
  for (const { address, content } of pages) {
    await app.open(address)
    await expect(app.page.getByText(content).first()).toBeVisible()
  }
  for (const { address, content } of pages.slice(0, -1).reverse()) {
    await app.page.goBack()
    await app.expectPlace(address)
    await expect(app.page.getByText(content).first()).toBeVisible()
  }
  await app.page.goForward()
  await app.expectPlace(pages[1].address)
  await expect(app.page.getByText(pages[1].content).first()).toBeVisible()
})

for (const address of ['', '/', '/nonsense', '/projectsx', '/users/more', '/projects/a/b/c/d/e/f/g'])
  test(`A6.2 the unknown address "${address}" leads to the projects`, async ({ app, tour }) => {
    await app.openAs(tour.manager, address)
    await app.expectPlace(addresses.projects)
    await expect(app.page.getByText(tour.project.name).first()).toBeVisible()
  })

test('A6.2 an unknown address does not trap the back button', async ({ app, tour }) => {
  await app.openAs(tour.manager, addresses.account)
  await expect(button(app.page, 'Change password')).toBeVisible()
  await app.open('/nonsense')
  await app.expectPlace(addresses.projects)
  await app.page.goBack()
  await app.expectPlace(addresses.account)
})

test('A6.3 links lead from the projects down to the 3D view and back up', async ({ app, tour }) => {
  const { project, model, version } = tour
  const { page } = app
  /** Follows the link to an address, whatever its text is. */
  const follow = async (address: string) => {
    const links = page.getByRole('link')
    await expect.poll(() => links.evaluateAll((all, end) => all.findIndex((a) => (a as HTMLAnchorElement).href.endsWith(end)), `#${address}`),
      { message: `a link to ${address}` }).toBeGreaterThanOrEqual(0)
    await links.nth(await links.evaluateAll((all, end) => all.findIndex((a) => (a as HTMLAnchorElement).href.endsWith(end)), `#${address}`)).click()
    await app.expectPlace(address)
  }
  await app.openAs(tour.manager, addresses.projects)
  await page.getByRole('link', { name: project.name }).click()
  await app.expectPlace(addresses.project(project))
  await page.getByRole('link', { name: model.name }).click()
  await app.expectPlace(addresses.model(project, model))
  await app.action('Open').first().click()
  await app.expectPlace(addresses.version(project, model, version))
  await follow(addresses.model(project, model))
  await expect(page.getByText(version.fileName).first()).toBeVisible()
  await follow(addresses.project(project))
  await expect(page.getByText(model.name).first()).toBeVisible()
  await follow(addresses.projects)
  await app.open(addresses.members(project))
  await expect(page.getByText(tour.manager.username).first()).toBeVisible()
  await follow(addresses.projects)
})
