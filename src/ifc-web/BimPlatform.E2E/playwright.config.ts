import { defineConfig } from '@playwright/test'
import { settings } from './setup/settings.ts'

const onCi = !!process.env.CI

export default defineConfig({
  testDir: './tests',
  outputDir: './results',
  globalSetup: './setup/globalSetup.ts',
  fullyParallel: true,
  forbidOnly: onCi,
  workers: 2,
  retries: 0,
  timeout: 60_000,
  expect: { timeout: 10_000 },
  reporter: [['list'], ['html', { outputFolder: './report', open: 'never' }]],
  use: {
    channel: settings.browserChannel,
    locale: 'en-US',
    viewport: { width: 1280, height: 800 },
    actionTimeout: 10_000,
    navigationTimeout: 20_000,
    screenshot: 'only-on-failure',
    trace: onCi ? 'retain-on-failure' : 'off',
    // The same picture on machines without a graphics card.
    launchOptions: { args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] },
  },
})
