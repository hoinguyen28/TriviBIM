import { expect, test } from '../support/fixtures.ts'
import { addresses } from '../support/addresses.ts'
import { unreadableIfc } from '../support/data/ifc.ts'
import { unique } from '../support/data/names.ts'
import { foreignTexts } from '../support/checks/language.ts'
import { countRequests, everything } from '../support/network/hold.ts'
import { pretendStatus } from '../support/network/versionStatus.ts'
import { regionText } from '../pages/controls.ts'

const statusTexts = { Uploaded: 'Waiting', Parsing: 'Reading', Parsed: 'Ready', Failed: 'Failed' } as const

for (const place of ['project', 'model'] as const) {
  test(`A6.22 the status changes by itself on the page of the ${place}`, async ({ app, world }) => {
    const { account, project } = await world.member('viewer')
    const { model, version } = await world.readyModel(project)
    const status = await pretendStatus(app.page, version, 'Uploaded')
    const item = place === 'project' ? model.name : version.fileName
    const shows = (text: string) => expect.poll(() => regionText(app.page, [item, text]), { message: text, timeout: 10_000 }).not.toBeNull()

    await app.openAs(account, place === 'project' ? addresses.project(project) : addresses.model(project, model))
    await shows(statusTexts.Uploaded)
    await app.page.evaluate(() => { Object.assign(window, { sameDocument: true }) })
    for (const next of ['Parsing', 'Parsed'] as const) {
      status.set(next)
      await shows(statusTexts[next])
    }
    expect(await app.page.evaluate(() => 'sameDocument' in window), 'no reload').toBe(true)
  })

  test(`A6.22 the page of the ${place} asks again only while something is waiting`, async ({ app, world }) => {
    const { account, project } = await world.member('viewer')
    const { model, version } = await world.readyModel(project)
    const { page } = app
    await page.clock.install()
    const status = await pretendStatus(page, version, 'Parsing')
    await app.openAs(account, place === 'project' ? addresses.project(project) : addresses.model(project, model))
    const item = place === 'project' ? model.name : version.fileName
    const shows = (text: string) => expect.poll(async () => {
      await page.clock.runFor(1_000)
      return regionText(page, [item, text])
    }, { message: text }).not.toBeNull()

    await shows(statusTexts.Parsing)
    const requests = countRequests(page, everything)
    await page.clock.runFor(10_000)
    await expect.poll(() => requests.length, { message: 'asks while reading' }).toBeGreaterThan(0)

    status.set('Parsed')
    await shows(statusTexts.Parsed)
    // One request may have been on its way when the last answer came.
    await page.clock.runFor(10_000)
    await page.waitForLoadState('networkidle')
    const before = requests.length
    for (let i = 0; i < 6; i++) await page.clock.runFor(20_000)
    await page.evaluate(() => fetch('/health'))
    expect(requests.length, 'requests when nothing is waiting').toBe(before)
  })
}

test('A6.22 asking again stops when the page is left', async ({ app, world }) => {
  const { account, project } = await world.member('viewer')
  const { model, version } = await world.readyModel(project)
  const { page } = app
  await page.clock.install()
  await pretendStatus(page, version, 'Parsing')
  await app.openAs(account, addresses.model(project, model))
  await expect.poll(async () => { await page.clock.runFor(500); return page.getByText('Reading').count() }).toBeGreaterThan(0)
  await app.link('My account').click()
  await expect.poll(async () => { await page.clock.runFor(500); return page.getByRole('button', { name: 'Change password', exact: true }).count() }).toBe(1)
  await page.clock.runFor(10_000)
  const requests = countRequests(page, (request) => request.url().includes(project.id))
  for (let i = 0; i < 6; i++) await page.clock.runFor(10_000)
  await page.evaluate(() => fetch('/health'))
  expect(requests).toHaveLength(0)
})

test('A6.22 a failed version shows the text of the server and a sentence in the chosen language', async ({ app, world }) => {
  const { account, project } = await world.member('viewer')
  const model = await world.model(project)
  const fileName = `${unique()}.ifc`
  const { parseErrorMessage } = await world.readVersion(project, model, { content: unreadableIfc(), fileName, status: 'Failed' })
  await app.openAs(account, addresses.model(project, model))
  await expect(app.page.getByText(parseErrorMessage!).first()).toBeVisible()
  const english = (await regionText(app.page, [fileName, 'Failed', parseErrorMessage!]))!
  await app.switchTo('vi')
  await expect(app.page.getByText(parseErrorMessage!).first()).toBeVisible()
  const vietnamese = (await regionText(app.page, [fileName, parseErrorMessage!]))!

  const sentences = (text: string) => text.replace(parseErrorMessage!, '\n').split(/\n|\t/).filter((line) => /\S+\s+\S+\s+\S+/.test(line) && !/\d{1,2}[:.]\d{2}/.test(line))
  expect(sentences(english), 'an English sentence').not.toHaveLength(0)
  expect(sentences(vietnamese), 'a Vietnamese sentence').not.toHaveLength(0)
  expect(foreignTexts(sentences(vietnamese), 'vi', [fileName, account.displayName, 'first.admin'])).toEqual([])
})

test('A6.22 A6.7 the text of the server is shown as text', async ({ app, world }) => {
  const { account, project } = await world.member('viewer')
  const { model, version } = await world.readyModel(project)
  const message = '<img src=x onerror="window.injected=1"> could not be read'
  await pretendStatus(app.page, version, 'Failed', message)
  await app.openAs(account, addresses.model(project, model))
  await expect(app.page.getByText(message).first()).toBeVisible()
  expect(await app.page.evaluate(() => 'injected' in window)).toBe(false)
})
