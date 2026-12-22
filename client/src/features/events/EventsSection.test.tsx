import { screen, within } from '@testing-library/react'
import { http } from 'msw'
import { describe, expect, it } from 'vitest'
import { problemResponse, signInTestUser } from '../../test/auth'
import { serveTestEvents, testEvent, testEventWithoutDetails } from '../../test/events'
import { renderWithProviders } from '../../test/renderWithProviders'
import { server } from '../../test/server'
import { testWedding } from '../../test/weddings'
import { EventsSection } from './EventsSection'
import type { EventResponse } from './types'

const newEventPath = `/weddings/${testWedding.id}/events/new`

function renderSection() {
  signInTestUser()
  renderWithProviders(<EventsSection weddingId={testWedding.id} />)
}

describe('EventsSection', () => {
  it("shows each event's name, date, start time and venue", async () => {
    serveTestEvents([testEvent])

    renderSection()

    const row = await screen.findByRole('listitem')
    expect(within(row).getByText('Ceremony')).toBeInTheDocument()
    expect(within(row).getByText('20 March 2027 · 2:00 pm')).toBeInTheDocument()
    expect(within(row).getByText("St Mary's Church, 2 St Stephens Avenue, Parnell, Auckland")).toBeInTheDocument()
  })

  it('links each event to its edit page, naming the event', async () => {
    serveTestEvents([testEvent, testEventWithoutDetails])

    renderSection()

    expect(await screen.findByRole('link', { name: 'Edit Ceremony' })).toHaveAttribute(
      'href',
      `/weddings/${testWedding.id}/events/${testEvent.id}/edit`,
    )
    expect(screen.getByRole('link', { name: 'Edit After party' })).toHaveAttribute(
      'href',
      `/weddings/${testWedding.id}/events/${testEventWithoutDetails.id}/edit`,
    )
  })

  it('keeps the order the API gives', async () => {
    // The API sorts events into running order; the client must not re-sort them (for example by name).
    const reception: EventResponse = { ...testEvent, id: 'reception', name: 'Reception', startTime: '18:00:00' }
    const ceremony: EventResponse = { ...testEvent, id: 'ceremony', name: 'Ceremony', startTime: '14:00:00' }
    serveTestEvents([ceremony, reception, testEventWithoutDetails])

    renderSection()

    await screen.findByText('Reception')
    const names = screen.getAllByRole('listitem').map((row) => row.querySelector('p')?.textContent)
    expect(names).toEqual(['Ceremony', 'Reception', 'After party'])
  })

  it('says when an event has no date yet, and leaves out a missing time and venue', async () => {
    serveTestEvents([testEventWithoutDetails])

    renderSection()

    const row = await screen.findByRole('listitem')
    expect(within(row).getByText('Date not set')).toBeInTheDocument()
    // Only the name and the "when" line: no venue line.
    expect(within(row).getAllByText(/.+/, { selector: 'p' })).toHaveLength(2)
  })

  it('shows the date alone when the start time is not set', async () => {
    serveTestEvents([{ ...testEvent, startTime: null }])

    renderSection()

    expect(await screen.findByText('20 March 2027')).toBeInTheDocument()
  })

  it('has an "Add event" link when there are events', async () => {
    serveTestEvents([testEvent])

    renderSection()

    expect(await screen.findByRole('link', { name: 'Add event' })).toHaveAttribute('href', newEventPath)
  })

  it('invites the user to add the first event when there are none', async () => {
    serveTestEvents([])

    renderSection()

    expect(await screen.findByText(/No events yet/)).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Add your first event' })).toHaveAttribute('href', newEventPath)
    expect(screen.queryByRole('link', { name: 'Add event' })).not.toBeInTheDocument()
  })

  it('shows an error when the events cannot be loaded', async () => {
    server.use(
      http.get(`/api/weddings/${testWedding.id}/events`, () => problemResponse(500, { title: 'An error occurred.' })),
    )

    renderSection()

    expect(await screen.findByRole('alert')).toHaveTextContent('Something went wrong on our side. Please try again.')
    expect(screen.queryByText(/No events yet/)).not.toBeInTheDocument()
  })
})
