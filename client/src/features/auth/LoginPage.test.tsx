import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'
import { AppRoutes } from '../../app/AppRoutes'
import { getAccessToken } from '../../lib/authToken'
import { problemResponse, signInTestUser, testToken, testUser } from '../../test/auth'
import { renderWithProviders } from '../../test/renderWithProviders'
import { server } from '../../test/server'
import { serveTestWeddings } from '../../test/weddings'

describe('LoginPage', () => {
  it('sends a signed-out user to the login page', async () => {
    renderWithProviders(<AppRoutes />, { route: '/' })

    expect(await screen.findByRole('heading', { name: 'Log in' })).toBeInTheDocument()
  })

  it('logs in and returns the user to the page they were going to', async () => {
    let received: unknown = null
    server.use(
      http.post('/api/auth/login', async ({ request }) => {
        received = await request.json()
        return HttpResponse.json(testToken)
      }),
      http.get('/api/auth/me', () => HttpResponse.json(testUser)),
    )
    serveTestWeddings()
    const user = userEvent.setup()
    renderWithProviders(<AppRoutes />, { route: '/' })

    await user.type(await screen.findByLabelText('Email'), 'aroha@example.com')
    await user.type(screen.getByLabelText('Password'), 'Str0ng!Pass')
    await user.click(screen.getByRole('button', { name: 'Log in' }))

    expect(await screen.findByRole('heading', { name: 'Your weddings' })).toBeInTheDocument()
    expect(received).toEqual({ email: 'aroha@example.com', password: 'Str0ng!Pass' })
    expect(getAccessToken()).toBe(testToken.accessToken)
  })

  it('shows the API message when the credentials are wrong', async () => {
    server.use(
      http.post('/api/auth/login', () =>
        problemResponse(401, { title: 'Unauthorized', detail: 'Email or password is incorrect.', code: 'Auth.InvalidCredentials' }),
      ),
    )
    const user = userEvent.setup()
    renderWithProviders(<AppRoutes />, { route: '/login' })

    await user.type(screen.getByLabelText('Email'), 'aroha@example.com')
    await user.type(screen.getByLabelText('Password'), 'wrong-password')
    await user.click(screen.getByRole('button', { name: 'Log in' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Email or password is incorrect.')
    expect(getAccessToken()).toBeNull()
  })

  it('shows validation messages next to their fields', async () => {
    server.use(
      http.post('/api/auth/login', () =>
        problemResponse(400, {
          title: 'One or more validation errors occurred.',
          errors: { email: ["'Email' must not be empty."], password: ["'Password' must not be empty."] },
        }),
      ),
    )
    const user = userEvent.setup()
    renderWithProviders(<AppRoutes />, { route: '/login' })

    await user.click(screen.getByRole('button', { name: 'Log in' }))

    expect(await screen.findByLabelText('Email')).toHaveAccessibleDescription("'Email' must not be empty.")
    expect(screen.getByLabelText('Password')).toHaveAccessibleDescription("'Password' must not be empty.")
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  })

  it('sends a signed-in user on to the home page', async () => {
    signInTestUser()
    serveTestWeddings()

    renderWithProviders(<AppRoutes />, { route: '/login' })

    expect(await screen.findByRole('heading', { name: 'Your weddings' })).toBeInTheDocument()
  })
})
