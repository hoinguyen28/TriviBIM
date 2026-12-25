import { convertIfc, isIfc } from './convert'
import { cacheKey, readCache, writeCache } from './modelCache'

export type LoadedModel = { data: Uint8Array<ArrayBuffer>; fromCache: boolean }

export class NotIfcError extends Error {}

export async function loadIfcBlob(
  blob: Blob,
  onProgress: (value: number) => void,
  signal: AbortSignal,
): Promise<LoadedModel> {
  const bytes = await blob.arrayBuffer()
  if (!isIfc(bytes)) throw new NotIfcError('Not an IFC (STEP) file')
  const key = await cacheKey(bytes)
  const cached = await readCache(key)
  signal.throwIfAborted()
  if (cached) return { data: cached, fromCache: true }
  const data = await convertIfc(bytes, onProgress, signal)
  // The engine takes ownership of the buffer it loads, so the cache writes its own copy.
  void writeCache(key, data.slice())
  return { data, fromCache: false }
}
