import { pathSegment } from '../../shared/api/pathSegment'
import { request } from '../../shared/api/request'
import { projectPath } from '../projects/projectsApi'
import type { VersionStatus } from './versionStatus'

export type Model = {
  id: string
  name: string
  versionCount: number
  latestVersion: { number: number; status: VersionStatus } | null
}

const path = (projectId: string) => `${projectPath(projectId)}/models`
export const modelPath = (projectId: string, modelId: string) => `${path(projectId)}/${pathSegment(modelId)}`

export const modelsApi = {
  list: (projectId: string, signal?: AbortSignal) => request<Model[]>(path(projectId), { signal }),
  get: (projectId: string, modelId: string, signal?: AbortSignal) => request<Model>(modelPath(projectId, modelId), { signal }),
  create: (projectId: string, name: string) => request(path(projectId), { method: 'POST', body: { name } }),
  rename: (projectId: string, modelId: string, name: string) =>
    request(modelPath(projectId, modelId), { method: 'PUT', body: { name } }),
  delete: (projectId: string, modelId: string) => request(modelPath(projectId, modelId), { method: 'DELETE' }),
}
