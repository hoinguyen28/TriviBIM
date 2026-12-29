import { test as base, type Browser } from '@playwright/test'
import { readRunState } from '../setup/runState.ts'
import { Server, type ServerOptions } from '../setup/server.ts'
import { App } from '../pages/app.ts'
import { createTour, type Tour } from './tour.ts'
import { World } from './world.ts'

export { expect } from '@playwright/test'

export interface OwnServer { server: Server; world: World; app: App }

interface TestFixtures {
  /** The browser of the test, on the shared server. */
  app: App
  /** Another browser session on the shared server. */
  anotherApp: () => Promise<App>
  /** A server of this test alone, for tests that stop it or need all accounts for themselves. */
  startServer: (options?: ServerOptions) => Promise<OwnServer>
}

export const test = base.extend<TestFixtures, { world: World; tour: Tour }>({
  world: [async ({}, use) => {
    const { address, admin } = readRunState().server
    await use(await World.on(address, admin))
  }, { scope: 'worker' }],

  tour: [async ({ world }, use) => use(await createTour(world)), { scope: 'worker' }],

  app: async ({ page, world }, use) => {
    await use(new App(page, world.address))
  },

  anotherApp: async ({ browser, world }, use) => {
    const opened: App[] = []
    await use(async () => {
      const app = await openApp(browser, world.address)
      opened.push(app)
      return app
    })
    for (const app of opened) await app.page.context().close()
  },

  startServer: async ({ page }, use) => {
    const { runFolder, postgresPort } = readRunState()
    const started: Server[] = []
    await use(async (options) => {
      const server = await Server.start(runFolder, postgresPort, options)
      started.push(server)
      return { server, world: await World.on(server.address, server.info.admin), app: new App(page, server.address) }
    })
    for (const server of started) await server.stop()
  },
})

async function openApp(browser: Browser, address: string): Promise<App> {
  const context = await browser.newContext({ locale: 'en-US' })
  return new App(await context.newPage(), address)
}
