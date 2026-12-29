import { expect, type Page } from '@playwright/test'
import type { Language } from '../../pages/app.ts'

const vietnameseLetters = /[ăâđêôơưàảãáạằẳẵắặầẩẫấậèẻẽéẹềểễếệìỉĩíịòỏõóọồổỗốộờởỡớợùủũúụừửữứựỳỷỹýỵ]/i

// The names of the contract and common words. Words that Vietnamese texts borrow, such as "file" or "model", are left out.
const englishWords = new RegExp(String.raw`\b(projects?|accounts?|sign|passwords?|name|description|create|save|delete|cancel|edit|rename|upload|download|open|search|type|storey|previous|next|members?|role|manager|checker|engineer|viewer|remove|administrators?|disabled|display|devices?|waiting|reading|ready|failed|loading|try|again|not|found|elements?|versions?|the|of|and|is|are|was|were|with|your|you|this|for|please|must|characters|yet|Jan|Feb|Mar|Apr|Jun|Jul|Aug|Sep|Oct|Nov|Dec)\b|\d\s?[AP]M\b`, 'i')

/** Everything a person can see or hear on the page, except the texts of the language buttons. */
export const textsOf = (page: Page) => page.evaluate(() => {
  const texts: string[] = []
  const visible = (element: Element) => element.checkVisibility({ visibilityProperty: true })
  for (const element of document.body.querySelectorAll('*')) {
    if (element.closest('script,style') || !visible(element)) continue
    for (const node of element.childNodes)
      if (node.nodeType === Node.TEXT_NODE && node.textContent!.trim()) texts.push(node.textContent!.trim())
    for (const name of ['aria-label', 'placeholder', 'title', 'alt', 'aria-description', 'aria-roledescription'])
      if (element.getAttribute(name)?.trim()) texts.push(element.getAttribute(name)!.trim())
  }
  return texts.filter((text) => text !== 'English' && text !== 'Tiếng Việt')
})

/** Words of the other language in the texts, apart from what users entered. */
export function foreignTexts(texts: string[], language: Language, userTexts: string[] = []): string[] {
  const own = texts.map((text) => userTexts.reduce((rest, entered) => rest.replaceAll(entered, ' '), text))
  return own.filter((text) => (language === 'en' ? vietnameseLetters : englishWords).test(text))
}

/** The page speaks this language only. User texts are what people entered; other tests may add some at any time. */
export async function expectOnlyLanguage(page: Page, language: Language, userTexts: () => Promise<string[]> | string[] = () => []): Promise<void> {
  await expect(page.locator('html')).toHaveAttribute('lang', language)
  await expect(async () => {
    const texts = await textsOf(page)
    expect(texts, 'the page has texts').not.toHaveLength(0)
    expect(foreignTexts(texts, language, await userTexts()), `texts that are not ${language}`).toEqual([])
    if (language === 'vi') expect(vietnameseLetters.test(texts.join(' ')), 'there is Vietnamese text').toBe(true)
  }).toPass({ timeout: 10_000 })
}
