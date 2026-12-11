import { Route, Routes } from 'react-router'
import { LoginPage } from '../features/auth/LoginPage'
import { RegisterPage } from '../features/auth/RegisterPage'
import { RequireAuth } from '../features/auth/RequireAuth'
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
        <Route path="login" element={<LoginPage />} />
        <Route path="register" element={<RegisterPage />} />

        {/* Pages for signed-in users only. */}
        <Route element={<RequireAuth />}>
          {/* Placeholder until the weddings step, when "/" redirects to the weddings list. */}
          <Route index element={<h1 className="text-2xl font-semibold">Welcome</h1>} />
        </Route>

        <Route path="*" element={<NotFoundPage />} />
      </Route>
    </Routes>
  )
}
