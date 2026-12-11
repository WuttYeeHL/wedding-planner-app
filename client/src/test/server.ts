import { setupServer } from 'msw/node'

/**
 * The fake API for tests. It starts with no handlers: each test adds the responses it needs
 * with server.use(...), and they are removed after the test (see setup.ts).
 */
export const server = setupServer()
