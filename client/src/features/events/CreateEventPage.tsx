import { Link, useNavigate, useParams } from 'react-router'
import { EventForm } from './EventForm'
import { useCreateEvent } from './hooks'
import type { CreateEventRequest } from './types'

/** The page at /weddings/:weddingId/events/new. */
export function CreateEventPage() {
  const { weddingId } = useParams()

  // The route always has the parameter; this only tells TypeScript so.
  if (weddingId === undefined) {
    throw new Error('CreateEventPage must be rendered by a route with a :weddingId parameter.')
  }

  return <CreateEvent weddingId={weddingId} />
}

function CreateEvent({ weddingId }: { weddingId: string }) {
  const navigate = useNavigate()
  const createEvent = useCreateEvent(weddingId)
  const weddingPath = `/weddings/${weddingId}`

  const handleSubmit = (request: CreateEventRequest) => {
    // replace: "Back" from the wedding goes to where the user was before the form, not to a form already sent.
    createEvent.mutate(request, { onSuccess: () => navigate(weddingPath, { replace: true }) })
  }

  return (
    <section className="mx-auto max-w-sm space-y-6">
      <Link to={weddingPath} className="text-sm text-rose-700 underline">
        ← Back to the wedding
      </Link>
      <h1 className="text-2xl font-semibold">Add an event</h1>

      <EventForm
        submitLabel="Add event"
        pendingLabel="Adding event…"
        isPending={createEvent.isPending}
        error={createEvent.error}
        cancelPath={weddingPath}
        onSubmit={handleSubmit}
      />
    </section>
  )
}
