import type { Page } from '@playwright/test'
import { expect, test } from '../support/fixtures.ts'
import { addresses } from '../support/addresses.ts'
import { smallIfc } from '../support/data/ifc.ts'
import { unique } from '../support/data/names.ts'
import { expectMessage } from '../support/checks/messages.ts'
import { answer, internalError, noConnection, problem, to, type Matcher } from '../support/network/hold.ts'
import type { Tour } from '../support/tour.ts'
import { actions, alerts, button, field } from '../pages/controls.ts'

interface Form {
  name: string
  page: keyof Tour['pages']
  open?: string
  fields: Record<string, string>
  send: string
  request: Matcher
  /** The name of the first field in the API. */
  key: string
}

const forms: Form[] = [
  { name: 'New project', page: 'accounts', open: 'New project', fields: { Name: 'Typed name', Description: 'Typed text' }, send: 'Create', request: to('POST', '/projects'), key: 'name' },
  { name: 'New model', page: 'project', open: 'New model', fields: { Name: 'Typed name' }, send: 'Create', request: to('POST', '/projects/*/models'), key: 'name' },
  { name: 'Add member', page: 'members', open: 'Add member', fields: { 'User name': 'typed.name' }, send: 'Add', request: to('POST', '/projects/*/members'), key: 'username' },
  { name: 'New account', page: 'accounts', open: 'New account', fields: { 'User name': `typed.${unique()}`, 'Display name': 'Typed name', Password: 'typed password 1' }, send: 'Create', request: to('POST', '/users'), key: 'username' },
  {
    name: 'Change password', page: 'account',
    fields: { 'Current password': 'typed password 1', 'New password': 'typed password 2', 'Repeat new password': 'typed password 2' },
    send: 'Change password', request: to('POST', '/auth/change-password'), key: 'currentPassword',
  },
]

const addressOf = (form: Form, tour: Tour) => form.name === 'New project' ? addresses.projects : tour.pages[form.page].address

async function fillIn(page: Page, form: Form) {
  if (form.open) await actions(page, form.open).first().click()
  for (const [label, value] of Object.entries(form.fields)) await field(page, label).fill(value)
}

const expectTyped = async (page: Page, form: Form) => {
  for (const [label, value] of Object.entries(form.fields)) await expect(field(page, label)).toHaveValue(value)
}

for (const form of forms) {
  test(`A6.5 "${form.name}" keeps what was typed when the server or the connection fails`, async ({ app, tour }) => {
    await app.openAs(tour.pages[form.page].account, addressOf(form, tour))
    await fillIn(app.page, form)
    for (const reply of [internalError, noConnection]) {
      const failure = await answer(app.page, form.request, reply)
      await button(app.page, form.send).click()
      await expectMessage(app.page)
      await expectTyped(app.page, form)
      failure.stop()
    }
  })

  test(`A6.5 "${form.name}" names the field that the server refuses`, async ({ app, tour }) => {
    await app.openAs(tour.pages[form.page].account, addressOf(form, tour))
    await fillIn(app.page, form)
    await answer(app.page, form.request, problem(422, { errors: { [form.key]: ['Text of the server'] } }))
    await button(app.page, form.send).click()
    const message = await expectMessage(app.page)
    await expectTyped(app.page, form)
    const [label] = Object.keys(form.fields)
    const marked = await field(app.page, label).getAttribute('aria-invalid') === 'true'
    expect(marked || message.toLowerCase().includes(label.toLowerCase()), `"${label}" is marked or named`).toBe(true)
  })
}

test('A6.5 a failed upload keeps the note and the file', async ({ app, tour }) => {
  await app.openAs(tour.manager, addresses.model(tour.project, tour.model))
  await app.action('Upload version').first().click()
  await field(app.page, 'IFC file').setInputFiles({ name: 'kept.ifc', mimeType: 'application/octet-stream', buffer: smallIfc() })
  await field(app.page, 'Note').fill('Typed note')
  await answer(app.page, to('POST', '/projects/*/models/*/versions'), internalError)
  await button(app.page, 'Upload').click()
  await expectMessage(app.page)
  await expect(field(app.page, 'Note')).toHaveValue('Typed note')
  expect(await field(app.page, 'IFC file').evaluate((input: HTMLInputElement) => input.files?.[0]?.name)).toBe('kept.ifc')
})

test('A6.5 a failed deletion gives a message and the thing stays', async ({ app, tour }) => {
  await app.openAs(tour.manager, addresses.project(tour.project))
  await answer(app.page, to('DELETE', '/projects/*/models/*'), internalError)
  await actions(app.page, 'Delete').first().click()
  await button(app.page.getByRole('dialog').or(app.page.getByRole('alertdialog')), 'Delete').click()
  await expectMessage(app.page)
  await expect(app.page.getByText(tour.model.name).first()).toBeVisible()
})

test('A6.5 an old message goes away when the action succeeds', async ({ app, world }) => {
  const { account, project } = await world.member('manager')
  const model = await world.model(project)
  await app.openAs(account, addresses.project(project))
  await app.action('New model').click()
  await field(app.page, 'Name').fill(model.name)
  await button(app.page, 'Create').click()
  await expectMessage(app.page, 'en', [model.name])
  const name = `Second ${unique()}`
  await field(app.page, 'Name').fill(name)
  await button(app.page, 'Create').click()
  await expect(app.page.getByText(name).first()).toBeVisible()
  await expect(alerts(app.page)).toHaveCount(0)
})
