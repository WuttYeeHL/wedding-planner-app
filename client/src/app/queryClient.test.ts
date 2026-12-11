import { describe, expect, it } from 'vitest'
import { ApiError } from '../lib/apiClient'
import { shouldRetry } from './queryClient'

const apiError = (status: number) => new ApiError(status, 'Failed', undefined, {})

describe('shouldRetry', () => {
  it.each([400, 401, 404])('does not retry a %i response', (status) => {
    expect(shouldRetry(0, apiError(status))).toBe(false)
  })

  it('retries a 5xx response up to three times', () => {
    expect(shouldRetry(2, apiError(503))).toBe(true)
    expect(shouldRetry(3, apiError(503))).toBe(false)
  })

  it('retries a network error', () => {
    expect(shouldRetry(0, new TypeError('Failed to fetch'))).toBe(true)
  })
})
