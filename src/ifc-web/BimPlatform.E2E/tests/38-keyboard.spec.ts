import { expect, test } from '../support/fixtures.ts'
import { addresses } from '../support/addresses.ts'
import { unique } from '../support/data/names.ts'
import { expectFocused, expectFocusStaysIn, tabTo, walkWithTab } from '../support/checks/focus.ts'
import { pageStates } from '../support/pageStates.ts'
import { button, dialog, field, itemAction } from '../pages/controls.ts'

for (const { name, show } of pageStates)
  test(`A6.38 keyboard: ${name} is reached with Tab, and the focus is visible`, async ({ app, tour }) => {
    await show(app, tour)
    await app.page.waitForLoadState('networkidle')
    const { missed, invisible } = await walkWithTab(app.page)
    expect(missed, 'controls that Tab does not reach').toEqual([])
    expect(invisible, 'controls that do not show the focus').toEqual([])
  })

test('A6.38 keyboard: from the sign-in to a new model and a new language', async ({ app, world }) => {
  const { account, project } = await world.member('engineer')
  const { page } = app
  const name = `Keyboard ${unique()}`
  await app.open(addresses.signIn)
  await expect(button(page, 'Sign in')).toBeVisible()
  await tabTo(page, field(page, 'User name'))
  await page.keyboard.type(account.username)
  await tabTo(page, field(page, 'Password'))
  await page.keyboard.type(account.password)
  await tabTo(page, button(page, 'Sign in'))
  await page.keyboard.press('Enter')
  await tabTo(page, page.getByRole('link', { name: project.name }))
  await page.keyboard.press('Enter')
  await tabTo(page, app.action('New model'))
  await page.keyboard.press('Space')
  await tabTo(page, field(page, 'Name'))
  await page.keyboard.type(name)
  await page.keyboard.press('Enter')
  await expect(page.getByRole('link', { name })).toBeVisible()
  await tabTo(page, button(page, 'Tiếng Việt'))
  await page.keyboard.press('Enter')
  await app.expectLanguage('vi')
})

test('A6.38 keyboard: the question before deleting holds the focus and gives it back', async ({ app, tour }) => {
  const { page } = app
  await app.openAs(tour.manager, addresses.project(tour.project))
  const opener = await itemAction(page, tour.model.name, 'Delete')
  await tabTo(page, opener)
  await page.keyboard.press('Enter')
  await expectFocusStaysIn(page, dialog(page))
  await page.keyboard.press('Escape')
  await expect(dialog(page)).toHaveCount(0)
  await expectFocused(opener)

  await page.keyboard.press('Enter')
  await tabTo(page, button(dialog(page), 'Cancel'))
  await page.keyboard.press('Enter')
  await expect(dialog(page)).toHaveCount(0)
  await expectFocused(opener)
})

for (const [open, address, account] of [
  ['New model', 'project', 'manager'], ['Add member', 'members', 'manager'], ['Upload version', 'model', 'manager'],
  ['New account', 'accounts', 'administrator'],
] as const)
  test(`A6.38 keyboard: if "${open}" opens a dialog, it holds the focus and gives it back`, async ({ app, tour }) => {
    const { page } = app
    await app.openAs(tour[account], tour.pages[address].address)
    const opener = app.action(open).first()
    await tabTo(page, opener)
    await page.keyboard.press('Enter')
    await expect(page.getByRole('textbox').last()).toBeVisible()
    if (await dialog(page).count() === 0) return
    await expectFocusStaysIn(page, dialog(page))
    await page.keyboard.press('Escape')
    await expect(dialog(page)).toHaveCount(0)
    await expectFocused(opener)
  })

test('A6.38 keyboard: an element of the 3D view is selected', async ({ app, tour }) => {
  const { page } = app
  const { address, content } = tour.pages.version
  await app.openAs(tour.manager, address)
  const element = page.getByText(content, { exact: true }).first()
  await expect(element).toBeVisible()
  const holdsElement = () => page.evaluate((text) => {
    const focused = document.activeElement
    return !!focused && focused !== document.body && focused.textContent!.includes(text)
  }, content)
  for (let i = 0; i < 120 && !await holdsElement(); i++) await page.keyboard.press('Tab')
  expect(await holdsElement(), 'Tab reaches the element').toBe(true)
  await page.keyboard.press('Enter')
  await expect(page.getByText(tour.propertyValue).first()).toBeVisible()
})
