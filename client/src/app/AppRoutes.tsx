import { Route, Routes } from 'react-router'
import { AppLayout } from './AppLayout'
import { NotFoundPage } from './NotFoundPage'

/**
 * Every page of the app. Kept apart from the router itself (BrowserRouter in App),
 * so tests can render these routes inside a MemoryRouter at any path.
 */
export function AppRoutes() {
  return (
    <Routes>
      <Route element={<AppLayout />}>
        {/* Placeholder until the weddings step, when "/" redirects to the weddings list. */}
        <Route index element={<h1 className="text-2xl font-semibold">Welcome</h1>} />
        <Route path="*" element={<NotFoundPage />} />
      </Route>
    </Routes>
  )
}
