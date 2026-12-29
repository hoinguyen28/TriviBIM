import { spawn, type ChildProcess } from 'node:child_process'
import { mkdir, mkdtemp } from 'node:fs/promises'
import { join } from 'node:path'
import { createDatabase } from './postgresCluster.ts'
import { freePort } from './freePort.ts'
import { run } from './run.ts'
import { forgetServer, recordServer } from './serverRecords.ts'
import { settings } from './settings.ts'

export interface Credentials { username: string; password: string }

export interface ServerInfo { address: string; admin: Credentials }

export interface ServerOptions { maxUploadBytes?: number }

export const firstAdministrator: Credentials = { username: 'first.admin', password: 'correct horse battery 1' }

/** The built server on its own port, with its own database, storage folder and first administrator. */
export class Server {
  private process?: ChildProcess
  private output = ''

  private constructor(
    private readonly runFolder: string,
    private readonly environment: NodeJS.ProcessEnv,
    readonly address: string,
  ) {}

  get info(): ServerInfo {
    return { address: this.address, admin: firstAdministrator }
  }

  static async start(runFolder: string, postgresPort: number, options: ServerOptions = {}): Promise<Server> {
    const folder = await mkdtemp(join(runFolder, 'server-'))
    const temporary = join(folder, 'temp')
    await mkdir(temporary)
    // Not the IP address: only for "localhost" does a browser keep a Secure cookie without HTTPS.
    const address = `http://localhost:${await freePort()}`
    const server = new Server(runFolder, {
      ...process.env,
      ASPNETCORE_ENVIRONMENT: 'Production',
      ASPNETCORE_URLS: address,
      ASPNETCORE_CONTENTROOT: settings.contentRoot,
      ASPNETCORE_WEBROOT: settings.webRoot(),
      ConnectionStrings__DefaultConnection: await createDatabase(postgresPort),
      Storage__BasePath: join(folder, 'files'),
      Storage__MaxUploadBytes: options.maxUploadBytes ? String(options.maxUploadBytes) : '',
      TEMP: temporary, TMP: temporary, TMPDIR: temporary,
    }, address)
    await server.createAdministrator()
    await server.resume()
    return server
  }

  /** Starts the program, also again after `stop`, on the same data and port. */
  async resume(): Promise<void> {
    const program = spawn('dotnet', [settings.serverProgram()], {
      env: this.environment, cwd: settings.contentRoot, windowsHide: true, stdio: ['ignore', 'pipe', 'pipe'],
    })
    this.process = program
    const keep = (data: Buffer) => { this.output = (this.output + data).slice(-20_000) }
    program.stdout.on('data', keep)
    program.stderr.on('data', keep)
    program.on('error', (error) => { this.output += error.message })
    if (program.pid) await recordServer(this.runFolder, program.pid)
    try {
      await this.waitUntilHealthy()
    } catch (error) {
      await this.stop()
      throw error
    }
  }

  async stop(): Promise<void> {
    const program = this.process
    this.process = undefined
    if (!program?.pid) return
    if (program.exitCode === null && program.signalCode === null)
      await new Promise<void>((done) => {
        program.once('exit', () => done())
        program.kill('SIGKILL')
      })
    await forgetServer(this.runFolder, program.pid)
  }

  private async createAdministrator(): Promise<void> {
    await run('dotnet', [settings.serverProgram(), 'create-admin', '--username', firstAdministrator.username],
      { env: this.environment, cwd: settings.contentRoot, input: firstAdministrator.password + '\n' })
  }

  private async waitUntilHealthy(): Promise<void> {
    const end = Date.now() + 60_000
    while (Date.now() < end && this.process?.exitCode === null) {
      const healthy = await fetch(`${this.address}/health`).then((answer) => answer.ok, () => false)
      if (healthy) return
      await new Promise((done) => setTimeout(done, 100))
    }
    throw new Error(`The server did not start.\n${this.output}`)
  }
}
