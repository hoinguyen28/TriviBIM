import { expect, test } from '../support/fixtures.ts'
import { addresses } from '../support/addresses.ts'
import { expectOnlyLanguage } from '../support/checks/language.ts'
import { checkMessage, expectMessage } from '../support/checks/messages.ts'
import { tourPageNames } from '../support/tour.ts'
import { App } from '../pages/app.ts'
import { alerts, button, field } from '../pages/controls.ts'
import { askToDelete } from '../pages/deletion.ts'

test.describe('A6.1 without a choice the browser language decides', () => {
  for (const [locale, language] of [
    ['vi-VN', 'vi'], ['vi', 'vi'], ['en-GB', 'en'], ['ja-JP', 'en'], ['fr-FR', 'en'],
  ] as const)
    test(`${locale} gives ${language}`, async ({ browser, world }) => {
      const context = await browser.newContext({ locale })
      const app = new App(await context.newPage(), world.address)
      await app.open(addresses.signIn)
      await expect(app.page.getByRole('textbox').first()).toBeVisible()
      await expectOnlyLanguage(app.page, language)
      await context.close()
    })
})

test('A6.1 the choice on the sign-in page survives a reload and the sign-in', async ({ app, world }) => {
  const { account } = await world.member('viewer')
  await app.open(addresses.signIn)
  await app.switchTo('vi')
  await expectOnlyLanguage(app.page, 'vi')
  await app.page.reload()
  await expect(app.page.getByRole('textbox').first()).toBeVisible()
  await expectOnlyLanguage(app.page, 'vi')

  await app.openAs(account, addresses.account)
  await app.page.reload()
  await expect(button(app.page, 'English')).toBeVisible()
  await app.expectLanguage('vi')
  await app.switchTo('en')
  await app.page.reload()
  await expect(app.signOutButton()).toBeVisible()
  await app.expectLanguage('en')
})

test('A6.1 the choice wins over the language of the browser', async ({ browser, world }) => {
  const context = await browser.newContext({ locale: 'vi-VN' })
  const app = new App(await context.newPage(), world.address)
  await app.open(addresses.signIn)
  await app.switchTo('en')
  await app.page.reload()
  await expect(button(app.page, 'Sign in')).toBeVisible()
  await expectOnlyLanguage(app.page, 'en')
  await context.close()
})

for (const name of tourPageNames)
  test(`A6.1 the page "${name}" speaks one language at a time`, async ({ app, tour }) => {
    const { account, address, content } = tour.pages[name]
    await app.openAs(account, address)
    await expect(app.page.getByText(content).first()).toBeVisible()
    await expectOnlyLanguage(app.page, 'en', tour.userTexts)
    await app.switchTo('vi')
    await expect(app.page.getByText(content).first()).toBeVisible()
    await expectOnlyLanguage(app.page, 'vi', tour.userTexts)
    await app.expectPlace(address)
    await app.page.reload()
    await expect(app.page.getByText(content).first()).toBeVisible()
    await expectOnlyLanguage(app.page, 'vi', tour.userTexts)
  })

test('A6.1 the page of a missing thing speaks both languages', async ({ app, tour }) => {
  await app.openAs(tour.manager, addresses.project({ id: crypto.randomUUID() }))
  await expect(app.page.getByRole('heading', { level: 1 })).toBeVisible()
  await expectOnlyLanguage(app.page, 'en', tour.userTexts)
  await app.switchTo('vi')
  await expectOnlyLanguage(app.page, 'vi', tour.userTexts)
})

test('A6.1 A6.5 a refused sign-in is explained in Vietnamese', async ({ app }) => {
  await app.open(addresses.signIn)
  await app.switchTo('vi')
  await app.page.getByRole('textbox').first().fill('nobody.here')
  await app.page.keyboard.press('Tab')
  await app.page.keyboard.type('some wrong password')
  await app.page.keyboard.press('Enter')
  await expectMessage(app.page, 'vi', ['nobody.here'])
  await expectOnlyLanguage(app.page, 'vi', () => ['nobody.here'])
})

test('A6.1 A6.5 a message that is open changes its language with the page', async ({ app, tour }) => {
  await app.openAs(tour.manager, addresses.members(tour.project))
  await app.action('Add member').click()
  await field(app.page, 'User name').fill('nobody.here')
  await button(app.page, 'Add').click()
  await expectMessage(app.page, 'en', ['nobody.here'])
  await app.switchTo('vi')
  for (const text of await alerts(app.page).allInnerTexts()) checkMessage(text, 'vi', ['nobody.here'])
  await expectOnlyLanguage(app.page, 'vi', async () => ['nobody.here', ...await tour.userTexts()])
})

test('A6.1 a refused name of a model is explained in Vietnamese', async ({ app, tour }) => {
  await app.openAs(tour.manager, addresses.project(tour.project))
  await expect(app.action('New model')).toBeVisible()
  // The Vietnamese names are not in the contract, so the button is found by its position.
  const position = await app.page.getByRole('button').evaluateAll(
    (buttons) => buttons.findIndex((b) => /^New model/.test(b.getAttribute('aria-label') ?? b.textContent!.trim())))
  await app.switchTo('vi')
  await app.page.getByRole('button').nth(position).click()
  await app.page.getByRole('textbox').last().fill(tour.model.name)
  await app.page.getByRole('textbox').last().press('Enter')
  await expectMessage(app.page, 'vi', [tour.model.name])
})

test('A6.1 A6.8 the question before deleting speaks the chosen language', async ({ app, tour }) => {
  await app.openAs(tour.manager, addresses.project(tour.project))
  await askToDelete(app.page, tour.model.name)
  await expectOnlyLanguage(app.page, 'en', tour.userTexts)
})
