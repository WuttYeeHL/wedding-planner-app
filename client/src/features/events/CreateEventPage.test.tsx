import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { Route, Routes, useParams } from 'react-router'
import { describe, expect, it } from 'vitest'
import { AppRoutes } from '../../app/AppRoutes'
import { problemResponse, signInTestUser } from '../../test/auth'
import { serveTestEvents, testEvent } from '../../test/events'
import { renderWithProviders } from '../../test/renderWithProviders'
import { server } from '../../test/server'
import { testWedding } from '../../test/weddings'
import { CreateEventPage } from './CreateEventPage'

const weddingPath = `/weddings/${testWedding.id}`
const newEventPath = `${weddingPath}/events/new`
const eventsApiPath = `/api/weddings/${testWedding.id}/events`

/** Stands in for the wedding details page, to show where the form went after saving. */
function WeddingPageStub() {
  const { weddingId } = useParams()
  return <h1>Wedding {weddingId}</h1>
}

/** The form at its route, with the stub at /weddings/:weddingId. */
function renderCreatePage() {
  renderWithProviders(
    <Routes>
      <Route path="/weddings/:weddingId/events/new" element={<CreateEventPage />} />
      <Route path="/weddings/:weddingId" element={<WeddingPageStub />} />
    </Routes>,
    { route: newEventPath },
  )
}

function captureCreateRequest() {
  const captured: { body: unknown } = { body: null }
  server.use(
    http.post(eventsApiPath, async ({ request }) => {
      captured.body = await request.json()
      return HttpResponse.json(testEvent, { status: 201 })
    }),
  )
  return captured
}

describe('CreateEventPage', () => {
  it('is at /weddings/:weddingId/events/new, with links back to the wedding', async () => {
    signInTestUser()

    renderWithProviders(<AppRoutes />, { route: newEventPath })

    expect(await screen.findByRole('heading', { name: 'Add an event' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: '← Back to the wedding' })).toHaveAttribute('href', weddingPath)
    expect(screen.getByRole('link', { name: 'Cancel' })).toHaveAttribute('href', weddingPath)
  })

  it("creates the event and goes back to the wedding's page", async () => {
    const captured = captureCreateRequest()
    const user = userEvent.setup()
    renderCreatePage()

    await user.type(screen.getByLabelText('Event name'), 'Ceremony')
    await user.type(screen.getByLabelText('Date (optional)'), '2027-03-20')
    await user.type(screen.getByLabelText('Start time (optional)'), '14:00')
    await user.type(screen.getByLabelText('Venue name (optional)'), "St Mary's Church")
    await user.type(screen.getByLabelText('Venue address (optional)'), 'Parnell, Auckland')
    await user.click(screen.getByRole('button', { name: 'Add event' }))

    expect(await screen.findByRole('heading', { name: `Wedding ${testWedding.id}` })).toBeInTheDocument()
    expect(captured.body).toEqual({
      name: 'Ceremony',
      date: '2027-03-20',
      // The time input gives "14:00"; the API's TimeOnly format has seconds.
      startTime: '14:00:00',
      venueName: "St Mary's Church",
      venueAddress: 'Parnell, Auckland',
    })
  })

  it('sends null for optional fields left empty or only spaces', async () => {
    const captured = captureCreateRequest()
    const user = userEvent.setup()
    renderCreatePage()

    await user.type(screen.getByLabelText('Event name'), 'Ceremony')
    await user.type(screen.getByLabelText('Venue name (optional)'), '   ')
    await user.click(screen.getByRole('button', { name: 'Add event' }))

    await screen.findByRole('heading', { name: `Wedding ${testWedding.id}` })
    expect(captured.body).toEqual({
      name: 'Ceremony',
      date: null,
      startTime: null,
      venueName: null,
      venueAddress: null,
    })
  })

  it('shows validation messages from the API next to their fields', async () => {
    server.use(
      http.post(eventsApiPath, () =>
        problemResponse(400, {
          title: 'One or more validation errors occurred.',
          errors: {
            name: ["'Name' must not be empty."],
            venueAddress: ["The length of 'Venue Address' must be 500 characters or fewer."],
          },
        }),
      ),
    )
    const user = userEvent.setup()
    renderCreatePage()

    await user.click(screen.getByRole('button', { name: 'Add event' }))

    expect(await screen.findByLabelText('Event name')).toHaveAccessibleDescription("'Name' must not be empty.")
    expect(screen.getByLabelText('Venue address (optional)')).toHaveAccessibleDescription(
      "The length of 'Venue Address' must be 500 characters or fewer.",
    )
    expect(screen.getByLabelText('Date (optional)')).not.toHaveAttribute('aria-invalid', 'true')
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  })

  it('says so when the wedding is not found', async () => {
    server.use(
      http.post(eventsApiPath, () =>
        problemResponse(404, { title: 'Not Found', detail: 'The wedding was not found.', code: 'Wedding.NotFound' }),
      ),
    )
    const user = userEvent.setup()
    renderCreatePage()

    await user.type(screen.getByLabelText('Event name'), 'Ceremony')
    await user.click(screen.getByRole('button', { name: 'Add event' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('The wedding was not found.')
  })

  it('stays on the form and shows an error when the API fails', async () => {
    server.use(http.post(eventsApiPath, () => problemResponse(500, { title: 'An error occurred.' })))
    const user = userEvent.setup()
    renderCreatePage()

    await user.type(screen.getByLabelText('Event name'), 'Ceremony')
    await user.click(screen.getByRole('button', { name: 'Add event' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Something went wrong on our side. Please try again.')
    expect(screen.getByLabelText('Event name')).toHaveValue('Ceremony')
  })

  it('shows the new event in the wedding page list after saving', async () => {
    // The whole flow through the real routes: the list is refetched after the create.
    signInTestUser()
    captureCreateRequest()
    server.use(http.get(`/api/weddings/${testWedding.id}`, () => HttpResponse.json(testWedding)))
    serveTestEvents([testEvent])
    const user = userEvent.setup()
    renderWithProviders(<AppRoutes />, { route: newEventPath })

    await user.type(await screen.findByLabelText('Event name'), 'Ceremony')
    await user.click(screen.getByRole('button', { name: 'Add event' }))

    expect(await screen.findByRole('heading', { name: 'Aroha & Tom' })).toBeInTheDocument()
    expect(await screen.findByRole('link', { name: 'Edit Ceremony' })).toBeInTheDocument()
  })
})
