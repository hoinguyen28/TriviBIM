import { expect, test } from '../support/fixtures.ts'
import { addresses } from '../support/addresses.ts'
import { oneBox } from '../support/data/ifc.ts'
import { unique } from '../support/data/names.ts'
import { watchBrowser } from '../support/checks/browserReports.ts'
import { answer, everyRead, noConnection } from '../support/network/hold.ts'
import { tourPageNames } from '../support/tour.ts'
import { button, field, itemAction } from '../pages/controls.ts'
import { deleteItem } from '../pages/deletion.ts'
import { ModelView } from '../pages/modelView.ts'
import { VersionForm } from '../pages/versionForm.ts'

for (const name of tourPageNames)
  test(`A6.40 the page "${name}" causes no error and uses no other host`, async ({ app, tour }) => {
    const { account, address, content } = tour.pages[name]
    const reports = await watchBrowser(app.page, app.server)
    await app.openAs(account, address)
    await expect(app.page.getByText(content).first()).toBeVisible()
    if (name === 'version') {
      await new ModelView(app.page).waitUntilShown()
      await app.page.getByText(content, { exact: true }).first().click()
    }
    await app.switchTo('vi')
    await app.page.waitForLoadState('networkidle')
    expect(reports).toEqual([])
  })

test('A6.40 a normal day of work causes no error and uses no other host', async ({ app, world }) => {
  const { account, project } = await world.member('manager')
  const { page } = app
  const reports = await watchBrowser(page, app.server)
  const [model, renamed, fileName] = [`Model ${unique()}`, `Renamed ${unique()}`, `${unique()}.ifc`]
  await app.open(addresses.projects)
  await app.signIn(account)
  await page.getByRole('link', { name: project.name }).click()
  await app.action('New model').click()
  await field(page, 'Name').fill(model)
  await button(page, 'Create').click()
  await (await itemAction(page, model, 'Rename')).click()
  await field(page, 'Name').fill(renamed)
  await button(page, 'Save').click()
  await page.getByRole('link', { name: renamed }).click()
  await new VersionForm(page).upload({ name: fileName, content: oneBox('Wall') })
  await expect(page.getByText('Ready').first()).toBeVisible({ timeout: 20_000 })
  await (await itemAction(page, fileName, 'Open')).click()
  await new ModelView(page).waitUntilShown()
  await page.goBack()
  await deleteItem(page, fileName)
  await expect(page.getByText(fileName)).toHaveCount(0)
  await app.signOutButton().click()
  await app.expectSignInPage()
  expect(reports).toEqual([])
})

test('A6.40 leaving the 3D view while it loads causes no error', async ({ app, tour }) => {
  const reports = await watchBrowser(app.page, app.server)
  await app.openAs(tour.manager, tour.pages.version.address)
  for (let i = 0; i < 3; i++) {
    await expect(app.page.getByText(tour.pages.version.content).first()).toBeVisible()
    await app.open(addresses.projects)
    await expect(app.page.getByText(tour.project.name).first()).toBeVisible()
    await app.page.goBack()
  }
  await new ModelView(app.page).waitUntilShown()
  expect(reports).toEqual([])
})

test('A6.40 a lost connection causes no unhandled error', async ({ app, tour }) => {
  const errors: string[] = []
  app.page.on('pageerror', (error) => errors.push(error.message))
  await app.useSessionOf(tour.manager)
  await answer(app.page, everyRead, noConnection)
  for (const { address, account } of Object.values(tour.pages)) {
    if (account !== tour.manager) continue
    await app.open(address)
    await expect(button(app.page, 'Try again').first()).toBeVisible()
  }
  expect(errors).toEqual([])
})

test('A6.40 the content security policy still blocks scripts in the page and other hosts', async ({ app }) => {
  const reports = await watchBrowser(app.page, app.server)
  await app.page.route((url) => url.host === 'example.com', (route) => route.abort())
  await app.open(addresses.signIn)
  await app.expectSignInPage()
  await app.page.evaluate(async () => {
    const script = document.createElement('script')
    script.textContent = 'window.injected = 1'
    document.head.append(script)
    const foreign = document.createElement('script')
    foreign.src = 'https://example.com/x.js'
    document.head.append(foreign)
    await fetch('https://example.com/data').catch(() => {})
  })
  await expect.poll(() => reports.filter((text) => text.startsWith('policy')).length).toBeGreaterThanOrEqual(3)
  expect(await app.page.evaluate(() => 'injected' in window)).toBe(false)
  // Later, because the browser lets the test itself make code out of text.
  await app.page.evaluate(() => new Promise<void>((done) => requestAnimationFrame(() => {
    setTimeout('window.fromText = 1')
    setTimeout(done, 50)
  })))
  expect(await app.page.evaluate(() => 'fromText' in window), 'text is run as code').toBe(false)
})
