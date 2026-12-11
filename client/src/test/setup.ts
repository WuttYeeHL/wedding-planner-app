import '@testing-library/jest-dom/vitest'
import { cleanup } from '@testing-library/react'
import { afterAll, afterEach, beforeAll } from 'vitest'
import { server } from './server'

// 'error' fails a test that sends a request no handler expects, instead of letting it through silently.
beforeAll(() => {
  server.listen({ onUnhandledFrame: 'error' })
})

afterEach(() => {
  // Unmount anything rendered by a test so the next test starts with an empty DOM.
  cleanup()
  // Remove the handlers and the stored token a test added, so tests cannot affect each other.
  server.resetHandlers()
  localStorage.clear()
})

afterAll(() => {
  server.close()
})
