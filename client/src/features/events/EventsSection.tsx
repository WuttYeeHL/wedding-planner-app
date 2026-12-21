import { useId } from 'react'
import { Link } from 'react-router'
import { FormError } from '../../components/FormError'
import { getFormErrorMessage } from '../../lib/apiErrors'
import { formatDateOnly, formatTimeOnly } from '../../lib/format'
import { useEvents } from './hooks'
import type { EventResponse } from './types'

/** The wedding's events, in the running order the API gives, with links to add and edit them. */
export function EventsSection({ weddingId }: { weddingId: string }) {
  const events = useEvents(weddingId)
  const headingId = useId()
  const newEventPath = `/weddings/${weddingId}/events/new`
  const hasEvents = events.data !== undefined && events.data.length > 0

  return (
    <section aria-labelledby={headingId} className="space-y-4">
      <div className="flex items-center justify-between">
        <h2 id={headingId} className="text-xl font-semibold">
          Events
        </h2>
        {/* The empty state has its own link, so this one is only for a list that has events. */}
        {hasEvents && (
          <Link
            to={newEventPath}
            className="rounded-md bg-rose-700 px-4 py-2 text-sm font-medium text-white hover:bg-rose-800"
          >
            Add event
          </Link>
        )}
      </div>

      {events.isPending && <p className="text-stone-600">Loading the events…</p>}

      <FormError message={getFormErrorMessage(events.error)} />

      {events.data?.length === 0 && <EmptyState newEventPath={newEventPath} />}

      {hasEvents && (
        <ul className="divide-y divide-stone-200 rounded-md border border-stone-200 bg-white">
          {events.data.map((event) => (
            <EventRow key={event.id} weddingId={weddingId} event={event} />
          ))}
        </ul>
      )}
    </section>
  )
}

function EventRow({ weddingId, event }: { weddingId: string; event: EventResponse }) {
  const venue = [event.venueName, event.venueAddress].filter((part) => part !== null).join(', ')

  return (
    <li className="flex items-start justify-between gap-4 px-4 py-3">
      <div>
        <p className="font-medium">{event.name}</p>
        <p className="text-sm text-stone-600">{describeWhen(event)}</p>
        {venue !== '' && <p className="text-sm text-stone-600">{venue}</p>}
      </div>
      {/* Every row has an "Edit" link, so the accessible name says which event it edits. */}
      <Link
        to={`/weddings/${weddingId}/events/${event.id}/edit`}
        aria-label={`Edit ${event.name}`}
        className="text-sm text-rose-700 underline"
      >
        Edit
      </Link>
    </li>
  )
}

/** For example "20 March 2027 · 2:00 pm", "20 March 2027" or "Date not set". */
function describeWhen(event: EventResponse): string {
  const date = event.date === null ? 'Date not set' : formatDateOnly(event.date)

  return event.startTime === null ? date : `${date} · ${formatTimeOnly(event.startTime)}`
}

function EmptyState({ newEventPath }: { newEventPath: string }) {
  return (
    <div className="space-y-4 rounded-md border border-dashed border-stone-300 bg-white px-4 py-8 text-center">
      <p className="text-stone-600">No events yet. Add the ceremony, reception or any other part of the day.</p>
      <Link
        to={newEventPath}
        className="inline-block rounded-md bg-rose-700 px-4 py-2 font-medium text-white hover:bg-rose-800"
      >
        Add your first event
      </Link>
    </div>
  )
}
