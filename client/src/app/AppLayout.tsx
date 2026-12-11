import { Link, Outlet } from 'react-router'
import { useAuth } from '../features/auth/AuthContext'
import { useCurrentUser } from '../features/auth/hooks'

/** The frame around every page: a header with the app name and account links, and the page below it. */
export function AppLayout() {
  return (
    <div className="min-h-screen bg-stone-50 text-stone-800">
      <header className="border-b border-stone-200 bg-white">
        <div className="mx-auto flex max-w-4xl items-center justify-between px-4 py-3">
          <Link to="/" className="text-lg font-semibold">
            Wedding Planner
          </Link>
          <AccountMenu />
        </div>
      </header>

      <main className="mx-auto max-w-4xl px-4 py-8">
        <Outlet />
      </main>
    </div>
  )
}

function AccountMenu() {
  const { isSignedIn, signOut } = useAuth()
  const currentUser = useCurrentUser()

  if (!isSignedIn) {
    return (
      <Link to="/login" className="text-sm text-rose-700 underline">
        Log in
      </Link>
    )
  }

  // Logging out needs no navigation here: RequireAuth sends a signed-out user to /login.
  return (
    <div className="flex items-center gap-4 text-sm">
      {currentUser.data && <span>{currentUser.data.displayName}</span>}
      <button type="button" onClick={signOut} className="text-rose-700 underline">
        Log out
      </button>
    </div>
  )
}
