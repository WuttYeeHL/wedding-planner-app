import { Link, useNavigate, useParams } from 'react-router'
import { FormError } from '../../components/FormError'
import { ApiError } from '../../lib/apiClient'
import { getFormErrorMessage } from '../../lib/apiErrors'
import { EventForm } from './EventForm'
import { useEvent, useUpdateEvent } from './hooks'
import type { EventResponse, UpdateEventRequest } from './types'

/** The page at /weddings/:weddingId/events/:eventId/edit. */
export function EditEventPage() {
  const { weddingId, eventId } = useParams()

  // The route always has both parameters; this only tells TypeScript so.
  if (weddingId === undefined || eventId === undefined) {
    throw new Error('EditEventPage must be rendered by a route with :weddingId and :eventId parameters.')
  }

  return <EditEvent weddingId={weddingId} eventId={eventId} />
}

function EditEvent({ weddingId, eventId }: { weddingId: string; eventId: string }) {
  const event = useEvent(weddingId, eventId)
  const weddingPath = `/weddings/${weddingId}`

  return (
    <section className="mx-auto max-w-sm space-y-6">
      <Link to={weddingPath} className="text-sm text-rose-700 underline">
        ← Back to the wedding
      </Link>

      {event.isPending && <p className="text-stone-600">Loading the event…</p>}

      {/* The API answers 404 when the event does not exist, is in another wedding, or the user is not a member. */}
      {event.error instanceof ApiError && event.error.status === 404 ? (
        <EventNotFound />
      ) : (
        <FormError message={getFormErrorMessage(event.error)} />
      )}

      {/* The form is only created once the event has loaded, so it starts with the event's details. */}
      {event.data && <EditEventForm weddingId={weddingId} event={event.data} />}
    </section>
  )
}

function EditEventForm({ weddingId, event }: { weddingId: string; event: EventResponse }) {
  const navigate = useNavigate()
  const updateEvent = useUpdateEvent(weddingId)
  const weddingPath = `/weddings/${weddingId}`

  const handleSubmit = (request: UpdateEventRequest) => {
    // replace: "Back" from the wedding does not return to a form that was already sent.
    updateEvent.mutate({ id: event.id, request }, { onSuccess: () => navigate(weddingPath, { replace: true }) })
  }

  return (
    <>
      <h1 className="text-2xl font-semibold">Edit {event.name}</h1>

      {/* The form keeps what the user types: a background refresh of the event does not reset it. */}
      <EventForm
        initialValues={{
          name: event.name,
          date: event.date,
          startTime: event.startTime,
          venueName: event.venueName,
          venueAddress: event.venueAddress,
        }}
        submitLabel="Save changes"
        pendingLabel="Saving…"
        isPending={updateEvent.isPending}
        error={updateEvent.error}
        cancelPath={weddingPath}
        onSubmit={handleSubmit}
      />
    </>
  )
}

function EventNotFound() {
  return (
    <div className="space-y-2">
      <h1 className="text-2xl font-semibold">Event not found</h1>
      <p>This event does not exist, or you are not a member of its wedding.</p>
    </div>
  )
}
