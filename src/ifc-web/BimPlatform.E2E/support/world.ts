import type { Credentials } from '../setup/server.ts'
import { ApiClient } from './api/apiClient.ts'
import type { Account, Member, Model, Project, Role, Version, VersionStatus } from './api/types.ts'
import { smallIfc } from './data/ifc.ts'
import { goodPassword, unique } from './data/names.ts'

/** Prepares data through the HTTP API of one server. Everything gets a new name, so tests do not meet. */
export class World {
  private constructor(readonly address: string, readonly adminCredentials: Credentials, readonly admin: ApiClient) {}

  static async on(address: string, admin: Credentials): Promise<World> {
    return new World(address, admin, await new ApiClient(address).signIn(admin))
  }

  as = (account: Credentials) => new ApiClient(this.address).signIn(account)

  async account(options: { displayName?: string; isAdmin?: boolean; username?: string } = {}): Promise<Account> {
    const { username = unique(10), displayName = `Person ${unique()}`, isAdmin = false } = options
    const password = goodPassword()
    const user = await this.admin.post<{ userId: string }>('/users', { username, displayName, password, isAdmin })
    return { userId: user.userId, username, displayName, password }
  }

  async project(options: { name?: string; description?: string; members?: Partial<Record<Role, Account | Account[]>> } = {}): Promise<Project> {
    const { name = `Project ${unique()}`, description = '', members = {} } = options
    const project = await this.admin.post<Project>('/projects', { name, description })
    for (const [role, accounts] of Object.entries(members))
      for (const account of [accounts].flat()) await this.addMember(project, account, role as Role)
    return project
  }

  /** A new account with this role in a new project. */
  async member(role: Role, options: { name?: string; description?: string } = {}): Promise<{ account: Account; project: Project }> {
    const account = await this.account()
    return { account, project: await this.project({ ...options, members: { [role]: account } }) }
  }

  addMember = (project: Project, account: Account, role: Role) =>
    this.admin.post<Member>(`/projects/${project.id}/members`, { username: account.username, role })

  changeRole = (project: Project, account: Account, role: Role) =>
    this.admin.put<Member>(`/projects/${project.id}/members/${account.userId}`, { role })

  removeMember = (project: Project, account: Account) =>
    this.admin.delete(`/projects/${project.id}/members/${account.userId}`)

  /** The first administrator creates all projects and so is a manager of them, until this is called. */
  async removeCreator(project: Project): Promise<void> {
    const { userId } = await this.admin.get<{ userId: string }>('/auth/me')
    await this.admin.delete(`/projects/${project.id}/members/${userId}`)
  }

  members = (project: Project) => this.admin.get<Member[]>(`/projects/${project.id}/members`)

  model = (project: Project, name = `Model ${unique()}`) =>
    this.admin.post<Model>(`/projects/${project.id}/models`, { name })

  models = (project: Project) => this.admin.get<Model[]>(`/projects/${project.id}/models`)

  versions = (project: Project, model: Model) =>
    this.admin.get<Version[]>(`/projects/${project.id}/models/${model.id}/versions`)

  async upload(project: Project, model: Model, options: {
    content?: Buffer; fileName?: string; note?: string; by?: ApiClient
  } = {}): Promise<Version> {
    const { content = smallIfc(), fileName = `${unique()}.ifc`, note = '', by = this.admin } = options
    const form = new FormData()
    form.append('note', note)
    form.append('file', new Blob([new Uint8Array(content)]), fileName)
    return by.post<Version>(`/projects/${project.id}/models/${model.id}/versions`, form)
  }

  /** Uploads a version and waits until the server has read it. */
  async readVersion(project: Project, model: Model, options: Parameters<World['upload']>[2] & { status?: VersionStatus } = {}): Promise<Version> {
    const version = await this.upload(project, model, options)
    const end = Date.now() + 40_000
    while (Date.now() < end) {
      const now = (await this.versions(project, model)).find((v) => v.id === version.id)!
      if (now.status === 'Parsed' || now.status === 'Failed') {
        if (now.status === (options.status ?? 'Parsed')) return now
        throw new Error(`Setup: the version is ${now.status}: ${now.parseErrorMessage}`)
      }
      await new Promise((done) => setTimeout(done, 100))
    }
    throw new Error('Setup: the server did not read the version.')
  }

  /** A model with one version that is ready. */
  async readyModel(project: Project, options: Parameters<World['upload']>[2] & { name?: string } = {}): Promise<{ model: Model; version: Version }> {
    const model = await this.model(project, options.name)
    return { model, version: await this.readVersion(project, model, options) }
  }

  device = async (account: Account, deviceName: string) => {
    const answer = await new ApiClient(this.address).send('POST', '/auth/token',
      { username: account.username, password: account.password, deviceName })
    if (!answer.ok) throw new Error(`Setup: no token, ${answer.status}`)
    return await answer.json() as { token: string; tokenId: string }
  }
}
