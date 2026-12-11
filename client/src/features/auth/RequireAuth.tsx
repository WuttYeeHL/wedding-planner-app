import { Navigate, Outlet, useLocation } from 'react-router'
import { useAuth } from './AuthContext'

/** What the login page receives, so it can send the user back where they were going. */
export interface LoginRedirectState {
  from: string
}

/**
 * Wraps the routes that need a signed-in user. Signed out (including after a 401), it sends the user to /login.
 * This is only for the user experience: the API checks the token and wedding membership on every request.
 */
export function RequireAuth() {
  const { isSignedIn } = useAuth()
  const location = useLocation()

  if (!isSignedIn) {
    const state: LoginRedirectState = { from: location.pathname + location.search }
    return <Navigate to="/login" replace state={state} />
  }

  return <Outlet />
}
