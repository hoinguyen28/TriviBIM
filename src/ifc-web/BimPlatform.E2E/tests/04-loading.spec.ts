import type { Page } from '@playwright/test'
import type { Account } from '../support/api/types.ts'
import { expect, test } from '../support/fixtures.ts'
import { addresses } from '../support/addresses.ts'
import { expectMessage } from '../support/checks/messages.ts'
import { recordTexts } from '../support/checks/seenTexts.ts'
import { answer, everyRead, hold, internalError, noConnection, to } from '../support/network/hold.ts'
import { tourPageNames } from '../support/tour.ts'
import { button } from '../pages/controls.ts'

const saysThatItLoads = (page: Page) => page.getByText(/loading|please wait/i)
  .or(page.getByRole('progressbar')).or(page.getByRole('status', { name: /loading/i })).or(page.getByLabel(/loading/i))
  .filter({ visible: true }).first()

for (const name of tourPageNames)
  test(`A6.4 the page "${name}" says that it loads`, async ({ app, tour }) => {
    const { account, address, content } = tour.pages[name]
    await app.useSessionOf(account)
    const requests = await hold(app.page, everyRead)
    await app.open(address)
    await expect.poll(() => requests.held.length).toBeGreaterThan(0)
    await expect(saysThatItLoads(app.page)).toBeVisible()
    requests.release()
    await expect(app.page.getByText(content).first()).toBeVisible()
  })

const linesOf = (text: string) => text.split('\n').map((line) => line.trim()).filter(Boolean)

for (const name of ['projects', 'project', 'model', 'account'] as const)
  test(`A6.4 the page "${name}" never looks empty while it loads`, async ({ app, world, tour }) => {
    const newcomer = await world.account()
    const emptyProject = await world.project({ members: { manager: tour.manager } })
    const otherProject = await world.project({ members: { manager: tour.manager } })
    const emptyModel = await world.model(otherProject)
    const { address, content } = tour.pages[name]
    const [emptyAccount, emptyAddress] = {
      projects: [newcomer, addresses.projects],
      project: [tour.manager, addresses.project(emptyProject)],
      model: [tour.manager, addresses.model(otherProject, emptyModel)],
      account: [newcomer, addresses.account],
    }[name] as [Account, string]
    const { page } = app

    // The contract does not give the sentences of empty lists, so they are learned from an empty list.
    await app.openAs(emptyAccount, emptyAddress)
    await expect(app.signOutButton()).toBeVisible()
    await page.waitForLoadState('networkidle')
    await expect(saysThatItLoads(page)).toHaveCount(0)
    const empty = linesOf(await page.locator('body').innerText())

    const seen = await recordTexts(page)
    await app.useSessionOf(tour.manager)
    const requests = await hold(page, everyRead)
    await page.goto('about:blank')
    await app.open(address)
    await expect.poll(() => requests.held.length).toBeGreaterThan(0)
    await expect(saysThatItLoads(page)).toBeVisible()
    requests.release()
    await expect(page.getByText(content).first()).toBeVisible()
    await page.waitForLoadState('networkidle')

    const full = linesOf(await page.locator('body').innerText())
    const names = [newcomer.displayName, emptyProject.name, otherProject.name, emptyModel.name]
    const onlyEmpty = empty.filter((line) => !full.includes(line) && !names.some((text) => line.includes(text)))
    const shown = new Set(linesOf(seen.all()))
    expect(onlyEmpty.filter((line) => shown.has(line)), 'texts of an empty list').toEqual([])
  })

for (const name of tourPageNames)
  test(`A6.4 the page "${name}" offers to try again when loading fails`, async ({ app, tour }) => {
    const { account, address, content } = tour.pages[name]
    await app.useSessionOf(account)
    const failure = await answer(app.page, everyRead, internalError)
    await app.open(address)
    await expectMessage(app.page)
    await expect(app.page.getByText(content)).toHaveCount(0)
    await app.page.evaluate(() => { Object.assign(window, { sameDocument: true }) })

    await button(app.page, 'Try again').first().click()
    await expectMessage(app.page)
    failure.stop()
    await button(app.page, 'Try again').first().click()
    await expect(app.page.getByText(content).first()).toBeVisible()
    await expect(button(app.page, 'Try again')).toHaveCount(0)
    expect(await app.page.evaluate(() => 'sameDocument' in window), 'the page was not reloaded').toBe(true)
  })

for (const [what, address, failing] of [
  ['the list of models', 'project', '/projects/*/models'],
  ['the list of versions', 'model', '/projects/*/models/*/versions'],
  ['the list of members', 'members', '/projects/*/members'],
  ['the list of elements', 'version', '/projects/*/models/*/versions/*/content/elements'],
  ['the list of devices', 'account', '/auth/tokens'],
] as const)
  test(`A6.4 it is reported when only ${what} cannot be loaded`, async ({ app, tour }) => {
    const { account, address: place, content } = tour.pages[address]
    await app.useSessionOf(account)
    const failure = await answer(app.page, to('GET', failing), noConnection)
    await app.open(place)
    await expectMessage(app.page)
    failure.stop()
    await button(app.page, 'Try again').first().click()
    await expect(app.page.getByText(content).first()).toBeVisible()
  })
