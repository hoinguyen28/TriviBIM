import { useRef } from 'react'
import type { Failure } from '../../shared/api/describeError'
import { useSubmit } from '../../shared/hooks/useSubmit'
import { versionsApi, type Version } from './versionsApi'

/** Lets the browser save the file of a version, so that a large one does not have to fit into memory. */
export function useDownload(projectId: string, modelId: string, onRefused: (failure: Failure) => void) {
  const wanted = useRef('')
  const { submit, busy, clear, alert } = useSubmit({
    send: async () => {
      const versionId = wanted.current
      // The browser reports a refused download to nobody, so the usual reasons are found out first.
      await versionsApi.get(projectId, modelId, versionId)
      const link = document.createElement('a')
      link.href = versionsApi.downloadAddress(projectId, modelId, versionId)
      link.download = ''
      link.click()
    },
    onRefused,
  })
  const start = (version: Version) => {
    if (busy) return
    wanted.current = version.id
    void submit()
  }
  return { start, busy, clear, alert }
}
