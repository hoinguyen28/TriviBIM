import { expect, test } from '../support/fixtures.ts'
import { heading } from '../pages/controls.ts'

for (const last of ['.', '..'])
  test(`A6.34 the version "${last}" is not found, like any other that does not exist`, async ({ app, tour }) => {
    const errors: string[] = []
    app.page.on('pageerror', (error) => errors.push(error.message))
    const [, project, model] = /projects\/([^/]+)\/models\/([^/]+)/.exec(tour.pages.version.address)!
    await app.openAs(tour.manager, `/projects/${project}/models/${model}/versions/${last}`)
    await expect(heading(app.page)).toHaveText(/not found/i)
    await expect(app.link('Projects').first()).toBeVisible()
  })

test('A6.41 /Viewer works like /viewer or does not exist', async ({ page, app }) => {
  const answer = await page.goto(`${app.server}/Viewer`)
  if (answer!.status() === 404) return
  await expect(heading(page)).toBeVisible()
})
