import { pathSegment } from '../../shared/api/pathSegment'
import { API, request } from '../../shared/api/request'
import { upload } from '../../shared/api/upload'
import { modelPath } from '../models/modelsApi'
import type { VersionStatus } from '../models/versionStatus'

export type Version = {
  id: string
  number: number
  fileName: string
  sizeInBytes: number
  note: string | null
  status: VersionStatus
  parseErrorMessage: string | null
  uploadedBy: { userId: string; displayName: string } | null
  createdAt: string
}

const path = (projectId: string, modelId: string) => `${modelPath(projectId, modelId)}/versions`
export const versionPath = (projectId: string, modelId: string, versionId: string) =>
  `${path(projectId, modelId)}/${pathSegment(versionId)}`

export const versionsApi = {
  list: (projectId: string, modelId: string, signal?: AbortSignal) => request<Version[]>(path(projectId, modelId), { signal }),
  get: (projectId: string, modelId: string, versionId: string, signal?: AbortSignal) =>
    request<Version>(versionPath(projectId, modelId, versionId), { signal }),
  upload: (projectId: string, modelId: string, file: File, note: string, onProgress: (share: number) => void, signal: AbortSignal) => {
    const form = new FormData()
    form.append('note', note)
    form.append('file', file)
    return upload<Version>(path(projectId, modelId), form, onProgress, signal)
  },
  delete: (projectId: string, modelId: string, versionId: string) =>
    request(versionPath(projectId, modelId, versionId), { method: 'DELETE' }),
  downloadAddress: (projectId: string, modelId: string, versionId: string) =>
    `${API}${versionPath(projectId, modelId, versionId)}/download`,
}
