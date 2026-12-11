import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'
import { server } from '../test/server'
import { ApiError, api } from './apiClient'
import { getAccessToken, setAccessToken } from './authToken'

const validToken = { accessToken: 'token-123', expiresAtUtc: '2999-01-01T00:00:00Z' }

/** Runs the request and returns the ApiError it throws, failing the test if it does not throw one. */
async function catchApiError(request: Promise<unknown>): Promise<ApiError> {
  try {
    await request
  } catch (error) {
    if (error instanceof ApiError) {
      return error
    }
    throw error
  }
  throw new Error('Expected the request to fail with an ApiError.')
}

describe('apiClient', () => {
  it('sends the access token as a bearer token when signed in', async () => {
    setAccessToken(validToken)
    let authorization: string | null = null
    server.use(
      http.get('/api/auth/me', ({ request }) => {
        authorization = request.headers.get('Authorization')
        return HttpResponse.json({})
      }),
    )

    await api.get('/api/auth/me')

    expect(authorization).toBe('Bearer token-123')
  })

  it('sends no Authorization header when signed out', async () => {
    let hasAuthorization = true
    server.use(
      http.get('/api/weddings', ({ request }) => {
        hasAuthorization = request.headers.has('Authorization')
        return HttpResponse.json([])
      }),
    )

    await api.get('/api/weddings')

    expect(hasAuthorization).toBe(false)
  })

  it('sends the body as JSON and returns the parsed response', async () => {
    let received: unknown = null
    let contentType: string | null = null
    server.use(
      http.post('/api/weddings', async ({ request }) => {
        received = await request.json()
        contentType = request.headers.get('Content-Type')
        return HttpResponse.json({ id: 'wedding-1', name: 'Our wedding' }, { status: 201 })
      }),
    )

    const result = await api.post<{ id: string; name: string }>('/api/weddings', { name: 'Our wedding' })

    expect(received).toEqual({ name: 'Our wedding' })
    expect(contentType).toBe('application/json')
    expect(result).toEqual({ id: 'wedding-1', name: 'Our wedding' })
  })

  it('returns undefined for 204 No Content', async () => {
    server.use(http.delete('/api/weddings/w1/events/e1', () => new HttpResponse(null, { status: 204 })))

    const result = await api.delete('/api/weddings/w1/events/e1')

    expect(result).toBeUndefined()
  })

  it('turns a validation problem into field errors', async () => {
    server.use(
      http.post('/api/auth/register', () =>
        HttpResponse.json(
          {
            title: 'One or more validation errors occurred.',
            status: 400,
            errors: { displayName: ['Display name is required.'] },
          },
          { status: 400, headers: { 'Content-Type': 'application/problem+json' } },
        ),
      ),
    )

    const error = await catchApiError(api.post('/api/auth/register', {}))

    expect(error.status).toBe(400)
    expect(error.message).toBe('One or more validation errors occurred.')
    expect(error.fieldErrors).toEqual({ displayName: ['Display name is required.'] })
  })

  it('reads the error code and detail from a problem response', async () => {
    server.use(
      http.post('/api/auth/register', () =>
        HttpResponse.json(
          { title: 'Conflict', status: 409, detail: 'An account with this email already exists.', code: 'Auth.EmailAlreadyInUse' },
          { status: 409, headers: { 'Content-Type': 'application/problem+json' } },
        ),
      ),
    )

    const error = await catchApiError(api.post('/api/auth/register', {}))

    expect(error.status).toBe(409)
    expect(error.code).toBe('Auth.EmailAlreadyInUse')
    expect(error.message).toBe('An account with this email already exists.')
    expect(error.fieldErrors).toEqual({})
  })

  it('uses a generic message when the error response has no body', async () => {
    server.use(http.get('/api/weddings', () => new HttpResponse(null, { status: 500 })))

    const error = await catchApiError(api.get('/api/weddings'))

    expect(error.status).toBe(500)
    expect(error.message).toBe('Request failed with status 500.')
    expect(error.code).toBeUndefined()
  })

  it('signs out when the API answers 401', async () => {
    setAccessToken(validToken)
    server.use(http.get('/api/auth/me', () => new HttpResponse(null, { status: 401 })))

    const error = await catchApiError(api.get('/api/auth/me'))

    expect(error.status).toBe(401)
    expect(getAccessToken()).toBeNull()
  })
})
