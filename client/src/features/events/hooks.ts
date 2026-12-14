import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { eventsApi } from './api'
import type { CreateEventRequest, UpdateEventRequest } from './types'

/**
 * Query keys. Each wedding's events share the prefix byWedding(weddingId), so one call can act on
 * all of one wedding's event queries; all acts on every event query.
 */
export const eventKeys = {
  all: ['events'] as const,
  byWedding: (weddingId: string) => [...eventKeys.all, weddingId] as const,
  list: (weddingId: string) => [...eventKeys.byWedding(weddingId), 'list'] as const,
  detail: (weddingId: string, id: string) => [...eventKeys.byWedding(weddingId), 'detail', id] as const,
}

/** The wedding's events, in running order. Fails with a 404 ApiError when the user is not a member. */
export function useEvents(weddingId: string) {
  return useQuery({
    queryKey: eventKeys.list(weddingId),
    queryFn: ({ signal }) => eventsApi.list(weddingId, signal),
  })
}

/**
 * One event. Fails with a 404 ApiError when it does not exist, belongs to another wedding,
 * or the user is not a member.
 */
export function useEvent(weddingId: string, id: string) {
  return useQuery({
    queryKey: eventKeys.detail(weddingId, id),
    queryFn: ({ signal }) => eventsApi.getById(weddingId, id, signal),
  })
}

/**
 * Creates an event. As with weddings, the response goes straight into the cache, and the list is
 * refetched: the new event's place in the running order comes from the API.
 */
export function useCreateEvent(weddingId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (request: CreateEventRequest) => eventsApi.create(weddingId, request),
    onSuccess: async (event) => {
      queryClient.setQueryData(eventKeys.detail(weddingId, event.id), event)
      await queryClient.invalidateQueries({ queryKey: eventKeys.list(weddingId) })
    },
  })
}

export interface UpdateEventVariables {
  id: string
  request: UpdateEventRequest
}

/** Replaces an event's details. A new date or time can move it in the running order, so the list is refetched. */
export function useUpdateEvent(weddingId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ id, request }: UpdateEventVariables) => eventsApi.update(weddingId, id, request),
    onSuccess: async (event) => {
      queryClient.setQueryData(eventKeys.detail(weddingId, event.id), event)
      await queryClient.invalidateQueries({ queryKey: eventKeys.list(weddingId) })
    },
  })
}

/**
 * Deletes an event. Its cached details are removed rather than refetched: refetching would only
 * get a 404 for an event that no longer exists.
 */
export function useDeleteEvent(weddingId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (id: string) => eventsApi.delete(weddingId, id),
    onSuccess: async (_, id) => {
      queryClient.removeQueries({ queryKey: eventKeys.detail(weddingId, id) })
      await queryClient.invalidateQueries({ queryKey: eventKeys.list(weddingId) })
    },
  })
}
