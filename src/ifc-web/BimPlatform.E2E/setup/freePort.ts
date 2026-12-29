import { createServer, type AddressInfo } from 'node:net'

export function freePort(): Promise<number> {
  return new Promise((done, fail) => {
    const listener = createServer()
    listener.on('error', fail)
    listener.listen(0, '127.0.0.1', () => {
      const { port } = listener.address() as AddressInfo
      listener.close(() => done(port))
    })
  })
}
