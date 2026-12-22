import { waitFor } from '@testing-library/react'
import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'
import { ApiError } from '../../lib/apiClient'
import { problemResponse } from '../../test/auth'
import { renderWithQueryClient } from '../../test/renderWithQueryClient'
import { server } from '../../test/server'
import { testWedding as wedding, testWeddingSummary as summary } from '../../test/weddings'
import { useCreateWedding, useWedding, useWeddings, weddingKeys } from './hooks'

describe('useWeddings', () => {
  it('returns the weddings from the API', async () => {
    server.use(http.get('/api/weddings', () => HttpResponse.json([summary])))

    const { result } = renderWithQueryClient(() => useWeddings())

    await waitFor(() => expect(result.current.isSuccess).toBe(true))
    expect(result.current.data).toEqual([summary])
  })
})

describe('useWedding', () => {
  it('returns the wedding with that id', async () => {
    server.use(http.get(`/api/weddings/${wedding.id}`, () => HttpResponse.json(wedding)))

    const { result } = renderWithQueryClient(() => useWedding(wedding.id))

    await waitFor(() => expect(result.current.isSuccess).toBe(true))
    expect(result.current.data).toEqual(wedding)
  })

  it('fails with a 404 ApiError when the wedding is not found', async () => {
    server.use(
      http.get(`/api/weddings/${wedding.id}`, () =>
        problemResponse(404, { title: 'Not Found', detail: 'The wedding was not found.', code: 'Wedding.NotFound' }),
      ),
    )

    const { result } = renderWithQueryClient(() => useWedding(wedding.id))

    await waitFor(() => expect(result.current.isError).toBe(true))
    expect(result.current.error).toBeInstanceOf(ApiError)
    expect((result.current.error as ApiError).status).toBe(404)
  })
})

describe('useCreateWedding', () => {
  it('sends the request and puts the new wedding in the cache', async () => {
    let sent: unknown = null
    server.use(
      http.post('/api/weddings', async ({ request }) => {
        sent = await request.json()
        return HttpResponse.json(wedding, { status: 201 })
      }),
    )
    const { result, queryClient } = renderWithQueryClient(() => useCreateWedding())

    await result.current.mutateAsync({ name: 'Aroha & Tom', weddingDate: '2027-03-20', totalBudget: 25000 })

    expect(sent).toEqual({ name: 'Aroha & Tom', weddingDate: '2027-03-20', totalBudget: 25000 })
    expect(queryClient.getQueryData(weddingKeys.detail(wedding.id))).toEqual(wedding)
  })

  it('marks the weddings list as out of date', async () => {
    server.use(http.post('/api/weddings', () => HttpResponse.json(wedding, { status: 201 })))
    const { result, queryClient } = renderWithQueryClient(() => useCreateWedding())
    queryClient.setQueryData(weddingKeys.list(), [])

    await result.current.mutateAsync({ name: 'Aroha & Tom', weddingDate: null, totalBudget: 25000 })

    expect(queryClient.getQueryState(weddingKeys.list())?.isInvalidated).toBe(true)
  })
})
