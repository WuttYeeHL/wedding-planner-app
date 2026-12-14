import { type FormEvent, useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { FormError } from '../../components/FormError'
import { TextField } from '../../components/TextField'
import { getFieldErrors, getFormErrorMessage } from '../../lib/apiErrors'
import { useCreateWedding } from './hooks'

export function CreateWeddingPage() {
  const navigate = useNavigate()
  const createWedding = useCreateWedding()
  const [name, setName] = useState('')
  // Inputs hold text: the date input gives "YYYY-MM-DD" (or "" when empty), the budget is converted on submit.
  const [weddingDate, setWeddingDate] = useState('')
  const [totalBudget, setTotalBudget] = useState('')

  const handleSubmit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    // No client-side checks: the API validates, and its messages are shown next to the fields.
    createWedding.mutate(
      {
        name,
        weddingDate: weddingDate === '' ? null : weddingDate,
        // An empty budget is $0, as the placeholder shows: the couple can set it later.
        totalBudget: totalBudget === '' ? 0 : Number(totalBudget),
      },
      // replace: "Back" from the new wedding goes to the list, not to a form that was already sent.
      { onSuccess: (wedding) => navigate(`/weddings/${wedding.id}`, { replace: true }) },
    )
  }

  const fieldErrors = getFieldErrors(createWedding.error)

  return (
    <section className="mx-auto max-w-sm space-y-6">
      <h1 className="text-2xl font-semibold">Plan a new wedding</h1>

      <form onSubmit={handleSubmit} noValidate className="space-y-4">
        <FormError message={getFormErrorMessage(createWedding.error)} />
        <TextField
          label="Wedding name"
          placeholder="Aroha & Tom"
          value={name}
          onChange={(event) => setName(event.target.value)}
          errors={fieldErrors.name}
        />
        <TextField
          label="Wedding date (optional)"
          type="date"
          value={weddingDate}
          onChange={(event) => setWeddingDate(event.target.value)}
          errors={fieldErrors.weddingDate}
        />
        <TextField
          label="Total budget (NZD)"
          type="number"
          inputMode="decimal"
          min="0"
          step="0.01"
          placeholder="0"
          value={totalBudget}
          onChange={(event) => setTotalBudget(event.target.value)}
          errors={fieldErrors.totalBudget}
        />
        <div className="flex items-center gap-4">
          <button
            type="submit"
            disabled={createWedding.isPending}
            className="rounded-md bg-rose-700 px-4 py-2 font-medium text-white hover:bg-rose-800 disabled:opacity-60"
          >
            {createWedding.isPending ? 'Creating wedding…' : 'Create wedding'}
          </button>
          <Link to="/weddings" className="text-sm text-rose-700 underline">
            Cancel
          </Link>
        </div>
      </form>
    </section>
  )
}
