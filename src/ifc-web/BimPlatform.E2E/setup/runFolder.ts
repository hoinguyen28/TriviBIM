import { existsSync } from 'node:fs'
import { mkdir, mkdtemp, readdir, readFile, rm, stat, writeFile } from 'node:fs/promises'
import { tmpdir } from 'node:os'
import { join } from 'node:path'
import { stopLeftServers } from './serverRecords.ts'
import { stopCluster } from './postgresCluster.ts'

const prefix = 'bimplatform-e2e-'

export async function createRunFolder(): Promise<string> {
  await removeAbandonedFolders()
  const folder = await mkdtemp(join(tmpdir(), prefix))
  await writeFile(join(folder, 'owner'), String(process.pid))
  await mkdir(join(folder, 'servers'))
  return folder
}

/** Stops everything that was started for this folder and deletes it. */
export async function removeRunFolder(folder: string): Promise<void> {
  await stopLeftServers(folder)
  await stopCluster(folder)
  await rm(folder, { recursive: true, force: true, maxRetries: 20, retryDelay: 250 })
}

// A killed run cannot clean up after itself.
async function removeAbandonedFolders(): Promise<void> {
  for (const name of await readdir(tmpdir())) {
    if (!name.startsWith(prefix)) continue
    const folder = join(tmpdir(), name)
    try {
      if (!await isInUse(folder)) await removeRunFolder(folder)
    } catch (error) {
      console.warn(`Could not remove the old test folder ${folder}: ${error}`)
    }
  }
}

async function isInUse(folder: string): Promise<boolean> {
  const owner = join(folder, 'owner')
  if (!existsSync(owner)) return Date.now() - (await stat(folder)).birthtimeMs < 120_000
  try {
    process.kill(Number(await readFile(owner, 'utf8')), 0)
    return true
  } catch {
    return false
  }
}
