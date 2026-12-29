import { request } from '../../shared/api/request'
import type { ProjectRole } from '../projects/projectRole'
import { projectPath } from '../projects/projectsApi'

export type Member = { userId: string; username: string; displayName: string; role: ProjectRole }

const path = (projectId: string) => `${projectPath(projectId)}/members`

export const membersApi = {
  list: (projectId: string, signal?: AbortSignal) => request<Member[]>(path(projectId), { signal }),
  add: (projectId: string, username: string, role: ProjectRole) =>
    request(path(projectId), { method: 'POST', body: { username, role } }),
  setRole: (projectId: string, userId: string, role: ProjectRole) =>
    request(`${path(projectId)}/${userId}`, { method: 'PUT', body: { role } }),
  remove: (projectId: string, userId: string) => request(`${path(projectId)}/${userId}`, { method: 'DELETE' }),
}
