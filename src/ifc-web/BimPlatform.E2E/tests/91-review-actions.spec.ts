import { expect, test } from '../support/fixtures.ts'
import { addresses } from '../support/addresses.ts'
import { unique } from '../support/data/names.ts'
import { answer, countRequests, hold, noConnection, problem, to, type Matcher } from '../support/network/hold.ts'
import { alerts, button, dialog, field, itemAction } from '../pages/controls.ts'
import { askToDelete } from '../pages/deletion.ts'

/** What the button may ask for before and while it fetches the file, but not what the page itself loads. */
const download: Matcher = (request) => to('GET', '/projects/*/models/*/versions/*')(request)
  || to('GET', '/projects/*/models/*/versions/*/download')(request)

test('A6.8 "Cancel" after "Delete" does not pretend that nothing changes', async ({ app, world }) => {
  const { account, project } = await world.member('manager')
  const model = await world.model(project)
  const { page } = app
  await app.openAs(account, addresses.project(project))
  const question = await askToDelete(page, model.name)
  const slow = await hold(page, to('DELETE', '/projects/*/models/*'))
  await button(question, 'Delete').click()
  await expect.poll(() => slow.held.length).toBe(1)
  const cancel = button(question, 'Cancel')
  const pressed = await cancel.click({ timeout: 1000 }).then(() => true, () => false)
  const closed = pressed && await dialog(page).count() === 0
  slow.release()
  await page.waitForTimeout(1000)
  const left = (await world.models(project)).length
  expect({ closed, left }, 'the question was cancelled and the model is gone').not.toEqual({ closed: true, left: 0 })
})

test('A6.5 the late answer of a cancelled form leaves the next form and its text alone', async ({ app, world }) => {
  const { account, project } = await world.member('manager')
  const model = await world.model(project)
  const { page } = app
  await app.openAs(account, addresses.project(project))
  await (await itemAction(page, model.name, 'Rename')).click()
  await field(page, 'Name').fill(`Renamed ${unique()}`)
  const slow = await hold(page, to('PUT', '/projects/*/models/*'))
  await button(page, 'Save').click()
  await expect.poll(() => slow.held.length).toBe(1)
  // Not being able to cancel now would be fine as well.
  if (!await button(page, 'Cancel').click({ timeout: 1000 }).then(() => true, () => false)) return
  await app.action('New model').click()
  await field(page, 'Name').fill('Typed with care')
  const answered = page.waitForResponse((r) => r.request() === slow.held[0])
  slow.release()
  await answered
  await page.waitForTimeout(500)
  await expect(field(page, 'Name')).toHaveValue('Typed with care')
})

test('A6.6 a form that is closed and opened again does not send while the first request is on its way', async ({ app, world }) => {
  const { account, project } = await world.member('manager')
  const { page } = app
  await app.openAs(account, addresses.project(project))
  const slow = await hold(page, to('POST', '/projects/*/models'))
  for (let i = 0; i < 2; i++) {
    const again = { timeout: 1500 }
    await app.action('New model').click(again).catch(() => {})
    await field(page, 'Name').fill('Twice', again).catch(() => {})
    await button(page, 'Create').click(again).catch(() => {})
    await button(page, 'Cancel').click(again).catch(() => {})
  }
  expect(slow.held).toHaveLength(1)
})

test('A6.30 a role chosen while the last one is being saved is not lost', async ({ app, world }) => {
  const { account, project } = await world.member('manager')
  const member = await world.account()
  await world.addMember(project, member, 'viewer')
  const { page } = app
  await app.openAs(account, addresses.members(project))
  const select = page.getByRole('combobox', { name: new RegExp(member.username) })
  const slow = await hold(page, to('PUT', '/projects/*/members/*'))
  await select.selectOption({ label: 'Engineer' })
  await expect.poll(() => slow.held.length).toBe(1)
  // Either the choice is impossible for now, or it counts.
  const possible = await select.selectOption({ label: 'Checker' }, { timeout: 1000 }).then(() => true, () => false)
  const said = await alerts(page).count()
  slow.release()
  await page.waitForLoadState('networkidle')
  await page.waitForTimeout(500)
  if (!possible || said) return
  await expect(select.locator('option:checked')).toHaveText('Checker')
})

test('A6.5 A6.37 a failed download gives its message also after a refused action', async ({ app, world }) => {
  const { account, project } = await world.member('manager')
  const model = await world.model(project)
  await world.upload(project, model)
  const { page } = app
  await app.openAs(account, addresses.model(project, model))
  const refused = await answer(page, to('DELETE', '/projects/*/models/*/versions/*'), problem(403))
  await (await itemAction(page, 'Version 1', 'Delete').catch(() => app.action('Delete').first())).click()
  await button(dialog(page), 'Delete').click()
  await expect(alerts(page).first()).toBeVisible()
  await expect(dialog(page)).toHaveCount(0)
  refused.stop()
  const before = await alerts(page).allInnerTexts()
  const asked = countRequests(page, download)
  await answer(page, download, noConnection)
  await app.action('Download').first().click()
  await expect.poll(() => asked.length).toBeGreaterThan(0)
  await expect.poll(() => alerts(page).allInnerTexts(), { message: `still only: ${before}` }).not.toEqual(before)
})

test('A6.5 the message of a failed download goes when a later download works', async ({ app, world }) => {
  const { account, project } = await world.member('manager')
  const model = await world.model(project)
  await world.upload(project, model)
  const { page } = app
  await app.openAs(account, addresses.model(project, model))
  const lost = await answer(page, download, noConnection)
  await app.action('Download').first().click()
  await expect(alerts(page).first()).toBeVisible()
  lost.stop()
  const file = page.waitForEvent('download')
  await app.action('Download').first().click()
  await file
  await expect(alerts(page)).toHaveCount(0)
})
