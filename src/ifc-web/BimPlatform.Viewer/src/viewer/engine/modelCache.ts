// Bump when the engine or the importer settings change: old entries then stop matching.
const VERSION = 'v1-3.6.2-0.0.81'
const FOLDER = 'converted-models'
const MAX_BYTES = 300 * 1024 * 1024

export type CacheEntry = { name: string; size: number; lastModified: number }

export function entriesToEvict(entries: CacheEntry[], maxBytes: number): string[] {
  const evicted: string[] = []
  let total = 0
  for (const entry of [...entries].sort((a, b) => b.lastModified - a.lastModified)) {
    total += entry.size
    if (total > maxBytes) evicted.push(entry.name)
  }
  return evicted
}

// Hashing and the private file system need a secure context (https or localhost).
const available = () => Boolean(globalThis.crypto?.subtle && navigator.storage?.getDirectory)

async function folder() {
  const root = await navigator.storage.getDirectory()
  return root.getDirectoryHandle(FOLDER, { create: true })
}

export async function cacheKey(bytes: ArrayBuffer): Promise<string | null> {
  if (!available()) return null
  const digest = new Uint8Array(await crypto.subtle.digest('SHA-256', bytes))
  return `${VERSION}-${Array.from(digest, (b) => b.toString(16).padStart(2, '0')).join('')}.frag`
}

export async function readCache(key: string | null): Promise<Uint8Array<ArrayBuffer> | null> {
  if (!key) return null
  try {
    const file = await (await (await folder()).getFileHandle(key)).getFile()
    return file.size > 0 ? new Uint8Array(await file.arrayBuffer()) : null
  } catch {
    return null
  }
}

export async function writeCache(key: string | null, data: Uint8Array<ArrayBuffer>): Promise<void> {
  if (!key || data.byteLength > MAX_BYTES) return
  try {
    const dir = await folder()
    const stream = await (await dir.getFileHandle(key, { create: true })).createWritable()
    await stream.write(data)
    await stream.close()
    const entries: CacheEntry[] = []
    for await (const [name, handle] of dir.entries()) {
      if (handle.kind !== 'file') continue
      const file = await (handle as FileSystemFileHandle).getFile()
      entries.push({ name, size: file.size, lastModified: file.lastModified })
    }
    for (const name of entriesToEvict(entries, MAX_BYTES)) await dir.removeEntry(name)
  } catch (error) {
    console.warn('[modelCache] not saved:', error)
  }
}

export async function clearCache(): Promise<void> {
  if (!available()) return
  const root = await navigator.storage.getDirectory()
  await root.removeEntry(FOLDER, { recursive: true }).catch(() => {})
}
