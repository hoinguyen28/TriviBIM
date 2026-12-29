import { existsSync, statSync } from 'node:fs'
import { delimiter, join, resolve } from 'node:path'

const web = resolve(import.meta.dirname, '../..')
const api = join(web, 'BimPlatform.API')
const executable = process.platform === 'win32' ? '.exe' : ''

function postgresFolder(): string {
  const candidates = [
    process.env.BIMPLATFORM_E2E_PG_BIN,
    'C:\\Program Files\\PostgreSQL\\18\\bin',
    '/usr/lib/postgresql/18/bin',
    ...(process.env.PATH ?? '').split(delimiter),
  ]
  const found = candidates.find((folder) => folder && existsSync(join(folder, `initdb${executable}`)))
  if (!found) throw new Error('PostgreSQL was not found. Set BIMPLATFORM_E2E_PG_BIN to the folder of initdb.')
  return found
}

function serverProgram(): string {
  const candidates = [process.env.BIMPLATFORM_E2E_SERVER]
  if (!candidates[0])
    candidates.push(...['Release', 'Debug']
      .map((configuration) => join(api, 'bin', configuration, 'net10.0', 'BimPlatform.API.dll'))
      .filter(existsSync)
      .sort((a, b) => statSync(b).mtimeMs - statSync(a).mtimeMs))
  const found = candidates.find((file) => file && existsSync(file))
  if (!found) throw new Error('The server is not built. Run "npm run build:app" first.')
  return found
}

function folderWith(file: string, folder: string): string {
  if (!existsSync(join(folder, file)))
    throw new Error(`${join(folder, file)} is missing. Run "npm run build:app" first.`)
  return folder
}

export const settings = {
  browserChannel: process.env.BIMPLATFORM_E2E_CHANNEL ?? (process.env.CI ? undefined : 'chrome'),
  postgresFolder,
  serverProgram,
  contentRoot: api,
  /** The folder that holds `viewer/index.html`. */
  webRoot: () => folderWith('viewer/index.html', process.env.BIMPLATFORM_E2E_WEBROOT ?? join(api, 'wwwroot')),
  /** The output of `npm run build:static`. */
  staticBuild: () => folderWith('index.html', process.env.BIMPLATFORM_E2E_STATIC ?? join(web, 'BimPlatform.Viewer/dist')),
  sampleFile: (name: string) => join(web, 'BimPlatform.Tests/Fixtures', name),
  executable,
}
