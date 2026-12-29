import type { Page } from '@playwright/test'

/** Limits the speed at which the browser sends. A route would not do: it sees a request only as a whole. */
export async function slowUploads(page: Page, bytesPerSecond: number): Promise<{ stop: () => Promise<void> }> {
  const session = await page.context().newCDPSession(page)
  const limit = (uploadThroughput: number) =>
    session.send('Network.emulateNetworkConditions', { offline: false, latency: 0, downloadThroughput: -1, uploadThroughput })
  await session.send('Network.enable')
  await limit(bytesPerSecond)
  return { stop: async () => { await limit(-1) } }
}
