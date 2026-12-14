// Mirror the API's event DTOs (WeddingPlanner.Application/Events). Keep them in step when those change.

/**
 * The editable fields of an event, sent to create one (POST) or to replace one (PUT).
 * PUT replaces every field: a field sent as null is cleared, not kept.
 */
export interface EventDetailsRequest {
  name: string
  /** A date with no time, "YYYY-MM-DD"; null when it is not set yet. */
  date: string | null
  /** Local start time at the venue (New Zealand time, not UTC), "HH:mm:ss"; null when it is not set yet. */
  startTime: string | null
  venueName: string | null
  venueAddress: string | null
}

export type CreateEventRequest = EventDetailsRequest

export type UpdateEventRequest = EventDetailsRequest

/** An event's details. */
export interface EventResponse {
  id: string
  weddingId: string
  name: string
  /** "YYYY-MM-DD", or null when the date is not set. */
  date: string | null
  /** Local time at the venue (not UTC), "HH:mm:ss", or null when it is not set. */
  startTime: string | null
  venueName: string | null
  venueAddress: string | null
  createdAtUtc: string
}
