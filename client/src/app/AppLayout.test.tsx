import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'
import { getAccessToken, setAccessToken } from '../lib/authToken'
import { signInTestUser, testToken } from '../test/auth'
import { renderWithProviders } from '../test/renderWithProviders'
import { server } from '../test/server'
import { serveTestWeddings } from '../test/weddings'
import { AppRoutes } from './AppRoutes'

describe('AppLayout', () => {
  it("shows the signed-in user's name", async () => {
    signInTestUser()
    serveTestWeddings()

    renderWithProviders(<AppRoutes />)

    expect(await screen.findByText('Aroha')).toBeInTheDocument()
  })

  it('logs out and goes to the login page', async () => {
    signInTestUser()
    serveTestWeddings()
    const user = userEvent.setup()
    renderWithProviders(<AppRoutes />)

    await user.click(await screen.findByRole('button', { name: 'Log out' }))

    expect(await screen.findByRole('heading', { name: 'Log in' })).toBeInTheDocument()
    expect(getAccessToken()).toBeNull()
  })

  it('goes to the login page when the API no longer accepts the token', async () => {
    setAccessToken(testToken)
    server.use(http.get('/api/auth/me', () => new HttpResponse(null, { status: 401 })))
    serveTestWeddings()

    renderWithProviders(<AppRoutes />)

    expect(await screen.findByRole('heading', { name: 'Log in' })).toBeInTheDocument()
    expect(getAccessToken()).toBeNull()
  })
})
