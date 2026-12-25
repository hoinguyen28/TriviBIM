import type { ConvertMessage, ConvertRequest } from './convert.worker'

export function isIfc(bytes: ArrayBuffer): boolean {
  const head = new TextDecoder('latin1').decode(bytes.slice(0, 256))
  return head.includes('ISO-10303-21')
}

export function convertIfc(
  bytes: ArrayBuffer,
  onProgress: (value: number) => void,
  signal: AbortSignal,
): Promise<Uint8Array<ArrayBuffer>> {
  signal.throwIfAborted()
  return new Promise((resolve, reject) => {
    const worker = new Worker(new URL('./convert.worker.ts', import.meta.url), { type: 'module' })
    const abort = () => finish(() => reject(signal.reason))
    const finish = (settle: () => void) => {
      signal.removeEventListener('abort', abort)
      worker.terminate()
      settle()
    }
    signal.addEventListener('abort', abort)
    worker.onerror = (event) => finish(() => reject(new Error(event.message || 'Worker failed')))
    worker.onmessage = ({ data }: MessageEvent<ConvertMessage>) => {
      if (data.type === 'progress') onProgress(data.value)
      else if (data.type === 'done') finish(() => resolve(data.fragments))
      else finish(() => reject(new Error(data.message)))
    }
    const wasmPath = new URL(`${import.meta.env.BASE_URL}wasm/`, document.baseURI).href
    worker.postMessage({ bytes, wasmPath } satisfies ConvertRequest, [bytes])
  })
}
