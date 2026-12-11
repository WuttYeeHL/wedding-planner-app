import { ApiError, type FieldErrors } from './apiClient'

/** The field validation messages in an error, or none when it is not a validation error. */
export function getFieldErrors(error: unknown): FieldErrors {
  return error instanceof ApiError ? error.fieldErrors : {}
}

/**
 * A message to show above a form, or null when there is nothing to add:
 * validation errors are shown next to their fields instead.
 */
export function getFormErrorMessage(error: unknown): string | null {
  if (error === null || error === undefined) {
    return null
  }

  if (error instanceof ApiError) {
    if (Object.keys(error.fieldErrors).length > 0) {
      return null
    }

    // 5xx messages come from the server's generic error page and mean nothing to the user.
    return error.status >= 500 ? 'Something went wrong on our side. Please try again.' : error.message
  }

  // fetch itself failed: the API is down or the user is offline.
  return 'Could not reach the server. Check your connection and try again.'
}
