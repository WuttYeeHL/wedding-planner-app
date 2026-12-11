import { describe, expect, it, vi } from 'vitest'
import { clearAccessToken, getAccessToken, setAccessToken, subscribeToAccessToken } from './authToken'

const now = Date.parse('2026-12-11T10:00:00Z')

describe('authToken', () => {
  it('returns null when no token is stored', () => {
    expect(getAccessToken(now)).toBeNull()
  })

  it('returns the stored token while it has not expired', () => {
    setAccessToken({ accessToken: 'token-123', expiresAtUtc: '2026-12-11T11:00:00Z' })

    expect(getAccessToken(now)).toBe('token-123')
  })

  it('returns null once the token has expired', () => {
    setAccessToken({ accessToken: 'token-123', expiresAtUtc: '2026-12-11T09:59:59Z' })

    expect(getAccessToken(now)).toBeNull()
  })

  it('returns null when the stored value is not a valid token', () => {
    localStorage.setItem('weddingPlanner.auth', 'not json')

    expect(getAccessToken(now)).toBeNull()
  })

  it('returns null after the token is cleared', () => {
    setAccessToken({ accessToken: 'token-123', expiresAtUtc: '2026-12-11T11:00:00Z' })

    clearAccessToken()

    expect(getAccessToken(now)).toBeNull()
  })

  it('notifies subscribers when the token is set or cleared', () => {
    const listener = vi.fn()
    const unsubscribe = subscribeToAccessToken(listener)

    setAccessToken({ accessToken: 'token-123', expiresAtUtc: '2026-12-11T11:00:00Z' })
    clearAccessToken()
    unsubscribe()

    expect(listener).toHaveBeenCalledTimes(2)
  })

  it('does not notify subscribers when clearing with no token stored', () => {
    const listener = vi.fn()
    const unsubscribe = subscribeToAccessToken(listener)

    clearAccessToken()
    unsubscribe()

    expect(listener).not.toHaveBeenCalled()
  })

  it('stops notifying after unsubscribing', () => {
    const listener = vi.fn()
    const unsubscribe = subscribeToAccessToken(listener)

    unsubscribe()
    setAccessToken({ accessToken: 'token-123', expiresAtUtc: '2026-12-11T11:00:00Z' })

    expect(listener).not.toHaveBeenCalled()
  })
})
