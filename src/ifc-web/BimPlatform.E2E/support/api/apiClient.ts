import type { Credentials } from '../../setup/server.ts'

/** One web session on the HTTP API, for preparing and checking data without the pages. */
export class ApiClient {
  private cookie = ''

  constructor(private readonly address: string) {}

  async signIn({ username, password }: Credentials): Promise<this> {
    const answer = await this.send('POST', '/auth/login', { username, password })
    await expectSuccess(answer)
    this.cookie = answer.headers.getSetCookie().map((cookie) => cookie.split(';')[0]).join('; ')
    return this
  }

  send(method: string, path: string, body?: unknown): Promise<Response> {
    const form = body instanceof FormData
    return fetch(`${this.address}/api/v1${path}`, {
      method,
      headers: {
        'X-CSRF': '1',
        ...(this.cookie ? { Cookie: this.cookie } : {}),
        ...(body === undefined || form ? {} : { 'Content-Type': 'application/json' }),
      },
      body: form ? body : body === undefined ? undefined : JSON.stringify(body),
    })
  }

  async request<T>(method: string, path: string, body?: unknown): Promise<T> {
    const answer = await this.send(method, path, body)
    await expectSuccess(answer)
    return (answer.status === 204 ? undefined : await answer.json()) as T
  }

  get = <T>(path: string) => this.request<T>('GET', path)
  post = <T>(path: string, body: unknown) => this.request<T>('POST', path, body)
  put = <T>(path: string, body: unknown) => this.request<T>('PUT', path, body)
  delete = (path: string) => this.request<void>('DELETE', path)
}

async function expectSuccess(answer: Response): Promise<void> {
  if (!answer.ok) throw new Error(`Setup: ${answer.url} answered ${answer.status} ${await answer.text()}`)
}
