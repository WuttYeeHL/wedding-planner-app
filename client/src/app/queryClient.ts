import { QueryClient } from '@tanstack/react-query'
import { ApiError } from '../lib/apiClient'

const maxRetries = 3

/**
 * Retries a failed query only when trying again could help: network errors and 5xx responses.
 * A 4xx (bad request, not signed in, not found) gives the same answer every time.
 */
export function shouldRetry(failureCount: number, error: Error): boolean {
  if (error instanceof ApiError && error.status < 500) {
    return false
  }

  return failureCount < maxRetries
}

export function createQueryClient(): QueryClient {
  return new QueryClient({
    defaultOptions: {
      queries: { retry: shouldRetry },
    },
  })
}
