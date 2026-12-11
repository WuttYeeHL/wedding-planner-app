// Mirror the API's auth DTOs (WeddingPlanner.Application/Auth). Keep them in step when those change.

export interface LoginRequest {
  email: string
  password: string
}

export interface RegisterRequest {
  email: string
  password: string
  displayName: string
}

export interface TokenResponse {
  accessToken: string
  expiresAtUtc: string
}

export interface UserResponse {
  id: string
  email: string
  displayName: string
}
