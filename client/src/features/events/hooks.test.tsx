import { waitFor } from '@testing-library/react'
import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'
import { ApiError } from '../../lib/apiClient'
import { problemResponse } from '../../test/auth'
import { serveTestEvents, testEvent as event, testEventWithoutDetails } from '../../test/events'
import { renderWithQueryClient } from '../../test/renderWithQueryClient'
import { server } from '../../test/server'
import { testWedding as wedding } from '../../test/weddings'
import { eventKeys, useCreateEvent, useDeleteEvent, useEvent, useEvents, useUpdateEvent } from './hooks'
import type { EventDetailsRequest } from './types'

const eventsUrl = `/api/weddings/${wedding.id}/events`
const eventUrl = `${eventsUrl}/${event.id}`

const request: EventDetailsRequest = {
  name: event.name,
  date: event.date,
  startTime: event.startTime,
  venueName: event.venueName,
  venueAddress: event.venueAddress,
}

describe('useEvents', () => {
  it("returns the wedding's events from the API", async () => {
    serveTestEvents([event, testEventWithoutDetails])

    const { result } = renderWithQueryClient(() => useEvents(wedding.id))

    await waitFor(() => expect(result.current.isSuccess).toBe(true))
    expect(result.current.data).toEqual([event, testEventWithoutDetails])
  })
})

describe('useEvent', () => {
  it('returns the event with that id', async () => {
    server.use(http.get(eventUrl, () => HttpResponse.json(event)))

    const { result } = renderWithQueryClient(() => useEvent(wedding.id, event.id))

    await waitFor(() => expect(result.current.isSuccess).toBe(true))
    expect(result.current.data).toEqual(event)
  })

  it('fails with a 404 ApiError when the event is not found', async () => {
    server.use(
      http.get(eventUrl, () =>
        problemResponse(404, { title: 'Not Found', detail: 'The event was not found.', code: 'Event.NotFound' }),
      ),
    )

    const { result } = renderWithQueryClient(() => useEvent(wedding.id, event.id))

    await waitFor(() => expect(result.current.isError).toBe(true))
    expect(result.current.error).toBeInstanceOf(ApiError)
    expect((result.current.error as ApiError).status).toBe(404)
  })
})

describe('useCreateEvent', () => {
  it('sends the request and puts the new event in the cache', async () => {
    let sent: unknown = null
    server.use(
      http.post(eventsUrl, async ({ request }) => {
        sent = await request.json()
        return HttpResponse.json(event, { status: 201 })
      }),
    )
    const { result, queryClient } = renderWithQueryClient(() => useCreateEvent(wedding.id))

    await result.current.mutateAsync(request)

    expect(sent).toEqual(request)
    expect(queryClient.getQueryData(eventKeys.detail(wedding.id, event.id))).toEqual(event)
  })

  it("marks the wedding's events list as out of date", async () => {
    server.use(http.post(eventsUrl, () => HttpResponse.json(event, { status: 201 })))
    const { result, queryClient } = renderWithQueryClient(() => useCreateEvent(wedding.id))
    queryClient.setQueryData(eventKeys.list(wedding.id), [])

    await result.current.mutateAsync(request)

    expect(queryClient.getQueryState(eventKeys.list(wedding.id))?.isInvalidated).toBe(true)
  })
})

describe('useUpdateEvent', () => {
  it('sends every field, nulls included, and puts the updated event in the cache', async () => {
    const cleared: EventDetailsRequest = {
      name: 'Ceremony',
      date: null,
      startTime: null,
      venueName: null,
      venueAddress: null,
    }
    const updated = { ...event, ...cleared }
    let sent: unknown = null
    server.use(
      http.put(eventUrl, async ({ request }) => {
        sent = await request.json()
        return HttpResponse.json(updated)
      }),
    )
    const { result, queryClient } = renderWithQueryClient(() => useUpdateEvent(wedding.id))
    queryClient.setQueryData(eventKeys.detail(wedding.id, event.id), event)

    await result.current.mutateAsync({ id: event.id, request: cleared })

    // PUT replaces the whole event, so a cleared field must be sent as null, not left out.
    expect(sent).toEqual(cleared)
    expect(queryClient.getQueryData(eventKeys.detail(wedding.id, event.id))).toEqual(updated)
  })

  it("marks the wedding's events list as out of date", async () => {
    server.use(http.put(eventUrl, () => HttpResponse.json(event)))
    const { result, queryClient } = renderWithQueryClient(() => useUpdateEvent(wedding.id))
    queryClient.setQueryData(eventKeys.list(wedding.id), [event])

    await result.current.mutateAsync({ id: event.id, request })

    expect(queryClient.getQueryState(eventKeys.list(wedding.id))?.isInvalidated).toBe(true)
  })
})

describe('useDeleteEvent', () => {
  it('sends the delete, removes the event from the cache and marks the list as out of date', async () => {
    let deleted = false
    server.use(
      http.delete(eventUrl, () => {
        deleted = true
        return new HttpResponse(null, { status: 204 })
      }),
    )
    const { result, queryClient } = renderWithQueryClient(() => useDeleteEvent(wedding.id))
    queryClient.setQueryData(eventKeys.detail(wedding.id, event.id), event)
    queryClient.setQueryData(eventKeys.list(wedding.id), [event])

    await result.current.mutateAsync(event.id)

    expect(deleted).toBe(true)
    expect(queryClient.getQueryState(eventKeys.detail(wedding.id, event.id))).toBeUndefined()
    expect(queryClient.getQueryState(eventKeys.list(wedding.id))?.isInvalidated).toBe(true)
  })
})
