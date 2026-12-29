import { expect, type Page } from '@playwright/test'
import type { Credentials } from '../setup/server.ts'
import { actions, button, field } from './controls.ts'

export type Language = 'vi' | 'en'

/** What all pages have in common: addresses, session and language. */
export class App {
  constructor(readonly page: Page, readonly server: string) {}

  get address(): string {
    return `${this.server}/viewer/`
  }

  /** The address behind `#`, without query values. */
  get place(): string {
    return new URL(this.page.url()).hash.slice(1).split('?')[0]
  }

  open = (address: string) => this.page.goto(`${this.address}#${address}`)

  expectPlace = (address: string) =>
    expect.poll(() => this.place, { message: 'address behind #' }).toBe(address)

  /** Gives the browser a session without using the sign-in page. */
  async useSessionOf({ username, password }: Credentials): Promise<void> {
    const answer = await this.page.context().request.post(`${this.server}/api/v1/auth/login`,
      { headers: { 'X-CSRF': '1' }, data: { username, password } })
    expect(answer.status(), 'Setup: sign-in through the API').toBe(200)
  }

  async openAs(account: Credentials, address: string): Promise<void> {
    await this.useSessionOf(account)
    await this.open(address)
  }

  /** Ends the session on the server, as the time limit would. The browser keeps its cookie. */
  async endSession(): Promise<void> {
    const cookies = await this.page.context().cookies(this.server)
    const answer = await fetch(`${this.server}/api/v1/auth/logout`, {
      method: 'POST',
      headers: { 'X-CSRF': '1', Cookie: cookies.map(({ name, value }) => `${name}=${value}`).join('; ') },
    })
    expect(answer.status, 'Setup: end of the session').toBe(204)
  }

  async signIn({ username, password }: Credentials): Promise<void> {
    await field(this.page, 'User name').fill(username)
    await field(this.page, 'Password').fill(password)
    await button(this.page, 'Sign in').click()
  }

  expectSignInPage = async () => {
    await this.expectPlace('/login')
    await expect(button(this.page, 'Sign in')).toBeVisible()
  }

  signOutButton = () => button(this.page, 'Sign out')
  link = (name: string) => this.page.getByRole('link', { name, exact: true })
  action = (name: string) => actions(this.page, name)

  async switchTo(language: Language): Promise<void> {
    await button(this.page, language === 'vi' ? 'Tiếng Việt' : 'English').click()
    await this.expectLanguage(language)
  }

  expectLanguage = (language: Language) => expect(this.page.locator('html')).toHaveAttribute('lang', language)
}
