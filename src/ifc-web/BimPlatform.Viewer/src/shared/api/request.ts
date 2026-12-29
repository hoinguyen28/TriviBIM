import { ApiError, toApiError } from './ApiError'
import { watchSession } from './sessionEnd'

export const API = '/api/v1'
export const WRITE_HEADERS = { 'X-CSRF': '1' }

type Options = {
  method?: 'GET' | 'POST' | 'PUT' | 'DELETE'
  body?: unknown
  signal?: AbortSignal
  /** Sign-in and the first session check: 401 is an answer there, not the end of a session. */
  expects401?: boolean
}

export async function request<T = void>(path: string, options: Options = {}): Promise<T> {
  const response = await send(path, options)
  try {
    return (response.status === 204 ? undefined : await response.json()) as T
  } catch {
    options.signal?.throwIfAborted()
    throw new ApiError(0)
  }
}

export async function send(path: string, { method = 'GET', body, signal, expects401 }: Options = {}): Promise<Response> {
  const reportSessionEnd = watchSession()
  let response: Response
  let refusal = ''
  try {
    response = await fetch(API + path, {
      method,
      signal,
      headers: {
        ...(method === 'GET' ? {} : WRITE_HEADERS),
        ...(body === undefined ? {} : { 'Content-Type': 'application/json' }),
      },
      body: body === undefined ? undefined : JSON.stringify(body),
    })
    if (!response.ok) refusal = await response.text()
  } catch {
    signal?.throwIfAborted()
    throw new ApiError(0)
  }
  if (response.ok) return response
  if (response.status === 401 && !expects401) reportSessionEnd()
  throw toApiError(response.status, refusal)
}
