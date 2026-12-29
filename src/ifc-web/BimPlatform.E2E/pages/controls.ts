import { expect, type Locator, type Page } from '@playwright/test'

type Scope = Page | Locator

/** A button with exactly this name. */
export const button = (scope: Scope, name: string) => scope.getByRole('button', { name, exact: true })

/** Buttons and links that start with this name: "Edit" and also "Edit House A". */
export const actions = (scope: Scope, name: string) => {
  const pattern = { name: new RegExp(`^${name}($|[\\s:–—-])`) }
  return scope.getByRole('button', pattern).or(scope.getByRole('link', pattern))
}

/** The field with this label. A mark for a required field may follow the name. */
export const field = (scope: Scope, label: string) => scope.getByLabel(new RegExp(`^\\s*${label}\\s*[*:]?\\s*$`))

export const alerts = (page: Page) => page.getByRole('alert').filter({ hasText: /\S/, visible: true })
export const dialog = (page: Page) => page.getByRole('dialog').or(page.getByRole('alertdialog')).filter({ visible: true })
export const heading = (page: Page) => page.getByRole('heading', { level: 1 })

/** Writes a text into a field, or chooses the option with this text where the field is a list. */
export async function setField(control: Locator, value: string): Promise<void> {
  if (await control.evaluate((element) => element.tagName) !== 'SELECT') return control.fill(value)
  const options = await control.getByRole('option', { includeHidden: true }).allTextContents()
  const wanted = options.find((text) => text.trim().toLowerCase() === value.toLowerCase())
    ?? options.find((text) => text.toLowerCase().includes(value.toLowerCase()))
  if (wanted === undefined) throw new Error(`"${value}" is not in the list: ${options.join(', ')}`)
  await control.selectOption({ label: wanted.trim() })
}

/**
 * The action that belongs to one entry of a list, whatever the list is made of: the one with the nearest
 * common ancestor with the text of the entry. Give the texts of the other entries to exclude their actions.
 */
export async function findItemAction(page: Page, item: string, name: string, others: string[] = []): Promise<Locator | null> {
  const all = actions(page, name)
  const index = await all.evaluateAll((elements, { item, others }) => {
    let best = -1
    let least = Infinity
    elements.forEach((element, i) => {
      let steps = 0
      let area: Element | null = element
      while (area && !area.textContent!.includes(item)) {
        area = area.parentElement
        steps++
      }
      if (!area || others.some((other) => area.textContent!.includes(other))) return
      if (steps < least) [best, least] = [i, steps]
    })
    return best
  }, { item, others })
  return index < 0 ? null : all.nth(index)
}

export async function itemAction(page: Page, item: string, name: string, others: string[] = []): Promise<Locator> {
  let found: Locator | null = null
  await expect.poll(async () => (found = await findItemAction(page, item, name, others)) !== null,
    { message: `"${name}" of "${item}"` }).toBe(true)
  return found!
}

/** The text of the smallest part of the page that contains all these texts, or null. */
export const regionText = (page: Page, texts: string[]) => page.evaluate((texts) => {
  const containing = [...document.querySelectorAll<HTMLElement>('body *')]
    .filter((element) => !element.closest('script,style') && texts.every((text) => element.innerText?.includes(text)))
  return containing.at(-1)?.innerText ?? null
}, texts)
