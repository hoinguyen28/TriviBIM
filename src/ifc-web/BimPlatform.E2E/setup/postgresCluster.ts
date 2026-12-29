import { existsSync } from 'node:fs'
import { appendFile } from 'node:fs/promises'
import { join } from 'node:path'
import { randomBytes } from 'node:crypto'
import { freePort } from './freePort.ts'
import { run } from './run.ts'
import { settings } from './settings.ts'

const program = (name: string) => join(settings.postgresFolder(), name + settings.executable)
const dataOf = (runFolder: string) => join(runFolder, 'postgres')

/** Starts a private cluster below the run folder and returns its port. Installed services are never used. */
export async function startCluster(runFolder: string): Promise<number> {
  const data = dataOf(runFolder)
  await run(program('initdb'), ['-D', data, '-U', 'postgres', '-A', 'trust', '-E', 'UTF8', '--locale=C', '--no-sync'])
  const port = await freePort()
  await appendFile(join(data, 'postgresql.conf'), [
    '', `port = ${port}`, "listen_addresses = '127.0.0.1'", "unix_socket_directories = ''",
    'fsync = off', "shared_buffers = '32MB'", 'max_connections = 100', '',
  ].join('\n'))
  await run(program('pg_ctl'), ['-D', data, '-l', join(runFolder, 'postgres.log'), '-w', 'start'], { readOutput: false })
  return port
}

export async function stopCluster(runFolder: string): Promise<void> {
  const data = dataOf(runFolder)
  if (existsSync(join(data, 'postmaster.pid')))
    await run(program('pg_ctl'), ['-D', data, '-m', 'immediate', '-w', 'stop'], { readOutput: false })
}

/** Returns the connection string of a new empty database. */
export async function createDatabase(port: number): Promise<string> {
  const name = `e2e_${randomBytes(8).toString('hex')}`
  await run(program('createdb'), ['-h', '127.0.0.1', '-p', String(port), '-U', 'postgres', name])
  return `Host=127.0.0.1;Port=${port};Username=postgres;Database=${name};Maximum Pool Size=20`
}
