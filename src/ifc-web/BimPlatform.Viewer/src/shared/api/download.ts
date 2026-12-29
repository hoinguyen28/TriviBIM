import { ApiError } from './ApiError'
import { send } from './request'

/** Reads a file into memory. `onProgress` gets the share that has arrived, from 0 to 1. */
export async function download(path: string, onProgress: (share: number) => void, signal: AbortSignal): Promise<Blob> {
  const response = await send(path, { signal })
  const total = Number(response.headers.get('Content-Length'))
  const parts: Uint8Array<ArrayBuffer>[] = []
  let received = 0
  try {
    for await (const part of response.body!) {
      parts.push(part)
      received += part.length
      if (total > 0) onProgress(Math.min(received / total, 1))
    }
  } catch {
    signal.throwIfAborted()
    throw new ApiError(0)
  }
  return new Blob(parts)
}
