import { expect, test } from '../support/fixtures.ts'

const ask = (url: string) => fetch(url, { redirect: 'manual' })

for (const path of ['/', '/viewer'])
  test(`A6.41 "${path}" leads to /viewer/`, async ({ world, app }) => {
    const answer = await ask(world.address + path)
    expect([301, 302, 303, 307, 308]).toContain(answer.status)
    expect(new URL(answer.headers.get('location')!, world.address + path).href).toBe(`${world.address}/viewer/`)
    await app.page.goto(world.address + path)
    await app.expectSignInPage()
  })

for (const path of ['/viewer/', '/viewer/index.html'])
  test(`A6.41 the browser asks again for "${path}"`, async ({ world }) => {
    const answer = await ask(world.address + path)
    expect(answer.status).toBe(200)
    expect(await answer.text()).toContain('<html')
    expect(answer.headers.get('cache-control') ?? '').toMatch(/no-cache|no-store|max-age=0/)
  })

test('A6.41 the redirects do not catch other addresses', async ({ world }) => {
  expect((await ask(`${world.address}/api/v1/projects`)).status).toBe(401)
  expect((await ask(`${world.address}/api/nothing`)).status).toBe(404)
  expect((await ask(`${world.address}/health`)).status).toBe(200)
})
