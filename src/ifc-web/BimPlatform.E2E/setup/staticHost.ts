import { createServer } from 'node:http'
import { readFile } from 'node:fs/promises'
import type { AddressInfo } from 'node:net'
import { extname, join, normalize, sep } from 'node:path'

const types: Record<string, string> = {
  '.html': 'text/html; charset=utf-8', '.js': 'text/javascript', '.mjs': 'text/javascript', '.css': 'text/css',
  '.wasm': 'application/wasm', '.svg': 'image/svg+xml', '.json': 'application/json',
}

/** A plain file host with the files in a subfolder, as on GitHub Pages. */
export async function hostFolder(folder: string): Promise<{ address: string; stop: () => Promise<void> }> {
  const prefix = '/some/folder/'
  const host = createServer(async (request, response) => {
    const path = decodeURIComponent(new URL(request.url!, 'http://localhost').pathname)
    const relative = path.startsWith(prefix) ? normalize(path.slice(prefix.length) || 'index.html') : '..'
    try {
      if (relative.split(sep).includes('..')) throw new Error('outside')
      const content = await readFile(join(folder, relative))
      response.writeHead(200, { 'Content-Type': types[extname(relative)] ?? 'application/octet-stream' }).end(content)
    } catch {
      response.writeHead(404).end()
    }
  })
  await new Promise<void>((done) => host.listen(0, 'localhost', done))
  return {
    address: `http://localhost:${(host.address() as AddressInfo).port}${prefix}`,
    stop: () => new Promise((done) => {
      host.close(() => done())
      host.closeAllConnections()
    }),
  }
}
