import { pathSegment } from '../../shared/api/pathSegment'
import { request } from '../../shared/api/request'
import type { ProjectRole } from './projectRole'

export type Project = { id: string; name: string; description: string | null; role: ProjectRole; modelCount: number }
export type ProjectInput = { name: string; description: string }

export const projectPath = (projectId: string) => `/projects/${pathSegment(projectId)}`

export const projectsApi = {
  list: (signal?: AbortSignal) => request<Project[]>('/projects', { signal }),
  get: (projectId: string, signal?: AbortSignal) => request<Project>(projectPath(projectId), { signal }),
  create: (input: ProjectInput) => request('/projects', { method: 'POST', body: input }),
  update: (projectId: string, input: ProjectInput) => request(projectPath(projectId), { method: 'PUT', body: input }),
  delete: (projectId: string) => request(projectPath(projectId), { method: 'DELETE' }),
}
