import { expect, test } from '../support/fixtures.ts'
import { addresses } from '../support/addresses.ts'
import { unique } from '../support/data/names.ts'
import { expectMessage } from '../support/checks/messages.ts'
import type { Role } from '../support/api/types.ts'
import { actions, button, field, findItemAction, itemAction, regionText } from '../pages/controls.ts'

const roleNames: Record<Role, string> = { manager: 'Manager', checker: 'Checker', engineer: 'Engineer', viewer: 'Viewer' }

test('A6.15 the list shows name, description, number of models and the own role', async ({ app, world }) => {
  const account = await world.account()
  const projects = []
  for (const role of Object.keys(roleNames) as Role[]) {
    const project = await world.project({ description: `About ${unique()}`, members: { [role]: account } })
    projects.push({ role, project })
  }
  // More than 60, so that the number cannot come from a date or a time.
  for (let i = 0; i < 61; i++) await world.model(projects[0].project, `Part ${unique(12)}`)

  await app.openAs(account, addresses.projects)
  for (const { role, project } of projects) {
    await expect(app.page.getByRole('link', { name: project.name })).toBeVisible()
    const others = Object.values(roleNames).filter((name) => name !== roleNames[role])
    const region = await regionText(app.page, [project.name, project.description, roleNames[role]])
    expect(region, project.name).not.toBeNull()
    for (const other of others) expect(region).not.toContain(other)
  }
  expect(await regionText(app.page, [projects[0].project.name, projects[0].project.description, 'Manager'])).toMatch(/\b61\b/)
  await app.page.getByRole('link', { name: projects[3].project.name }).click()
  await app.expectPlace(addresses.project(projects[3].project))
})

test('A6.15 an empty list says that a manager must add the user', async ({ app, world }) => {
  await app.openAs(await world.account(), addresses.projects)
  await expect(app.page.getByText(/manager/i).first()).toBeVisible()
  await expect(app.action('New project')).toHaveCount(0)
})

test('A6.15 an empty list says something else to an administrator', async ({ startServer }) => {
  test.setTimeout(120_000)
  const { world, app } = await startServer()
  await app.openAs(world.adminCredentials, addresses.projects)
  await expect(app.action('New project')).toBeVisible()
  await expect(app.page.getByText(/\b(no|not|empty|yet|first)\b/i).first()).toBeVisible()
  await expect(app.page.getByText(/manager must/i)).toHaveCount(0)
})

test('A6.15 a project that somebody is not in is not shown', async ({ app, world, tour }) => {
  const { account, project } = await world.member('viewer')
  await app.openAs(account, addresses.projects)
  await expect(app.page.getByText(project.name).first()).toBeVisible()
  await expect(app.page.getByText(tour.project.name)).toHaveCount(0)
})

test('A6.16 an administrator creates a project', async ({ app, tour }) => {
  const [name, description] = [`Made ${unique()}`, `About ${unique()}`]
  await app.openAs(tour.administrator, addresses.projects)
  await app.action('New project').click()
  await field(app.page, 'Name').fill(name)
  await field(app.page, 'Description').fill(description)
  await button(app.page, 'Create').click()
  await expect(app.page.getByRole('link', { name })).toBeVisible()
  await expect(app.page.getByText(description).first()).toBeVisible()
  await app.page.getByRole('link', { name }).click()
  await expect(app.page.getByRole('heading', { level: 1 })).toContainText(name)
})

test('A6.16 a project without a name is not created', async ({ app, world, tour }) => {
  const before = (await world.admin.get<{ name: string }[]>('/projects')).filter((p) => !p.name.trim()).length
  await app.openAs(tour.administrator, addresses.projects)
  await app.action('New project').click()
  await field(app.page, 'Name').fill('   ')
  await button(app.page, 'Create').click()
  await expect(field(app.page, 'Name')).toBeVisible()
  await expectMessage(app.page)
  expect((await world.admin.get<{ name: string }[]>('/projects')).filter((p) => !p.name.trim())).toHaveLength(before)
})

test('A6.16 somebody who is no administrator does not see "New project"', async ({ app, tour }) => {
  await app.openAs(tour.manager, addresses.projects)
  await expect(app.page.getByText(tour.project.name).first()).toBeVisible()
  await expect(app.action('New project')).toHaveCount(0)
})

test('A6.17 a manager edits a project', async ({ app, world }) => {
  const { account, project } = await world.member('manager', { description: `Old ${unique()}` })
  const [name, description] = [`Renamed ${unique()}`, `New ${unique()}`]
  await app.openAs(account, addresses.projects)
  await (await itemAction(app.page, project.name, 'Edit')).click()
  await expect(field(app.page, 'Name')).toHaveValue(project.name)
  await expect(field(app.page, 'Description')).toHaveValue(project.description)
  await field(app.page, 'Name').fill(name)
  await field(app.page, 'Description').fill(description)
  await button(app.page, 'Save').click()
  await expect(app.page.getByRole('link', { name })).toBeVisible()
  await expect(app.page.getByText(description).first()).toBeVisible()
  await expect(app.page.getByText(project.name)).toHaveCount(0)
  expect(await world.admin.get(`/projects/${project.id}`)).toMatchObject({ name, description })
})

test('A6.17 "Edit" and "Delete" are there only for the projects that the user manages', async ({ app, world }) => {
  const account = await world.account()
  const managed = await world.project({ members: { manager: account } })
  const others = [
    await world.project({ members: { checker: account } }), await world.project({ members: { engineer: account } }),
    await world.project({ members: { viewer: account } }),
  ]
  const names = [managed, ...others].map((project) => project.name)
  await app.openAs(account, addresses.projects)
  for (const action of ['Edit', 'Delete']) {
    await expect(actions(app.page, action)).toHaveCount(1)
    for (const name of names) {
      const found = await findItemAction(app.page, name, action, names.filter((other) => other !== name))
      expect(found !== null, `"${action}" of ${name}`).toBe(name === managed.name)
    }
  }
})
