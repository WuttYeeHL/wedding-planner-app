import { api } from '../../lib/apiClient'
import type { LoginRequest, RegisterRequest, TokenResponse, UserResponse } from './types'

export const authApi = {
  login: (request: LoginRequest) => api.post<TokenResponse>('/api/auth/login', request),
  register: (request: RegisterRequest) => api.post<UserResponse>('/api/auth/register', request),
  getCurrentUser: (signal?: AbortSignal) => api.get<UserResponse>('/api/auth/me', signal),
}
