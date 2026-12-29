import { expect, type Page } from '@playwright/test'
import { alerts } from './controls.ts'

/** The page that opens a file of the computer. The contract names no controls, so only the file input is used. */
export class LocalViewer {
  constructor(private readonly page: Page) {}

  openFile = (name: string, content: Buffer) =>
    this.page.locator('input[type=file]').first().setInputFiles({ name, mimeType: 'application/octet-stream', buffer: content })

  /** The middle of the picture looks different from its left and right edge. Needs a model without gaps, such as one box. */
  async expectModelInTheMiddle(): Promise<void> {
    const canvas = this.page.locator('canvas').first()
    await expect(canvas).toBeVisible({ timeout: 45_000 })
    await expect.poll(async () => {
      const picture = (await canvas.screenshot()).toString('base64')
      return this.page.evaluate(async (data) => {
        const bytes = Uint8Array.from(atob(data), (c) => c.charCodeAt(0))
        const bitmap = await createImageBitmap(new Blob([bytes], { type: 'image/png' }))
        const context = new OffscreenCanvas(bitmap.width, bitmap.height).getContext('2d')!
        context.drawImage(bitmap, 0, 0)
        const colour = (x: number) => [...context.getImageData(Math.floor(bitmap.width * x), bitmap.height >> 1, 1, 1).data]
        const [middle, left, right] = [colour(0.5), colour(0.02), colour(0.98)]
        return [left, right].every((edge) => edge.some((value, i) => Math.abs(value - middle[i]) > 8))
      }, picture)
    }, { message: 'the model is in the picture', timeout: 45_000 }).toBe(true)
    await expect(alerts(this.page)).toHaveCount(0)
  }
}
