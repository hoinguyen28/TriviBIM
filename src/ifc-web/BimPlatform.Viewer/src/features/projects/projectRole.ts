import type { TextKey } from '../../i18n'

export const PROJECT_ROLES = ['manager', 'checker', 'engineer', 'viewer'] as const
export type ProjectRole = (typeof PROJECT_ROLES)[number]

export const roleText: Record<ProjectRole, TextKey> = {
  manager: 'roleManager', checker: 'roleChecker', engineer: 'roleEngineer', viewer: 'roleViewer',
}

/** The server decides. These only keep buttons away that it would refuse. */
export const canManage = (role: ProjectRole) => role === 'manager'
export const canUpload = (role: ProjectRole) => role === 'manager' || role === 'engineer'
