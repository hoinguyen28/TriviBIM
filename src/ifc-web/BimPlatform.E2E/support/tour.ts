import type { Account, Model, Project, UserItem, Version } from './api/types.ts'
import { addresses } from './addresses.ts'
import { ifcFile } from './data/ifc.ts'
import { unique } from './data/names.ts'
import type { World } from './world.ts'

export interface TourPage {
  name: string
  address: string
  /** Who opens it. */
  account: Account
  /** A text that is there as soon as the data has arrived. */
  content: string
  /** What the level-1 heading contains. */
  heading?: string
}

export const tourPageNames = ['projects', 'project', 'members', 'model', 'version', 'accounts', 'account'] as const
export type TourPageName = typeof tourPageNames[number]

/** One project with everything in it, seen by its manager. Tests that use it only read. */
export interface Tour {
  manager: Account
  administrator: Account
  project: Project
  model: Model
  version: Version
  /** The value of a property of the only element. */
  propertyValue: string
  pages: Record<TourPageName, TourPage>
  /** Texts that people entered and that these pages show. */
  userTexts: () => Promise<string[]>
}

export async function createTour(world: World): Promise<Tour> {
  const { account: manager, project } = await world.member('manager', { description: `Beschreibung ${unique()}` })
  const administrator = await world.account({ isAdmin: true })
  const note = `Notiz ${unique()}`
  const element = `Wand ${unique()}`
  const storey = `Ebene ${unique()}`
  const propertyValue = `Wert ${unique()}`
  const deviceName = `Laptop ${unique()}`
  const content = ifcFile([{
    type: 'IFCWALL', name: element, tag: 'T-1', properties: [{ name: 'Eigenschaft', type: 'IFCLABEL', value: propertyValue }],
    box: { x: 0, y: 0, z: 0, width: 4000, depth: 4000, height: 4000 },
  }], [storey])
  const { model, version } = await world.readyModel(project, { content, note })
  await world.device(manager, deviceName)

  const at = (name: TourPageName, address: string, text: string, heading?: string, account = manager): TourPage =>
    ({ name, address, account, content: text, heading })
  return {
    manager, administrator, project, model, version, propertyValue,
    pages: {
      projects: at('projects', addresses.projects, project.name),
      project: at('project', addresses.project(project), model.name, project.name),
      members: at('members', addresses.members(project), manager.username, project.name),
      model: at('model', addresses.model(project, model), version.fileName, model.name),
      version: at('version', addresses.version(project, model, version), element, model.name),
      accounts: at('accounts', addresses.accounts, administrator.username, undefined, administrator),
      account: at('account', addresses.account, deviceName),
    },
    userTexts: async () => {
      const users = await world.admin.get<UserItem[]>('/users')
      return [
        project.name, project.description, model.name, version.fileName, note, element, storey, deviceName, propertyValue,
        'Eigenschaft', 'Pset_Test', 'IfcWall', 'IFCWALL', ...users.flatMap((user) => [user.username, user.displayName]),
      ].sort((a, b) => b.length - a.length)
    },
  }
}
