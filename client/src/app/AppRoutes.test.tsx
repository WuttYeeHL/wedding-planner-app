import { screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { renderWithProviders } from '../test/renderWithProviders'
import { AppRoutes } from './AppRoutes'

describe('AppRoutes', () => {
  it('shows the app name in the layout header', () => {
    renderWithProviders(<AppRoutes />)

    expect(screen.getByRole('link', { name: 'Wedding Planner' })).toHaveAttribute('href', '/')
  })

  it('shows a not found page for an unknown path', () => {
    renderWithProviders(<AppRoutes />, { route: '/no-such-page' })

    expect(screen.getByRole('heading', { name: 'Page not found' })).toBeInTheDocument()
  })
})
