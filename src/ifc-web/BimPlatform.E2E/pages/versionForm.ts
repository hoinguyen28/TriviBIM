import type { Page } from '@playwright/test'
import { actions, button, field } from './controls.ts'

export interface UploadFile { name: string; content: Buffer }

export class VersionForm {
  constructor(private readonly page: Page) {}

  open = () => actions(this.page, 'Upload version').first().click()

  async fill({ name, content }: UploadFile, note = ''): Promise<void> {
    await field(this.page, 'IFC file').setInputFiles({ name, mimeType: 'application/octet-stream', buffer: content })
    if (note) await field(this.page, 'Note').fill(note)
  }

  send = () => button(this.page, 'Upload').click()

  async upload(file: UploadFile, note = ''): Promise<void> {
    await this.open()
    await this.fill(file, note)
    await this.send()
  }
}
