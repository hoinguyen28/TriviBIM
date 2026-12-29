import { expect, it, vi } from 'vitest'
import { pathSegment } from '../src/shared/api/pathSegment'
import { onSessionEnd, sessionStarted, watchSession } from '../src/shared/api/sessionEnd'

it.each(['.', '..'])('never lets "%s" point to another address', (value) => {
  expect(new URL(`/versions/${pathSegment(value)}`, 'http://x').pathname).toBe('/versions/-')
})

it('keeps other values, also when they look like a path', () => {
  expect(pathSegment('a.b')).toBe('a.b')
  expect(pathSegment('../b')).toBe('..%2Fb')
})

it('tells a refusal of the present session from one of an earlier session', () => {
  const listener = vi.fn()
  const stop = onSessionEnd(listener)
  const reportOld = watchSession()
  sessionStarted()
  const report = watchSession()
  reportOld()
  report()
  stop()
  report()
  expect(listener.mock.calls).toEqual([[false], [true]])
})
