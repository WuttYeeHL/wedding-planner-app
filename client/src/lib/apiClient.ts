import { clearAccessToken, getAccessToken } from './authToken'

/** Validation messages per field, keyed by the camelCase JSON field name (for example "displayName"). */
export type FieldErrors = Record<string, string[]>

/** An error response from the API, read from its RFC 9457 ProblemDetails body. */
export class ApiError extends Error {
  readonly status: number

  /** The API's stable error code (for example "Auth.InvalidCredentials"), when it sends one. */
  readonly code: string | undefined

  /** Field validation messages from a 400 response; empty for other errors. */
  readonly fieldErrors: FieldErrors

  constructor(status: number, message: string, code: string | undefined, fieldErrors: FieldErrors) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.code = code
    this.fieldErrors = fieldErrors
  }
}

type HttpMethod = 'GET' | 'POST' | 'PUT' | 'DELETE'

interface RequestOptions {
  method?: HttpMethod
  body?: unknown
  signal?: AbortSignal
}

/**
 * Sends a request to the API with the signed-in user's token, and returns the parsed JSON body
 * (undefined for 204 No Content). Throws an {@link ApiError} for any non-2xx response.
 */
export async function apiRequest<T>(path: string, options: RequestOptions = {}): Promise<T> {
  const { method = 'GET', body, signal } = options

  const headers = new Headers({ Accept: 'application/json' })
  const token = getAccessToken()
  if (token !== null) {
    headers.set('Authorization', `Bearer ${token}`)
  }
  if (body !== undefined) {
    headers.set('Content-Type', 'application/json')
  }

  // An absolute URL: fetch in Node (the tests) cannot resolve a relative one.
  // In the browser it is the same request, and Vite's dev server proxies /api to the API.
  const url = new URL(path, window.location.origin)
  const response = await fetch(url, {
    method,
    headers,
    body: body === undefined ? undefined : JSON.stringify(body),
    signal,
  })

  if (!response.ok) {
    if (response.status === 401) {
      // The token is missing, expired or no longer accepted: sign out, so the app sends the user to log in.
      clearAccessToken()
    }

    throw await toApiError(response)
  }

  if (response.status === 204) {
    return undefined as T
  }

  return (await response.json()) as T
}

export const api = {
  get: <T>(path: string, signal?: AbortSignal) => apiRequest<T>(path, { signal }),
  post: <T>(path: string, body?: unknown) => apiRequest<T>(path, { method: 'POST', body }),
  put: <T>(path: string, body?: unknown) => apiRequest<T>(path, { method: 'PUT', body }),
  delete: (path: string) => apiRequest<void>(path, { method: 'DELETE' }),
}

interface ProblemDetails {
  title?: string
  detail?: string
  code?: string
  errors?: FieldErrors
}

async function toApiError(response: Response): Promise<ApiError> {
  const problem = await readProblemDetails(response)
  const message = problem.detail ?? problem.title ?? `Request failed with status ${response.status}.`

  return new ApiError(response.status, message, problem.code, problem.errors ?? {})
}

async function readProblemDetails(response: Response): Promise<ProblemDetails> {
  // ProblemDetails responses are "application/problem+json"; some errors (such as a bare 401) have no body.
  const contentType = response.headers.get('Content-Type') ?? ''
  if (!contentType.includes('json')) {
    return {}
  }

  try {
    return (await response.json()) as ProblemDetails
  } catch {
    return {}
  }
}
