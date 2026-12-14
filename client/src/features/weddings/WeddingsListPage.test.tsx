import { screen, within } from '@testing-library/react'
import { http } from 'msw'
import { describe, expect, it } from 'vitest'
import { AppRoutes } from '../../app/AppRoutes'
import { problemResponse, signInTestUser } from '../../test/auth'
import { renderWithProviders } from '../../test/renderWithProviders'
import { server } from '../../test/server'
import { serveTestWeddings, testWeddingSummary } from '../../test/weddings'

describe('WeddingsListPage', () => {
  it('is where a signed-in user lands on the home page', async () => {
    signInTestUser()
    serveTestWeddings()

    renderWithProviders(<AppRoutes />, { route: '/' })

    expect(await screen.findByRole('heading', { name: 'Your weddings' })).toBeInTheDocument()
  })

  it("shows each wedding's name, date and the user's role, linked to its page", async () => {
    signInTestUser()
    serveTestWeddings([testWeddingSummary])

    renderWithProviders(<AppRoutes />, { route: '/weddings' })

    const link = await screen.findByRole('link', { name: /Aroha & Tom/ })
    expect(link).toHaveAttribute('href', `/weddings/${testWeddingSummary.id}`)
    expect(within(link).getByText('20 March 2027')).toBeInTheDocument()
    expect(within(link).getByText('Owner')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'New wedding' })).toHaveAttribute('href', '/weddings/new')
  })

  it('says when a wedding has no date yet', async () => {
    signInTestUser()
    serveTestWeddings([{ ...testWeddingSummary, weddingDate: null, myRole: 'Planner' }])

    renderWithProviders(<AppRoutes />, { route: '/weddings' })

    const link = await screen.findByRole('link', { name: /Aroha & Tom/ })
    expect(within(link).getByText('Date not set')).toBeInTheDocument()
    expect(within(link).getByText('Planner')).toBeInTheDocument()
  })

  it('invites a user with no weddings to plan their first', async () => {
    signInTestUser()
    serveTestWeddings([])

    renderWithProviders(<AppRoutes />, { route: '/weddings' })

    expect(await screen.findByText('You have no weddings yet.')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Plan your first wedding' })).toHaveAttribute('href', '/weddings/new')
    expect(screen.queryByRole('link', { name: 'New wedding' })).not.toBeInTheDocument()
  })

  it('shows an error when the weddings cannot be loaded', async () => {
    signInTestUser()
    server.use(http.get('/api/weddings', () => problemResponse(500, { title: 'An error occurred.' })))

    renderWithProviders(<AppRoutes />, { route: '/weddings' })

    expect(await screen.findByRole('alert')).toHaveTextContent('Something went wrong on our side. Please try again.')
    expect(screen.queryByText('Loading your weddings…')).not.toBeInTheDocument()
  })
})
