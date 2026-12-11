import { type QueryClient, QueryClientProvider } from '@tanstack/react-query'
import type { ReactNode } from 'react'

interface AppProvidersProps {
  queryClient: QueryClient
  children: ReactNode
}

/**
 * Everything the app needs around its pages. The query client is passed in,
 * so each test can use a fresh one with no cached data.
 */
export function AppProviders({ queryClient, children }: AppProvidersProps) {
  return <QueryClientProvider client={queryClient}>{children}</QueryClientProvider>
}
