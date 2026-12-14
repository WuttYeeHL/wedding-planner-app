import { Link } from 'react-router'
import { FormError } from '../../components/FormError'
import { getFormErrorMessage } from '../../lib/apiErrors'
import { formatDateOnly } from '../../lib/format'
import { useWeddings } from './hooks'
import type { WeddingSummaryResponse } from './types'

const newWeddingPath = '/weddings/new'

/** The signed-in user's weddings: the home page of the app. */
export function WeddingsListPage() {
  const weddings = useWeddings()
  const hasWeddings = weddings.data !== undefined && weddings.data.length > 0

  return (
    <section className="space-y-6">
      <div className="flex items-center justify-between">
        <h1 className="text-2xl font-semibold">Your weddings</h1>
        {/* The empty state has its own button, so this one is only for a list that has weddings. */}
        {hasWeddings && (
          <Link
            to={newWeddingPath}
            className="rounded-md bg-rose-700 px-4 py-2 text-sm font-medium text-white hover:bg-rose-800"
          >
            New wedding
          </Link>
        )}
      </div>

      {weddings.isPending && <p className="text-stone-600">Loading your weddings…</p>}

      <FormError message={getFormErrorMessage(weddings.error)} />

      {weddings.data?.length === 0 && <EmptyState />}

      {weddings.data !== undefined && weddings.data.length > 0 && (
        <ul className="divide-y divide-stone-200 rounded-md border border-stone-200 bg-white">
          {weddings.data.map((wedding) => (
            <WeddingRow key={wedding.id} wedding={wedding} />
          ))}
        </ul>
      )}
    </section>
  )
}

function WeddingRow({ wedding }: { wedding: WeddingSummaryResponse }) {
  return (
    <li>
      <Link
        to={`/weddings/${wedding.id}`}
        className="flex items-center justify-between gap-4 px-4 py-3 hover:bg-stone-50"
      >
        <div>
          <p className="font-medium">{wedding.name}</p>
          <p className="text-sm text-stone-600">
            {wedding.weddingDate === null ? 'Date not set' : formatDateOnly(wedding.weddingDate)}
          </p>
        </div>
        <span className="rounded-full bg-rose-50 px-2.5 py-0.5 text-xs font-medium text-rose-800">
          {wedding.myRole}
        </span>
      </Link>
    </li>
  )
}

function EmptyState() {
  return (
    <div className="space-y-4 rounded-md border border-dashed border-stone-300 bg-white px-4 py-8 text-center">
      <p className="text-stone-600">You have no weddings yet.</p>
      <Link
        to={newWeddingPath}
        className="inline-block rounded-md bg-rose-700 px-4 py-2 font-medium text-white hover:bg-rose-800"
      >
        Plan your first wedding
      </Link>
    </div>
  )
}
