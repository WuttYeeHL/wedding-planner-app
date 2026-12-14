import { http, HttpResponse } from 'msw'
import type { EventResponse } from '../features/events/types'
import { server } from './server'
import { testWedding } from './weddings'

/** An event of testWedding with every field set. */
export const testEvent: EventResponse = {
  id: '7c2d9e41-0000-4000-8000-000000000001',
  weddingId: testWedding.id,
  name: 'Ceremony',
  date: '2027-03-20',
  startTime: '14:00:00',
  venueName: "St Mary's Church",
  venueAddress: '2 St Stephens Avenue, Parnell, Auckland',
  createdAtUtc: '2026-12-01T09:30:00Z',
}

/** An event of testWedding with only the name set. */
export const testEventWithoutDetails: EventResponse = {
  id: '7c2d9e41-0000-4000-8000-000000000002',
  weddingId: testWedding.id,
  name: 'After party',
  date: null,
  startTime: null,
  venueName: null,
  venueAddress: null,
  createdAtUtc: '2026-12-01T09:31:00Z',
}

/** Answers GET /api/weddings/{weddingId}/events with these events (none by default). */
export function serveTestEvents(events: EventResponse[] = [], weddingId: string = testWedding.id): void {
  server.use(http.get(`/api/weddings/${weddingId}/events`, () => HttpResponse.json(events)))
}
