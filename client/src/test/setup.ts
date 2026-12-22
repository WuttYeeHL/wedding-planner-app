import '@testing-library/jest-dom/vitest'
import { cleanup } from '@testing-library/react'
import { afterAll, afterEach, beforeAll } from 'vitest'
import { server } from './server'

// jsdom has <dialog> and its open property, and hides a dialog that is not open, but not showModal() or close().
// These stand-ins open and close it, so components and tests use the same calls as in a browser.
// They do not imitate the browser's modal behaviour (inert page, focus kept inside, Esc to close).
HTMLDialogElement.prototype.showModal ??= function (this: HTMLDialogElement) {
  this.open = true
}
HTMLDialogElement.prototype.close ??= function (this: HTMLDialogElement) {
  if (this.open) {
    this.open = false
    this.dispatchEvent(new Event('close'))
  }
}

// Requests no handler expects are counted here and fail the test in afterEach. MSW's 'error' setting alone
// only logs and fails the fetch, which the app shows as an error message, so the test itself could still pass.
let unhandledRequests = 0

beforeAll(() => {
  server.listen({
    onUnhandledFrame: ({ defaults }) => {
      // Logs MSW's message, which names the method and URL. Vitest prints it once the test fails.
      defaults.error()
      unhandledRequests++
    },
  })
})

afterEach(() => {
  // Unmount anything rendered by a test so the next test starts with an empty DOM.
  cleanup()
  // Remove the handlers and the stored token a test added, so tests cannot affect each other.
  server.resetHandlers()
  localStorage.clear()

  // Reset before throwing, so one failing test does not fail the next one too.
  const count = unhandledRequests
  unhandledRequests = 0
  if (count > 0) {
    // An error thrown in afterEach fails the test that just ran.
    throw new Error(`${count} request(s) had no MSW handler. See the [MSW] messages above.`)
  }
})

afterAll(() => {
  server.close()
})
