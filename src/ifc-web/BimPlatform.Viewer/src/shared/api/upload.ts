import { ApiError, toApiError } from './ApiError'
import { API, WRITE_HEADERS } from './request'
import { watchSession } from './sessionEnd'

/** Sends a form with files. `fetch` cannot report how much has been sent, so this uses XMLHttpRequest. */
export function upload<T>(
  path: string,
  form: FormData,
  onProgress: (share: number) => void,
  signal: AbortSignal,
): Promise<T> {
  return new Promise((resolve, reject) => {
    signal.throwIfAborted()
    const reportSessionEnd = watchSession()
    const xhr = new XMLHttpRequest()
    const abort = () => xhr.abort()
    signal.addEventListener('abort', abort)
    xhr.upload.onprogress = (event) => { if (event.lengthComputable) onProgress(event.loaded / event.total) }
    xhr.onload = () => {
      if (xhr.status >= 200 && xhr.status < 300) {
        try {
          resolve(JSON.parse(xhr.responseText) as T)
        } catch {
          reject(new ApiError(0))
        }
        return
      }
      if (xhr.status === 401) reportSessionEnd()
      reject(toApiError(xhr.status, xhr.responseText))
    }
    xhr.onerror = () => reject(new ApiError(0))
    xhr.onabort = () => reject(signal.reason)
    xhr.onloadend = () => signal.removeEventListener('abort', abort)
    xhr.open('POST', API + path)
    for (const [name, value] of Object.entries(WRITE_HEADERS)) xhr.setRequestHeader(name, value)
    xhr.send(form)
  })
}
