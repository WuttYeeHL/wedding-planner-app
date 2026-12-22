import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { Route, Routes, useParams } from 'react-router'
import { describe, expect, it } from 'vitest'
import { AppRoutes } from '../../app/AppRoutes'
import { problemResponse, signInTestUser } from '../../test/auth'
import { serveTestEvents, testEvent, testEventWithoutDetails } from '../../test/events'
import { renderWithProviders } from '../../test/renderWithProviders'
import { server } from '../../test/server'
import { testWedding } from '../../test/weddings'
import { EditEventPage } from './EditEventPage'
import type { EventResponse } from './types'

const weddingPath = `/weddings/${testWedding.id}`
const editPath = (event: EventResponse) => `${weddingPath}/events/${event.id}/edit`
const eventApiPath = (event: EventResponse) => `/api/weddings/${testWedding.id}/events/${event.id}`

/** Stands in for the wedding details page, to show where the form went after saving. */
function WeddingPageStub() {
  const { weddingId } = useParams()
  return <h1>Wedding {weddingId}</h1>
}

/** Answers GET for this event. */
function serveEvent(event: EventResponse) {
  server.use(http.get(eventApiPath(event), () => HttpResponse.json(event)))
}

/**
 * The edit page for this event, with the stub at /weddings/:weddingId. Signed in: when signed out,
 * AuthProvider clears the query cache, which would drop the event request and leave the page loading.
 */
function renderEditPage(event: EventResponse = testEvent) {
  signInTestUser()
  renderWithProviders(
    <Routes>
      <Route path="/weddings/:weddingId/events/:eventId/edit" element={<EditEventPage />} />
      <Route path="/weddings/:weddingId" element={<WeddingPageStub />} />
    </Routes>,
    { route: editPath(event) },
  )
}

function captureUpdateRequest(response: EventResponse = testEvent) {
  const captured: { body: unknown } = { body: null }
  server.use(
    http.put(eventApiPath(response), async ({ request }) => {
      captured.body = await request.json()
      return HttpResponse.json(response)
    }),
  )
  return captured
}

describe('EditEventPage', () => {
  it('is at /weddings/:weddingId/events/:eventId/edit, with links back to the wedding', async () => {
    signInTestUser()
    serveEvent(testEvent)

    renderWithProviders(<AppRoutes />, { route: editPath(testEvent) })

    expect(await screen.findByRole('heading', { name: 'Edit Ceremony' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: '← Back to the wedding' })).toHaveAttribute('href', weddingPath)
    expect(screen.getByRole('link', { name: 'Cancel' })).toHaveAttribute('href', weddingPath)
  })

  it("fills the form with the event's details", async () => {
    serveEvent(testEvent)

    renderEditPage()

    expect(await screen.findByLabelText('Event name')).toHaveValue('Ceremony')
    expect(screen.getByLabelText('Date (optional)')).toHaveValue('2027-03-20')
    // The API's "14:00:00" is shown without seconds.
    expect(screen.getByLabelText('Start time (optional)')).toHaveValue('14:00')
    expect(screen.getByLabelText('Venue name (optional)')).toHaveValue("St Mary's Church")
    expect(screen.getByLabelText('Venue address (optional)')).toHaveValue('2 St Stephens Avenue, Parnell, Auckland')
  })

  it('leaves the fields empty for details that are not set', async () => {
    serveEvent(testEventWithoutDetails)

    renderEditPage(testEventWithoutDetails)

    expect(await screen.findByLabelText('Event name')).toHaveValue('After party')
    expect(screen.getByLabelText('Date (optional)')).toHaveValue('')
    expect(screen.getByLabelText('Start time (optional)')).toHaveValue('')
    expect(screen.getByLabelText('Venue name (optional)')).toHaveValue('')
    expect(screen.getByLabelText('Venue address (optional)')).toHaveValue('')
  })

  it("saves every field, sending cleared ones as null, and goes back to the wedding's page", async () => {
    serveEvent(testEvent)
    const captured = captureUpdateRequest()
    const user = userEvent.setup()
    renderEditPage()

    const name = await screen.findByLabelText('Event name')
    await user.clear(name)
    await user.type(name, 'Church ceremony')
    await user.clear(screen.getByLabelText('Start time (optional)'))
    await user.clear(screen.getByLabelText('Venue address (optional)'))
    await user.click(screen.getByRole('button', { name: 'Save changes' }))

    expect(await screen.findByRole('heading', { name: `Wedding ${testWedding.id}` })).toBeInTheDocument()
    // PUT replaces the whole event: unchanged fields are sent as they were, cleared ones as null.
    expect(captured.body).toEqual({
      name: 'Church ceremony',
      date: '2027-03-20',
      startTime: null,
      venueName: "St Mary's Church",
      venueAddress: null,
    })
  })

  it('sends an unchanged start time back with its seconds', async () => {
    serveEvent(testEvent)
    const captured = captureUpdateRequest()
    const user = userEvent.setup()
    renderEditPage()

    await user.click(await screen.findByRole('button', { name: 'Save changes' }))

    await screen.findByRole('heading', { name: `Wedding ${testWedding.id}` })
    expect(captured.body).toMatchObject({ startTime: '14:00:00' })
  })

  it('shows validation messages from the API next to their fields', async () => {
    serveEvent(testEvent)
    server.use(
      http.put(eventApiPath(testEvent), () =>
        problemResponse(400, {
          title: 'One or more validation errors occurred.',
          errors: { name: ["'Name' must not be empty."] },
        }),
      ),
    )
    const user = userEvent.setup()
    renderEditPage()

    await user.clear(await screen.findByLabelText('Event name'))
    await user.click(screen.getByRole('button', { name: 'Save changes' }))

    expect(await screen.findByLabelText('Event name')).toHaveAccessibleDescription("'Name' must not be empty.")
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  })

  it('says the event was not found when the API answers 404', async () => {
    server.use(
      http.get(eventApiPath(testEvent), () =>
        problemResponse(404, { title: 'Not Found', detail: 'The event was not found.', code: 'Event.NotFound' }),
      ),
    )

    renderEditPage()

    expect(await screen.findByRole('heading', { name: 'Event not found' })).toBeInTheDocument()
    expect(screen.queryByLabelText('Event name')).not.toBeInTheDocument()
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  })

  it('shows an error when the event cannot be loaded', async () => {
    server.use(http.get(eventApiPath(testEvent), () => problemResponse(500, { title: 'An error occurred.' })))

    renderEditPage()

    expect(await screen.findByRole('alert')).toHaveTextContent('Something went wrong on our side. Please try again.')
    expect(screen.queryByRole('heading', { name: 'Event not found' })).not.toBeInTheDocument()
  })

  it('stays on the form and says so when the event was deleted before saving', async () => {
    // For example, a partner deleted it while this user was editing.
    serveEvent(testEvent)
    server.use(
      http.put(eventApiPath(testEvent), () =>
        problemResponse(404, { title: 'Not Found', detail: 'The event was not found.', code: 'Event.NotFound' }),
      ),
    )
    const user = userEvent.setup()
    renderEditPage()

    await user.click(await screen.findByRole('button', { name: 'Save changes' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('The event was not found.')
    expect(screen.getByLabelText('Event name')).toHaveValue('Ceremony')
  })

  it('shows the changes in the wedding page list after saving', async () => {
    // The whole flow through the real routes: the list is refetched after the update.
    signInTestUser()
    const renamed: EventResponse = { ...testEvent, name: 'Church ceremony' }
    serveEvent(testEvent)
    captureUpdateRequest(renamed)
    server.use(http.get(`/api/weddings/${testWedding.id}`, () => HttpResponse.json(testWedding)))
    serveTestEvents([renamed])
    const user = userEvent.setup()
    renderWithProviders(<AppRoutes />, { route: editPath(testEvent) })

    const name = await screen.findByLabelText('Event name')
    await user.clear(name)
    await user.type(name, 'Church ceremony')
    await user.click(screen.getByRole('button', { name: 'Save changes' }))

    expect(await screen.findByRole('link', { name: 'Edit Church ceremony' })).toBeInTheDocument()
  })
})
