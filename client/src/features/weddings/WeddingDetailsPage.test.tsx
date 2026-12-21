import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { delay, http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'
import { AppRoutes } from '../../app/AppRoutes'
import { problemResponse, signInTestUser } from '../../test/auth'
import { serveTestEvents, testEvent } from '../../test/events'
import { renderWithProviders } from '../../test/renderWithProviders'
import { server } from '../../test/server'
import { testWedding } from '../../test/weddings'

const weddingPath = `/weddings/${testWedding.id}`
const weddingApiPath = `/api/weddings/${testWedding.id}`

describe('WeddingDetailsPage', () => {
  it("shows the wedding's name, date, budget and the user's role", async () => {
    signInTestUser()
    server.use(http.get(weddingApiPath, () => HttpResponse.json(testWedding)))
    serveTestEvents()

    renderWithProviders(<AppRoutes />, { route: weddingPath })

    expect(await screen.findByRole('heading', { name: 'Aroha & Tom' })).toBeInTheDocument()
    expect(screen.getByText('20 March 2027')).toBeInTheDocument()
    expect(screen.getByText('$25,000.00')).toBeInTheDocument()
    expect(screen.getByText('Owner')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: '← All weddings' })).toHaveAttribute('href', '/weddings')
  })

  it("shows the wedding's events", async () => {
    signInTestUser()
    server.use(http.get(weddingApiPath, () => HttpResponse.json(testWedding)))
    serveTestEvents([testEvent])

    renderWithProviders(<AppRoutes />, { route: weddingPath })

    expect(await screen.findByRole('heading', { name: 'Events' })).toBeInTheDocument()
    expect(await screen.findByText('Ceremony')).toBeInTheDocument()
  })

  it('says when the wedding has no date yet', async () => {
    signInTestUser()
    server.use(http.get(weddingApiPath, () => HttpResponse.json({ ...testWedding, weddingDate: null })))
    serveTestEvents()

    renderWithProviders(<AppRoutes />, { route: weddingPath })

    expect(await screen.findByText('Date not set')).toBeInTheDocument()
  })

  it('says the wedding was not found when the API answers 404', async () => {
    signInTestUser()
    server.use(
      http.get(weddingApiPath, () =>
        problemResponse(404, { title: 'Not Found', detail: 'The wedding was not found.', code: 'Wedding.NotFound' }),
      ),
    )

    renderWithProviders(<AppRoutes />, { route: weddingPath })

    expect(await screen.findByRole('heading', { name: 'Wedding not found' })).toBeInTheDocument()
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  })

  it('shows an error when the wedding cannot be loaded', async () => {
    signInTestUser()
    server.use(http.get(weddingApiPath, () => problemResponse(500, { title: 'An error occurred.' })))

    renderWithProviders(<AppRoutes />, { route: weddingPath })

    expect(await screen.findByRole('alert')).toHaveTextContent('Something went wrong on our side. Please try again.')
    expect(screen.queryByRole('heading', { name: 'Wedding not found' })).not.toBeInTheDocument()
  })

  it('shows a newly created wedding at once, from the cache', async () => {
    signInTestUser()
    server.use(
      http.post('/api/weddings', () => HttpResponse.json(testWedding, { status: 201 })),
      // The background refresh never answers, so anything shown must have come from the cache.
      http.get(weddingApiPath, async () => {
        await delay('infinite')
        return HttpResponse.json(testWedding)
      }),
    )
    serveTestEvents()
    const user = userEvent.setup()
    renderWithProviders(<AppRoutes />, { route: '/weddings/new' })

    await user.type(await screen.findByLabelText('Wedding name'), 'Aroha & Tom')
    await user.click(screen.getByRole('button', { name: 'Create wedding' }))

    expect(await screen.findByRole('heading', { name: 'Aroha & Tom' })).toBeInTheDocument()
    expect(screen.queryByText('Loading the wedding…')).not.toBeInTheDocument()
  })
})
