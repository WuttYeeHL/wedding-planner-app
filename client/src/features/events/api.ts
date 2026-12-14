import { api } from '../../lib/apiClient'
import type { CreateEventRequest, EventResponse, UpdateEventRequest } from './types'

const eventsPath = (weddingId: string) => `/api/weddings/${encodeURIComponent(weddingId)}/events`

const eventPath = (weddingId: string, id: string) => `${eventsPath(weddingId)}/${encodeURIComponent(id)}`

export const eventsApi = {
  /** The wedding's events, in running order (the API sorts them). */
  list: (weddingId: string, signal?: AbortSignal) => api.get<EventResponse[]>(eventsPath(weddingId), signal),
  getById: (weddingId: string, id: string, signal?: AbortSignal) =>
    api.get<EventResponse>(eventPath(weddingId, id), signal),
  create: (weddingId: string, request: CreateEventRequest) =>
    api.post<EventResponse>(eventsPath(weddingId), request),
  update: (weddingId: string, id: string, request: UpdateEventRequest) =>
    api.put<EventResponse>(eventPath(weddingId, id), request),
  delete: (weddingId: string, id: string) => api.delete(eventPath(weddingId, id)),
}
