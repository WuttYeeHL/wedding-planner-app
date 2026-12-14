import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { weddingsApi } from './api'
import type { CreateWeddingRequest } from './types'

/**
 * Query keys, built from the same prefix so that one call can act on all wedding queries
 * (for example invalidateQueries({ queryKey: weddingKeys.all })).
 */
export const weddingKeys = {
  all: ['weddings'] as const,
  list: () => [...weddingKeys.all, 'list'] as const,
  detail: (id: string) => [...weddingKeys.all, 'detail', id] as const,
}

/** The signed-in user's weddings. */
export function useWeddings() {
  return useQuery({
    queryKey: weddingKeys.list(),
    queryFn: ({ signal }) => weddingsApi.list(signal),
  })
}

/** One wedding. Fails with a 404 ApiError when it does not exist or the user is not a member. */
export function useWedding(id: string) {
  return useQuery({
    queryKey: weddingKeys.detail(id),
    queryFn: ({ signal }) => weddingsApi.getById(id, signal),
  })
}

/**
 * Creates a wedding. The response is the full wedding, so it goes straight into the cache:
 * its details page then shows at once, with no loading state (it still refreshes in the background,
 * as staleTime is 0). The list is out of date, so it is refetched.
 */
export function useCreateWedding() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (request: CreateWeddingRequest) => weddingsApi.create(request),
    onSuccess: async (wedding) => {
      queryClient.setQueryData(weddingKeys.detail(wedding.id), wedding)
      // Awaiting keeps the mutation pending until the list is marked stale (and refetched, if it is on screen).
      await queryClient.invalidateQueries({ queryKey: weddingKeys.list() })
    },
  })
}
