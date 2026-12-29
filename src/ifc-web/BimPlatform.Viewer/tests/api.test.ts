import { afterEach, describe, expect, it, vi } from 'vitest'
import { ApiError } from '../src/shared/api/ApiError'
import { describeError } from '../src/shared/api/describeError'
import { request } from '../src/shared/api/request'
import { onSessionEnd } from '../src/shared/api/sessionEnd'

const answer = (status: number, body = '') => vi.stubGlobal('fetch', vi.fn(async () => new Response(status === 204 ? null : body, { status })))
const failure = (promise: Promise<unknown>) => promise.then(() => { throw new Error('succeeded') }, (error: unknown) => error)

afterEach(() => vi.unstubAllGlobals())

describe('request', () => {
  it('marks what changes something as sent by the page', async () => {
    answer(204)
    await request('/x', { method: 'POST', body: { a: 1 } })
    await request('/x')
    const headers = vi.mocked(fetch).mock.calls.map(([, init]) => init!.headers)
    expect(headers).toEqual([{ 'X-CSRF': '1', 'Content-Type': 'application/json' }, {}])
  })

  it('tells the refused fields', async () => {
    answer(422, JSON.stringify({ title: 'No', errors: { username: ['Bad'] } }))
    expect(await failure(request('/x'))).toMatchObject({ status: 422, fields: ['username'] })
  })

  it('takes a success that is no JSON for a broken connection', async () => {
    answer(200, '<html>')
    expect(await failure(request('/x'))).toMatchObject({ status: 0 })
  })

  it('reports the end of the session, except where 401 is an answer', async () => {
    const ended = vi.fn()
    const stop = onSessionEnd(ended)
    answer(401)
    await failure(request('/x', { expects401: true }))
    expect(ended).not.toHaveBeenCalled()
    await failure(request('/x'))
    expect(ended).toHaveBeenCalledOnce()
    stop()
  })
})

describe('message for an error', () => {
  it('stands at the field when the form knows it', () => {
    expect(describeError(new ApiError(422, ['name', 'other']), { fields: { name: 'modelNameInvalid' } }))
      .toEqual({ fields: { name: 'modelNameInvalid' } })
  })

  it('is about the form when no field is known', () => {
    expect(describeError(new ApiError(422, ['other']), { fields: { name: 'modelNameInvalid' } }).alert).toBe('errorRefusedInput')
  })

  it('prefers what the status means for the action', () => {
    expect(describeError(new ApiError(409), { status: { 409: 'modelNameTaken' } }).alert).toBe('modelNameTaken')
    expect(describeError(new ApiError(409)).alert).toBe('errorUnexpected')
    expect(describeError(new TypeError('x')).alert).toBe('errorUnexpected')
  })
})
