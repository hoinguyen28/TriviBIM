import { expect, type Page } from '@playwright/test'
import type { Language } from '../../pages/app.ts'
import { alerts } from '../../pages/controls.ts'
import { foreignTexts } from './language.ts'

const internals = /\b(400|401|403|404|409|413|415|422|502|503)\b|\b(status|code|http|error)\s*:?\s*500\b|[{}]|\bnull\b|\bundefined\b|\[object|Exception|TypeError|SyntaxError|Failed to fetch|NetworkError|problem\+json|Problem title|Npgsql|BimPlatform\.|\.cs\b|Validation failed|One or more validation|Unprocessable|Payload Too Large|Internal Server Error/i

/** A sentence for the user in the chosen language that shows nothing of the inside. */
export function checkMessage(text: string, language: Language = 'en', userTexts: string[] = []): void {
  expect(text.trim(), 'the message is a sentence').toMatch(/\S+\s+\S+/)
  expect(text, 'the message shows no internals').not.toMatch(internals)
  expect(foreignTexts([text], language, userTexts), `the message is ${language}`).toEqual([])
}

/** Waits for an alert, checks it and returns its text. */
export async function expectMessage(page: Page, language: Language = 'en', userTexts: string[] = []): Promise<string> {
  const message = alerts(page).first()
  await expect(message).toBeVisible()
  const text = (await message.innerText()).trim()
  checkMessage(text, language, userTexts)
  return text
}
