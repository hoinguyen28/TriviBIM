import { request } from '../../shared/api/request'
import { projectPath } from '../projects/projectsApi'
import { versionPath } from '../versions/versionsApi'

export const ELEMENT_TYPES = ['Wall', 'Door', 'Window', 'Slab', 'Column', 'Beam', 'Stair', 'Railing', 'Space', 'Roof',
  'Covering', 'Furniture', 'Opening', 'Other'] as const
export type ElementType = (typeof ELEMENT_TYPES)[number]

export type VersionRef = { projectId: string; modelId: string; versionId: string }
export type ElementItem = {
  id: string
  globalId: string
  name: string | null
  longName: string | null
  description: string | null
  ifcType: string
  storeyName: string | null
  tag: string | null
}
export type ElementDetail = ElementItem & {
  propertySets: { setName: string; properties: { name: string; value: string | null; unit: string | null }[] }[]
}
export type ElementPage = { items: ElementItem[]; totalCount: number; pageNumber: number; totalPages: number }
export type ElementQuery = { search: string; type: ElementType | ''; storey: string; tag: string; page: number }

const PAGE_SIZE = '50'

const content = ({ projectId, modelId, versionId }: VersionRef) => `${versionPath(projectId, modelId, versionId)}/content`

export const elementsApi = {
  summary: (version: VersionRef, signal?: AbortSignal) => request<{ elementCount: number }>(content(version), { signal }),
  find: (version: VersionRef, { page, ...filters }: ElementQuery, signal?: AbortSignal) => {
    const given = Object.entries(filters).map(([name, value]) => [name, value.trim()]).filter(([, value]) => value)
    const query = new URLSearchParams([...given, ['page', String(page)], ['pageSize', PAGE_SIZE]])
    return request<ElementPage>(`${content(version)}/elements?${query}`, { signal })
  },
  byGlobalId: async (version: VersionRef, globalId: string, signal?: AbortSignal) => {
    const query = new URLSearchParams({ globalId, pageSize: '1' })
    return (await request<ElementPage>(`${content(version)}/elements?${query}`, { signal })).items.at(0)
  },
  detail: (projectId: string, elementId: string, signal?: AbortSignal) =>
    request<ElementDetail>(`${projectPath(projectId)}/elements/${elementId}`, { signal }),
}
