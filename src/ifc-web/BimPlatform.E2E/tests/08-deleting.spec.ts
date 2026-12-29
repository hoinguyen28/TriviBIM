import { expect, test } from '../support/fixtures.ts'
import type { World } from '../support/world.ts'
import type { Account } from '../support/api/types.ts'
import { addresses } from '../support/addresses.ts'
import { unique } from '../support/data/names.ts'
import { countRequests, type Matcher } from '../support/network/hold.ts'
import { alerts, button, dialog } from '../pages/controls.ts'
import { askToDelete, type Removal } from '../pages/deletion.ts'

interface Case {
  name: string
  removal: Removal
  /** Two things of the kind; the first one is deleted. */
  create: (world: World) => Promise<{ account: Account; address: string; item: string; other: string; left: () => Promise<string[]> }>
}

const cases: Case[] = [
  {
    name: 'a project', removal: 'Delete',
    create: async (world) => {
      const { account, project } = await world.member('manager')
      const other = await world.project({ members: { manager: account } })
      return {
        account, address: addresses.projects, item: project.name, other: other.name,
        left: async () => (await (await world.as(account)).get<{ name: string }[]>('/projects')).map((p) => p.name),
      }
    },
  },
  {
    name: 'a model', removal: 'Delete',
    create: async (world) => {
      const { account, project } = await world.member('manager')
      const [model, other] = [await world.model(project), await world.model(project)]
      return {
        account, address: addresses.project(project), item: model.name, other: other.name,
        left: async () => (await world.models(project)).map((m) => m.name),
      }
    },
  },
  {
    name: 'a version', removal: 'Delete',
    create: async (world) => {
      const { account, project } = await world.member('manager')
      const model = await world.model(project)
      const [version, other] = [await world.upload(project, model), await world.upload(project, model)]
      return {
        account, address: addresses.model(project, model), item: version.fileName, other: other.fileName,
        left: async () => (await world.versions(project, model)).map((v) => v.fileName),
      }
    },
  },
  {
    name: 'a member', removal: 'Remove',
    create: async (world) => {
      const { account, project } = await world.member('manager')
      const [member, other] = [await world.account(), await world.account()]
      for (const added of [member, other]) await world.addMember(project, added, 'viewer')
      return {
        account, address: addresses.members(project), item: member.username, other: other.username,
        left: async () => (await world.members(project)).map((m) => m.username),
      }
    },
  },
  {
    name: 'a device', removal: 'Remove',
    create: async (world) => {
      const account = await world.account()
      const [device, other] = [`Laptop ${unique()}`, `Tablet ${unique()}`]
      for (const name of [device, other]) await world.device(account, name)
      return {
        account, address: addresses.account, item: device, other,
        left: async () => (await (await world.as(account)).get<{ deviceName: string }[]>('/auth/tokens')).map((d) => d.deviceName),
      }
    },
  },
]

const anyDeletion: Matcher = (request) => request.method() === 'DELETE'

for (const { name, removal, create } of cases) {
  test(`A6.8 cancelling keeps ${name}`, async ({ app, world }) => {
    const { account, address, item, other, left } = await create(world)
    const { page } = app
    const sent = countRequests(page, anyDeletion)
    await app.openAs(account, address)

    await button(await askToDelete(page, item, removal), 'Cancel').click()
    await expect(dialog(page)).toHaveCount(0)
    await askToDelete(page, item, removal)
    await page.keyboard.press('Escape')
    await expect(dialog(page)).toHaveCount(0)
    await expect(page.getByText(item).first()).toBeVisible()
    expect(sent).toHaveLength(0)
    expect((await left()).filter((text) => [item, other].includes(text)).sort()).toEqual([item, other].sort())
  })

  test(`A6.8 confirming deletes ${name} and nothing else`, async ({ app, world }) => {
    const { account, address, item, other, left } = await create(world)
    const { page } = app
    await app.openAs(account, address)
    await button(await askToDelete(page, item, removal), removal).click()
    await expect(dialog(page)).toHaveCount(0)
    await expect(page.getByText(item)).toHaveCount(0)
    await expect(page.getByText(other).first()).toBeVisible()
    const names = await left()
    expect(names).toContain(other)
    expect(names).not.toContain(item)
  })
}

test('A6.8 a model that somebody else has just deleted gives a message or leaves the list', async ({ app, world }) => {
  const { account, project } = await world.member('manager')
  const [model, other] = [await world.model(project), await world.model(project)]
  await app.openAs(account, addresses.project(project))
  const question = await askToDelete(app.page, model.name)
  await world.admin.delete(`/projects/${project.id}/models/${model.id}`)
  await button(question, 'Delete').click()
  await expect(async () => {
    const reported = await alerts(app.page).count() > 0
    expect(reported || await app.page.getByText(model.name).count() === 0).toBe(true)
  }).toPass({ timeout: 10_000 })
  await expect(app.page.getByText(other.name).first()).toBeVisible()
})
