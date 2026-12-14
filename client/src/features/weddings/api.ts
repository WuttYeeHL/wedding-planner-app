import { api } from '../../lib/apiClient'
import type { CreateWeddingRequest, WeddingResponse, WeddingSummaryResponse } from './types'

export const weddingsApi = {
  list: (signal?: AbortSignal) => api.get<WeddingSummaryResponse[]>('/api/weddings', signal),
  getById: (id: string, signal?: AbortSignal) =>
    api.get<WeddingResponse>(`/api/weddings/${encodeURIComponent(id)}`, signal),
  create: (request: CreateWeddingRequest) => api.post<WeddingResponse>('/api/weddings', request),
}
