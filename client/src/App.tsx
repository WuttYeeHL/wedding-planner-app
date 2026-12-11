import { useState } from 'react'
import { BrowserRouter } from 'react-router'
import { AppProviders } from './app/AppProviders'
import { AppRoutes } from './app/AppRoutes'
import { createQueryClient } from './app/queryClient'

function App() {
  // Created once per app (not on every render), so the query cache survives re-renders.
  const [queryClient] = useState(createQueryClient)

  return (
    <AppProviders queryClient={queryClient}>
      <BrowserRouter>
        <AppRoutes />
      </BrowserRouter>
    </AppProviders>
  )
}

export default App
