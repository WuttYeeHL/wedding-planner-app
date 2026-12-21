import { Link, useParams } from 'react-router'
import { FormError } from '../../components/FormError'
import { ApiError } from '../../lib/apiClient'
import { getFormErrorMessage } from '../../lib/apiErrors'
import { formatDateOnly, formatNzd } from '../../lib/format'
import { EventsSection } from '../events/EventsSection'
import { useWedding } from './hooks'
import type { WeddingResponse } from './types'

/** The page at /weddings/:weddingId. */
export function WeddingDetailsPage() {
  const { weddingId } = useParams()

  // The route always has the parameter; this only tells TypeScript so.
  if (weddingId === undefined) {
    throw new Error('WeddingDetailsPage must be rendered by a route with a :weddingId parameter.')
  }

  return <WeddingDetails id={weddingId} />
}

function WeddingDetails({ id }: { id: string }) {
  const wedding = useWedding(id)

  return (
    <section className="space-y-6">
      <Link to="/weddings" className="text-sm text-rose-700 underline">
        ← All weddings
      </Link>

      {wedding.isPending && <p className="text-stone-600">Loading the wedding…</p>}

      {/* The API answers 404 both when the wedding does not exist and when the user is not a member. */}
      {wedding.error instanceof ApiError && wedding.error.status === 404 ? (
        <WeddingNotFound />
      ) : (
        <FormError message={getFormErrorMessage(wedding.error)} />
      )}

      {/* Inside the summary, so the events are only requested once the wedding has loaded. */}
      {wedding.data && <WeddingSummary wedding={wedding.data} />}
    </section>
  )
}

function WeddingSummary({ wedding }: { wedding: WeddingResponse }) {
  return (
    <>
      <div className="flex items-center justify-between gap-4">
        <h1 className="text-2xl font-semibold">{wedding.name}</h1>
        <span className="rounded-full bg-rose-50 px-2.5 py-0.5 text-xs font-medium text-rose-800">
          {wedding.myRole}
        </span>
      </div>

      <dl className="grid gap-4 rounded-md border border-stone-200 bg-white p-4 sm:grid-cols-2">
        <div>
          <dt className="text-sm text-stone-600">Wedding date</dt>
          <dd className="font-medium">
            {wedding.weddingDate === null ? 'Date not set' : formatDateOnly(wedding.weddingDate)}
          </dd>
        </div>
        <div>
          <dt className="text-sm text-stone-600">Total budget</dt>
          <dd className="font-medium">{formatNzd(wedding.totalBudget)}</dd>
        </div>
      </dl>

      <EventsSection weddingId={wedding.id} />
    </>
  )
}

function WeddingNotFound() {
  return (
    <div className="space-y-2">
      <h1 className="text-2xl font-semibold">Wedding not found</h1>
      <p>This wedding does not exist, or you are not one of its members.</p>
    </div>
  )
}
