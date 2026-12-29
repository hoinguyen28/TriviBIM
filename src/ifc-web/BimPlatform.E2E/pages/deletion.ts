import { expect, type Page } from '@playwright/test'
import { button, dialog, itemAction } from './controls.ts'

export type Removal = 'Delete' | 'Remove'

/** Presses the button of an entry and waits for the question that names it. */
export async function askToDelete(page: Page, item: string, name: Removal = 'Delete') {
  await (await itemAction(page, item, name)).click()
  await expect(dialog(page)).toContainText(item)
  return dialog(page)
}

export async function deleteItem(page: Page, item: string, name: Removal = 'Delete'): Promise<void> {
  await button(await askToDelete(page, item, name), name).click()
}
