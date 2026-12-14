import { Navigate, Route, Routes } from 'react-router'
import { LoginPage } from '../features/auth/LoginPage'
import { RegisterPage } from '../features/auth/RegisterPage'
import { RequireAuth } from '../features/auth/RequireAuth'
import { CreateWeddingPage } from '../features/weddings/CreateWeddingPage'
import { WeddingsListPage } from '../features/weddings/WeddingsListPage'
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
          {/* The weddings list is the home page. replace: "Back" skips "/" instead of redirecting again. */}
          <Route index element={<Navigate to="/weddings" replace />} />
          <Route path="weddings" element={<WeddingsListPage />} />
          <Route path="weddings/new" element={<CreateWeddingPage />} />
        </Route>

        <Route path="*" element={<NotFoundPage />} />
      </Route>
    </Routes>
  )
}
