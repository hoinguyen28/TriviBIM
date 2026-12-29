import { expect, type Locator, type Page } from '@playwright/test'

const isFocused = (locator: Locator) => locator.evaluate((element) =>
  element === document.activeElement || element.contains(document.activeElement))

/** Presses Tab until the control has the focus, as somebody without a mouse does. */
export async function tabTo(page: Page, control: Locator, limit = 120): Promise<void> {
  await expect(control).toBeVisible()
  for (let i = 0; i < limit; i++) {
    if (await isFocused(control)) return
    await page.keyboard.press('Tab')
  }
  throw new Error(`Tab does not reach ${control}`)
}

const focusedElement = (page: Page) => page.evaluateHandle(() => document.activeElement)

/**
 * Goes through the page with Tab. Returns the controls that never got the focus and those whose
 * look does not change with it.
 */
export async function walkWithTab(page: Page): Promise<{ missed: string[]; invisible: string[] }> {
  const count = await page.evaluate(() => {
    const scope = [...document.querySelectorAll('[role=dialog],[role=alertdialog],dialog[open]')].find((d) => d.checkVisibility()) ?? document
    // One stop of these is enough, the arrow keys do the rest.
    const inner = '[role=grid] *,[role=listbox] *,[role=tree] *,[role=tablist] *,[role=menu] *,[role=radiogroup] *'
    const controls = [...scope.querySelectorAll<HTMLElement>('a[href],button,input,select,textarea,[role=button],[role=link]')]
      .filter((e) => e.checkVisibility({ visibilityProperty: true }) && !e.matches(':disabled,[aria-disabled=true]')
        && !(e.matches(inner) && e.tabIndex < 0) && !e.closest('[inert]'))
    Object.assign(window, { controlsToReach: new Set(controls) })
    return controls.length
  })
  expect(count, 'there are controls').toBeGreaterThan(0)

  const invisible: string[] = []
  await page.evaluate(() => (document.activeElement as HTMLElement | null)?.blur())
  for (let i = 0; i < count + 25; i++) {
    await page.keyboard.press('Tab')
    const element = (await focusedElement(page)).asElement()
    const isNew = await element?.evaluate((e) => (window as unknown as { controlsToReach: Set<Element> }).controlsToReach.delete(e))
    const box = isNew ? await element!.boundingBox() : null
    if (!box) continue
    const size = page.viewportSize()!
    const [x, y] = [Math.max(0, box.x - 6), Math.max(0, box.y - 6)]
    const clip = { x, y, width: Math.min(size.width - x, box.width + 12), height: Math.min(size.height - y, box.height + 12) }
    if (clip.width <= 0 || clip.height <= 0) continue
    const picture = () => page.screenshot({ clip, animations: 'disabled' })
    const focused = await picture()
    // The next Tab goes on from here also without a focus.
    await element!.evaluate((e) => (e as HTMLElement).blur())
    if (focused.equals(await picture())) invisible.push(await element!.evaluate((e) => e.outerHTML.slice(0, 120)))
  }
  const missed = await page.evaluate(() =>
    [...(window as unknown as { controlsToReach: Set<Element> }).controlsToReach].filter((e) => e.isConnected).map((e) => e.outerHTML.slice(0, 120)))
  return { missed, invisible }
}

/** The focus is in the dialog and stays there. A browser may move it to its own bar, which the page sees as no focus. */
export async function expectFocusStaysIn(page: Page, dialog: Locator): Promise<void> {
  const place = () => dialog.evaluate((element) =>
    element.contains(document.activeElement) ? 'inside' : document.activeElement === document.body ? 'none' : 'outside')
  await expect.poll(place, { message: 'the focus moves into the dialog' }).toBe('inside')
  for (const key of ['Tab', 'Shift+Tab']) {
    let inside = 0
    for (let i = 0; i < 8; i++) {
      await page.keyboard.press(key)
      const now = await place()
      expect(now, `after ${key}`).not.toBe('outside')
      if (now === 'inside') inside++
    }
    expect(inside, `${key} reaches the dialog`).toBeGreaterThan(0)
  }
}

export const expectFocused = (control: Locator) =>
  expect.poll(() => isFocused(control), { message: `the focus is on ${control}` }).toBe(true)
