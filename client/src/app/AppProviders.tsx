import { type QueryClient, QueryClientProvider } from '@tanstack/react-query'
import type { ReactNode } from 'react'
import { AuthProvider } from '../features/auth/AuthProvider'

interface AppProvidersProps {
  queryClient: QueryClient
  children: ReactNode
}

/**
 * Everything the app needs around its pages. The query client is passed in,
 * so each test can use a fresh one with no cached data.
 */
export function AppProviders({ queryClient, children }: AppProvidersProps) {
  return (
    <QueryClientProvider client={queryClient}>
      {/* Inside the query client: signing out clears the query cache. */}
      <AuthProvider>{children}</AuthProvider>
    </QueryClientProvider>
  )
}
