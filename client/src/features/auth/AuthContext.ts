import { createContext, useContext } from 'react'

export interface AuthState {
  isSignedIn: boolean
  signOut: () => void
}

// Kept apart from AuthProvider.tsx: a file that exports a component should export only components,
// so React Fast Refresh can update it in place during development.
export const AuthContext = createContext<AuthState | null>(null)

export function useAuth(): AuthState {
  const auth = useContext(AuthContext)
  if (auth === null) {
    throw new Error('useAuth must be used inside an AuthProvider.')
  }

  return auth
}
