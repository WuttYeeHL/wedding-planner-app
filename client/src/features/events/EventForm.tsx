import { type FormEvent, useState } from 'react'
import { Link } from 'react-router'
import { FormError } from '../../components/FormError'
import { TextField } from '../../components/TextField'
import { getFieldErrors, getFormErrorMessage } from '../../lib/apiErrors'
import type { EventDetailsRequest } from './types'

interface EventFormProps {
  /** The event's current details when editing; the form starts empty when this is left out. */
  initialValues?: EventDetailsRequest
  submitLabel: string
  pendingLabel: string
  isPending: boolean
  /** The error from the last save: field messages show next to their fields, anything else above the form. */
  error: unknown
  /** Where Cancel goes. */
  cancelPath: string
  onSubmit: (request: EventDetailsRequest) => void
}

/** The event fields, shared by the create and edit pages. */
export function EventForm({
  initialValues,
  submitLabel,
  pendingLabel,
  isPending,
  error,
  cancelPath,
  onSubmit,
}: EventFormProps) {
  // Inputs hold text: "" means not set. They are turned back into the request's shape on submit.
  const [name, setName] = useState(initialValues?.name ?? '')
  const [date, setDate] = useState(initialValues?.date ?? '')
  const [startTime, setStartTime] = useState(toTimeInputValue(initialValues?.startTime ?? null))
  const [venueName, setVenueName] = useState(initialValues?.venueName ?? '')
  const [venueAddress, setVenueAddress] = useState(initialValues?.venueAddress ?? '')

  const handleSubmit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    // No client-side checks: the API validates, and its messages are shown next to the fields.
    onSubmit({
      name,
      date: emptyToNull(date),
      startTime: toApiTime(startTime),
      venueName: emptyToNull(venueName),
      venueAddress: emptyToNull(venueAddress),
    })
  }

  const fieldErrors = getFieldErrors(error)

  return (
    <form onSubmit={handleSubmit} noValidate className="space-y-4">
      <FormError message={getFormErrorMessage(error)} />
      <TextField
        label="Event name"
        placeholder="Ceremony"
        value={name}
        onChange={(event) => setName(event.target.value)}
        errors={fieldErrors.name}
      />
      <TextField
        label="Date (optional)"
        type="date"
        value={date}
        onChange={(event) => setDate(event.target.value)}
        errors={fieldErrors.date}
      />
      <TextField
        label="Start time (optional)"
        type="time"
        value={startTime}
        onChange={(event) => setStartTime(event.target.value)}
        errors={fieldErrors.startTime}
      />
      <TextField
        label="Venue name (optional)"
        placeholder="St Mary's Church"
        value={venueName}
        onChange={(event) => setVenueName(event.target.value)}
        errors={fieldErrors.venueName}
      />
      <TextField
        label="Venue address (optional)"
        value={venueAddress}
        onChange={(event) => setVenueAddress(event.target.value)}
        errors={fieldErrors.venueAddress}
      />
      <div className="flex items-center gap-4">
        <button
          type="submit"
          disabled={isPending}
          className="rounded-md bg-rose-700 px-4 py-2 font-medium text-white hover:bg-rose-800 disabled:opacity-60"
        >
          {isPending ? pendingLabel : submitLabel}
        </button>
        <Link to={cancelPath} className="text-sm text-rose-700 underline">
          Cancel
        </Link>
      </div>
    </form>
  )
}

/** A blank or whitespace-only optional field is sent as null: not set. */
function emptyToNull(value: string): string | null {
  return value.trim() === '' ? null : value
}

/**
 * A time input gives "HH:mm"; the API sends and is sent "HH:mm:ss" (a C# TimeOnly). Adding ":00" here means
 * the client does not depend on whether the API also accepts the shorter form.
 */
function toApiTime(value: string): string | null {
  if (value === '') {
    return null
  }

  return /^\d{2}:\d{2}$/.test(value) ? `${value}:00` : value
}

/** The API's "HH:mm:ss" as a time input's "HH:mm"; with seconds the input would also show a seconds box. */
function toTimeInputValue(value: string | null): string {
  return value === null ? '' : value.slice(0, 5)
}
