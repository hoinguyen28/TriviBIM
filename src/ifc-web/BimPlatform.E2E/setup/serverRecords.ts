import { readdir, readFile, rm, writeFile } from 'node:fs/promises'
import { existsSync } from 'node:fs'
import { join } from 'node:path'
import { run } from './run.ts'

const folderOf = (runFolder: string) => join(runFolder, 'servers')

export const recordServer = (runFolder: string, pid: number) => writeFile(join(folderOf(runFolder), String(pid)), '')
export const forgetServer = (runFolder: string, pid: number) => rm(join(folderOf(runFolder), String(pid)), { force: true })

/** Stops servers of test workers that ended without stopping them. */
export async function stopLeftServers(runFolder: string): Promise<void> {
  if (!existsSync(folderOf(runFolder))) return
  for (const pid of await readdir(folderOf(runFolder))) {
    if (await isOurServer(pid)) process.kill(Number(pid))
    await forgetServer(runFolder, Number(pid))
  }
}

// The number may belong to another program by now.
async function isOurServer(pid: string): Promise<boolean> {
  try {
    const command = process.platform === 'win32'
      ? await run('powershell', ['-NoProfile', '-Command', `(Get-CimInstance Win32_Process -Filter 'ProcessId=${pid}').CommandLine`])
      : await readFile(`/proc/${pid}/cmdline`, 'utf8')
    return command.includes('BimPlatform.API.dll')
  } catch {
    return false
  }
}
