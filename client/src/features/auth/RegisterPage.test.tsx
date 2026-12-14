import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'
import { AppRoutes } from '../../app/AppRoutes'
import { getAccessToken } from '../../lib/authToken'
import { problemResponse, testToken, testUser } from '../../test/auth'
import { renderWithProviders } from '../../test/renderWithProviders'
import { server } from '../../test/server'
import { serveTestWeddings } from '../../test/weddings'

async function fillInAndSubmit() {
  const user = userEvent.setup()
  await user.type(screen.getByLabelText('Your name'), 'Aroha')
  await user.type(screen.getByLabelText('Email'), 'aroha@example.com')
  await user.type(screen.getByLabelText('Password'), 'Str0ng!Pass')
  await user.click(screen.getByRole('button', { name: 'Create account' }))
}

describe('RegisterPage', () => {
  it('creates the account, logs in and goes to the home page', async () => {
    let registered: unknown = null
    let loggedIn: unknown = null
    server.use(
      http.post('/api/auth/register', async ({ request }) => {
        registered = await request.json()
        return HttpResponse.json(testUser, { status: 201 })
      }),
      http.post('/api/auth/login', async ({ request }) => {
        loggedIn = await request.json()
        return HttpResponse.json(testToken)
      }),
      http.get('/api/auth/me', () => HttpResponse.json(testUser)),
    )
    serveTestWeddings()
    renderWithProviders(<AppRoutes />, { route: '/register' })

    await fillInAndSubmit()

    expect(await screen.findByRole('heading', { name: 'Your weddings' })).toBeInTheDocument()
    expect(registered).toEqual({ email: 'aroha@example.com', password: 'Str0ng!Pass', displayName: 'Aroha' })
    expect(loggedIn).toEqual({ email: 'aroha@example.com', password: 'Str0ng!Pass' })
    expect(getAccessToken()).toBe(testToken.accessToken)
  })

  it('shows the API message when the email is already in use', async () => {
    server.use(
      http.post('/api/auth/register', () =>
        problemResponse(409, {
          title: 'Conflict',
          detail: 'An account with this email already exists.',
          code: 'Auth.EmailAlreadyInUse',
        }),
      ),
    )
    renderWithProviders(<AppRoutes />, { route: '/register' })

    await fillInAndSubmit()

    expect(await screen.findByRole('alert')).toHaveTextContent('An account with this email already exists.')
    expect(getAccessToken()).toBeNull()
  })

  it('shows password rules from the API next to the password field', async () => {
    server.use(
      http.post('/api/auth/register', () =>
        problemResponse(400, {
          title: 'One or more validation errors occurred.',
          errors: { password: ['Passwords must have at least one non alphanumeric character.'] },
        }),
      ),
    )
    renderWithProviders(<AppRoutes />, { route: '/register' })

    await fillInAndSubmit()

    expect(await screen.findByLabelText('Password')).toHaveAccessibleDescription(
      'Passwords must have at least one non alphanumeric character.',
    )
    expect(screen.getByLabelText('Password')).toHaveAttribute('aria-invalid', 'true')
  })
})
