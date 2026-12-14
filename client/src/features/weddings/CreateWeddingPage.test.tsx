import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { Route, Routes, useParams } from 'react-router'
import { describe, expect, it } from 'vitest'
import { AppRoutes } from '../../app/AppRoutes'
import { problemResponse, signInTestUser } from '../../test/auth'
import { renderWithProviders } from '../../test/renderWithProviders'
import { server } from '../../test/server'
import { testWedding } from '../../test/weddings'
import { CreateWeddingPage } from './CreateWeddingPage'

/** Stands in for the wedding details page, to show where the form went after saving. */
function WeddingPageStub() {
  const { weddingId } = useParams()
  return <h1>Wedding {weddingId}</h1>
}

/** The form at /weddings/new, with the stub at /weddings/:weddingId. */
function renderCreatePage() {
  renderWithProviders(
    <Routes>
      <Route path="/weddings/new" element={<CreateWeddingPage />} />
      <Route path="/weddings/:weddingId" element={<WeddingPageStub />} />
    </Routes>,
    { route: '/weddings/new' },
  )
}

function captureCreateRequest() {
  const captured: { body: unknown } = { body: null }
  server.use(
    http.post('/api/weddings', async ({ request }) => {
      captured.body = await request.json()
      return HttpResponse.json(testWedding, { status: 201 })
    }),
  )
  return captured
}

describe('CreateWeddingPage', () => {
  it('is at /weddings/new for a signed-in user', async () => {
    signInTestUser()

    renderWithProviders(<AppRoutes />, { route: '/weddings/new' })

    expect(await screen.findByRole('heading', { name: 'Plan a new wedding' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Cancel' })).toHaveAttribute('href', '/weddings')
  })

  it("creates the wedding and goes to the new wedding's page", async () => {
    const captured = captureCreateRequest()
    const user = userEvent.setup()
    renderCreatePage()

    await user.type(screen.getByLabelText('Wedding name'), 'Aroha & Tom')
    await user.type(screen.getByLabelText('Wedding date (optional)'), '2027-03-20')
    await user.type(screen.getByLabelText('Total budget (NZD)'), '25000.50')
    await user.click(screen.getByRole('button', { name: 'Create wedding' }))

    expect(await screen.findByRole('heading', { name: `Wedding ${testWedding.id}` })).toBeInTheDocument()
    expect(captured.body).toEqual({ name: 'Aroha & Tom', weddingDate: '2027-03-20', totalBudget: 25000.5 })
  })

  it('sends no date and a $0 budget when those are left empty', async () => {
    const captured = captureCreateRequest()
    const user = userEvent.setup()
    renderCreatePage()

    await user.type(screen.getByLabelText('Wedding name'), 'Aroha & Tom')
    await user.click(screen.getByRole('button', { name: 'Create wedding' }))

    await screen.findByRole('heading', { name: `Wedding ${testWedding.id}` })
    expect(captured.body).toEqual({ name: 'Aroha & Tom', weddingDate: null, totalBudget: 0 })
  })

  it('shows validation messages from the API next to their fields', async () => {
    server.use(
      http.post('/api/weddings', () =>
        problemResponse(400, {
          title: 'One or more validation errors occurred.',
          errors: {
            name: ["'Name' must not be empty."],
            totalBudget: ["'Total Budget' must be greater than or equal to '0'."],
          },
        }),
      ),
    )
    const user = userEvent.setup()
    renderCreatePage()

    await user.type(screen.getByLabelText('Total budget (NZD)'), '-5')
    await user.click(screen.getByRole('button', { name: 'Create wedding' }))

    expect(await screen.findByLabelText('Wedding name')).toHaveAccessibleDescription("'Name' must not be empty.")
    expect(screen.getByLabelText('Total budget (NZD)')).toHaveAccessibleDescription(
      "'Total Budget' must be greater than or equal to '0'.",
    )
    expect(screen.getByLabelText('Wedding date (optional)')).not.toHaveAttribute('aria-invalid', 'true')
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  })

  it('stays on the form and shows an error when the API fails', async () => {
    server.use(http.post('/api/weddings', () => problemResponse(500, { title: 'An error occurred.' })))
    const user = userEvent.setup()
    renderCreatePage()

    await user.type(screen.getByLabelText('Wedding name'), 'Aroha & Tom')
    await user.click(screen.getByRole('button', { name: 'Create wedding' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Something went wrong on our side. Please try again.')
    expect(screen.getByLabelText('Wedding name')).toHaveValue('Aroha & Tom')
  })
})
