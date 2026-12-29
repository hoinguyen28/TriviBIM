/** An answer that is not a success, or no answer at all. */
export class ApiError extends Error {
  /** `status` is 0 when the server could not be reached; `fields` are the refused fields of the request. */
  constructor(readonly status: number, readonly fields: string[] = []) {
    super(status === 0 ? 'No connection' : `Refused with ${status}`)
    this.name = 'ApiError'
  }

  /** The thing does not exist (any more) for this account, or the right to it is missing. */
  get isGone() {
    return this.status === 403 || this.status === 404
  }
}

export function toApiError(status: number, body: string): ApiError {
  try {
    const { errors } = JSON.parse(body) as { errors?: Record<string, unknown> }
    return new ApiError(status, Object.keys(errors ?? {}))
  } catch {
    return new ApiError(status)
  }
}
