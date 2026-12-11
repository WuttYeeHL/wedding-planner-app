import { describe, expect, it } from 'vitest'
import { ApiError } from './apiClient'
import { getFieldErrors, getFormErrorMessage } from './apiErrors'

describe('getFieldErrors', () => {
  it('returns the field errors of an ApiError', () => {
    const error = new ApiError(400, 'Invalid', undefined, { email: ['Required.'] })

    expect(getFieldErrors(error)).toEqual({ email: ['Required.'] })
  })

  it('returns no field errors for other errors', () => {
    expect(getFieldErrors(new TypeError('Failed to fetch'))).toEqual({})
    expect(getFieldErrors(null)).toEqual({})
  })
})

describe('getFormErrorMessage', () => {
  it('returns null when there is no error', () => {
    expect(getFormErrorMessage(null)).toBeNull()
  })

  it('returns null for a validation error, whose messages go next to the fields', () => {
    const error = new ApiError(400, 'One or more validation errors occurred.', undefined, { email: ['Required.'] })

    expect(getFormErrorMessage(error)).toBeNull()
  })

  it("returns the API's message for a 4xx error", () => {
    const error = new ApiError(409, 'An account with this email already exists.', 'Auth.EmailAlreadyInUse', {})

    expect(getFormErrorMessage(error)).toBe('An account with this email already exists.')
  })

  it('returns a general message for a server error', () => {
    const error = new ApiError(500, 'An error occurred while processing your request.', undefined, {})

    expect(getFormErrorMessage(error)).toBe('Something went wrong on our side. Please try again.')
  })

  it('returns a connection message when the request never reached the API', () => {
    expect(getFormErrorMessage(new TypeError('Failed to fetch'))).toBe(
      'Could not reach the server. Check your connection and try again.',
    )
  })
})
