import { expect } from '@playwright/test'
import type { App } from '../pages/app.ts'
import { actions, alerts, button, dialog, field } from '../pages/controls.ts'
import { addresses } from './addresses.ts'
import { shortLists } from './network/shortLists.ts'
import { tourPageNames, type Tour } from './tour.ts'

export interface PageState { name: string; show: (app: App, tour: Tour) => Promise<void> }

const openTourPage = async (app: App, tour: Tour, name: keyof Tour['pages']) => {
  const { account, address, content } = tour.pages[name]
  await shortLists(app.page, tour)
  await app.openAs(account, address)
  await expect(app.page.getByText(content).first()).toBeVisible()
}

const withForm = (page: keyof Tour['pages'], open: string, label: string): PageState => ({
  name: `the form "${open}" of "${page}"`,
  show: async (app, tour) => {
    if (open === 'New project') {
      await shortLists(app.page, tour)
      await app.openAs(tour.administrator, addresses.projects)
      await expect(app.page.getByText(tour.project.name).first()).toBeVisible()
    } else await openTourPage(app, tour, page)
    await actions(app.page, open).first().click()
    await expect(field(app.page, label)).toBeAttached()
  },
})

/** Pages, open forms, questions and messages, for checks that concern the look of everything. */
export const pageStates: PageState[] = [
  { name: 'the sign-in page', show: async (app) => { await app.open(addresses.signIn); await app.expectSignInPage() } },
  {
    name: 'a refused sign-in',
    show: async (app) => {
      await app.open(addresses.signIn)
      await app.signIn({ username: 'nobody.here', password: 'wrong password 1' })
      await expect(alerts(app.page).first()).toBeVisible()
    },
  },
  ...tourPageNames.map((name) => ({ name: `the page "${name}"`, show: (app: App, tour: Tour) => openTourPage(app, tour, name) })),
  withForm('projects', 'New project', 'Name'),
  withForm('projects', 'Edit', 'Name'),
  withForm('project', 'New model', 'Name'),
  withForm('project', 'Rename', 'Name'),
  withForm('model', 'Upload version', 'IFC file'),
  withForm('members', 'Add member', 'User name'),
  withForm('accounts', 'New account', 'User name'),
  withForm('accounts', 'Edit', 'Display name'),
  withForm('accounts', 'Reset password', 'New password'),
  {
    name: 'the question before deleting',
    show: async (app, tour) => {
      await openTourPage(app, tour, 'project')
      await actions(app.page, 'Delete').first().click()
      await expect(dialog(app.page)).toBeVisible()
    },
  },
  {
    name: 'a refused form',
    show: async (app, tour) => {
      await openTourPage(app, tour, 'members')
      await actions(app.page, 'Add member').first().click()
      await field(app.page, 'User name').fill('nobody.here')
      await button(app.page, 'Add').click()
      await expect(alerts(app.page).first()).toBeVisible()
    },
  },
  {
    name: 'the selected element of the 3D view',
    show: async (app, tour) => {
      await openTourPage(app, tour, 'version')
      await app.page.getByText(tour.pages.version.content, { exact: true }).first().click()
      await expect(app.page.getByText(tour.propertyValue).first()).toBeVisible()
    },
  },
  {
    name: 'a missing page',
    show: async (app, tour) => {
      await app.openAs(tour.manager, addresses.project({ id: crypto.randomUUID() }))
      await expect(app.page.getByRole('heading', { level: 1 })).toHaveText(/found/i)
    },
  },
  {
    name: 'the local file page',
    show: async (app) => {
      await app.open(addresses.localViewer)
      await expect(app.page.getByRole('heading', { level: 1 })).toBeVisible()
    },
  },
]
