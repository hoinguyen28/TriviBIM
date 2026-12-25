import { IfcImporter } from '@thatopen/fragments'

export type ConvertRequest = { bytes: ArrayBuffer; wasmPath: string }
export type ConvertMessage =
  | { type: 'progress'; value: number }
  | { type: 'done'; fragments: Uint8Array<ArrayBuffer> }
  | { type: 'error'; message: string }

const post = (message: ConvertMessage, transfer: Transferable[] = []) =>
  self.postMessage(message, { transfer })

self.onmessage = async ({ data }: MessageEvent<ConvertRequest>) => {
  try {
    const importer = new IfcImporter()
    importer.wasm = { path: data.wasmPath, absolute: true }
    const result = await importer.process({
      bytes: new Uint8Array(data.bytes),
      progressCallback: (value) => post({ type: 'progress', value }),
    })
    const fragments = new Uint8Array(result)
    post({ type: 'done', fragments }, [fragments.buffer])
  } catch (error) {
    post({ type: 'error', message: error instanceof Error ? error.message : String(error) })
  }
}
