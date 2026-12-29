import { expect, type Locator, type Page } from '@playwright/test'
import { alerts, field, setField } from './controls.ts'

/** The 3D view of a version with its list of elements. */
export class ModelView {
  constructor(private readonly page: Page) {}

  canvas = () => this.page.locator('canvas').first()

  element = (name: string): Locator => this.page.getByText(name, { exact: true }).first()

  filter = async (label: 'Search' | 'Type' | 'Storey' | 'Tag', value: string) =>
    setField(field(this.page, label), value)

  /** The file is on its way or being shown as long as something says so. */
  waitUntilShown = async () => {
    await expect(this.canvas()).toBeVisible({ timeout: 45_000 })
    await expect(this.page.getByRole('progressbar')).toHaveCount(0, { timeout: 45_000 })
    await expect(alerts(this.page)).toHaveCount(0)
  }

  /** Clicks into the middle of the picture until the text appears: the camera may still move after loading. */
  async clickMiddleUntil(text: string | RegExp): Promise<void> {
    await expect(async () => {
      await this.canvas().click()
      await expect(this.page.getByText(text).first()).toBeVisible({ timeout: 2_000 })
    }).toPass({ timeout: 45_000 })
  }

  text = () => this.page.locator('body').innerText()
}
