import type { Page } from '@playwright/test'

/** Records every text the page shows from now on, also those that are visible only for a moment. */
export async function recordTexts(page: Page) {
  const seen: string[] = []
  await page.exposeBinding('recordText', (_, text: string) => { seen.push(text) })
  await page.addInitScript(() => {
    let last = ''
    const note = () => {
      const text = document.body?.innerText ?? ''
      if (text !== last) (window as unknown as { recordText(text: string): void }).recordText(last = text)
    }
    new MutationObserver(note).observe(document, { subtree: true, childList: true, characterData: true, attributes: true })
  })
  return {
    all: () => seen.join('\n'),
    forget: () => { seen.length = 0 },
  }
}
