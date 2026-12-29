import type { Page } from '@playwright/test'

/** Collects what the browser itself reports about the pages: other hosts, the security policy, errors. */
export async function watchBrowser(page: Page, server: string) {
  const reports: string[] = []
  await page.exposeBinding('reportViolation', (_, text: string) => { reports.push(`policy: ${text}`) })
  await page.addInitScript(() => document.addEventListener('securitypolicyviolation', (event) =>
    (window as unknown as { reportViolation(text: string): void }).reportViolation(`${event.violatedDirective} ${event.blockedURI}`)))
  page.on('request', (request) => {
    const { protocol, origin } = new URL(request.url())
    if (!['blob:', 'data:'].includes(protocol) && origin !== server) reports.push(`other host: ${request.url()}`)
  })
  page.on('pageerror', (error) => reports.push(`error: ${error.message}`))
  page.on('console', (message) => {
    // Without a session the only way to learn it is a 401, which the browser notes by itself (A2.10).
    if (message.type() === 'error' && !message.location().url.endsWith('/api/v1/auth/me')) reports.push(`console: ${message.text()}`)
  })
  return reports
}
