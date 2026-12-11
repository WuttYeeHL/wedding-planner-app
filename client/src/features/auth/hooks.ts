import { useMutation, useQuery } from '@tanstack/react-query'
import { setAccessToken } from '../../lib/authToken'
import { authApi } from './api'
import { useAuth } from './AuthContext'
import type { LoginRequest, RegisterRequest } from './types'

export const authKeys = {
  currentUser: ['auth', 'me'] as const,
}

/** The signed-in user's profile. Only fetched while someone is signed in. */
export function useCurrentUser() {
  const { isSignedIn } = useAuth()

  return useQuery({
    queryKey: authKeys.currentUser,
    queryFn: ({ signal }) => authApi.getCurrentUser(signal),
    enabled: isSignedIn,
  })
}

/** Logs in and stores the token; the AuthProvider then sees the user as signed in. */
export function useLogin() {
  return useMutation({
    mutationFn: async (request: LoginRequest) => {
      const token = await authApi.login(request)
      setAccessToken(token)
    },
  })
}

/**
 * Creates the account, then logs straight in with the same email and password:
 * the register endpoint returns the new user, not a token.
 */
export function useRegister() {
  return useMutation({
    mutationFn: async (request: RegisterRequest) => {
      await authApi.register(request)
      const token = await authApi.login({ email: request.email, password: request.password })
      setAccessToken(token)
    },
  })
}
