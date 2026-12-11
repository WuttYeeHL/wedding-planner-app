import { http, HttpResponse } from 'msw'
import type { UserResponse } from '../features/auth/types'
import { setAccessToken } from '../lib/authToken'
import { server } from './server'

export const testUser: UserResponse = {
  id: '6f1c2a4e-0000-4000-8000-000000000001',
  email: 'aroha@example.com',
  displayName: 'Aroha',
}

/** A token that never expires during a test run. */
export const testToken = { accessToken: 'test-token', expiresAtUtc: '2999-01-01T00:00:00Z' }

/** Starts the test signed in: stores a token and answers GET /api/auth/me with the test user. */
export function signInTestUser(user: UserResponse = testUser): void {
  setAccessToken(testToken)
  server.use(http.get('/api/auth/me', () => HttpResponse.json(user)))
}

/** A ProblemDetails response, as the API sends for errors. */
export function problemResponse(status: number, body: Record<string, unknown>) {
  return HttpResponse.json(
    { status, ...body },
    { status, headers: { 'Content-Type': 'application/problem+json' } },
  )
}
