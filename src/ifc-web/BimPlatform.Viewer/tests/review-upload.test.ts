import { afterEach, expect, it, vi } from 'vitest'
import { upload } from '../src/shared/api/upload'

class FakeRequest {
  static last: FakeRequest
  status = 0
  responseText = ''
  upload: { onprogress?: unknown } = {}
  onload?: () => void
  onloadend?: () => void
  constructor() { FakeRequest.last = this }
  open() {}
  setRequestHeader() {}
  send() {}
  abort() {}
}

afterEach(() => { vi.unstubAllGlobals() })

it('A6.5 an upload that is answered with something other than JSON ends with an error', async () => {
  vi.stubGlobal('XMLHttpRequest', FakeRequest)
  const outcome = upload('/x', new FormData(), () => {}, new AbortController().signal).then(() => 'done', () => 'failed')
  Object.assign(FakeRequest.last, { status: 200, responseText: '<html>Sign in to the network</html>' })
  try { FakeRequest.last.onload!() } catch { /* The browser reports it to the console only. */ }
  FakeRequest.last.onloadend!()
  const never = new Promise((done) => setTimeout(done, 200, 'still busy'))
  expect(await Promise.race([outcome, never])).toBe('failed')
})
