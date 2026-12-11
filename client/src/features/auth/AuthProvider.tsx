import { useQueryClient } from '@tanstack/react-query'
import { type ReactNode, useEffect, useMemo, useSyncExternalStore } from 'react'
import { clearAccessToken, getAccessToken, subscribeToAccessToken } from '../../lib/authToken'
import { AuthContext, type AuthState } from './AuthContext'

/**
 * Tells the app whether someone is signed in. The token itself lives in localStorage (lib/authToken);
 * useSyncExternalStore re-renders whenever it changes: on login, on logout, when the API answers 401,
 * or when another tab signs in or out.
 */
export function AuthProvider({ children }: { children: ReactNode }) {
  const queryClient = useQueryClient()
  const token = useSyncExternalStore(subscribeToAccessToken, () => getAccessToken())
  const isSignedIn = token !== null

  useEffect(() => {
    if (!isSignedIn) {
      // Drop every cached response, so the next person to sign in never sees the previous user's data.
      queryClient.clear()
    }
  }, [isSignedIn, queryClient])

  const value = useMemo<AuthState>(() => ({ isSignedIn, signOut: clearAccessToken }), [isSignedIn])

  return <AuthContext value={value}>{children}</AuthContext>
}
