import { type ReactNode, type SyntheticEvent, useEffect, useId, useRef } from 'react'
import { FormError } from './FormError'

interface ConfirmDialogProps {
  /** Whether the dialog is showing. The parent owns this: the dialog asks to close through onCancel. */
  open: boolean
  title: string
  /** What will happen, for example what is deleted and that it cannot be undone. */
  message: ReactNode
  /** The confirm button's text, naming the action (for example "Delete event"), not just "OK". */
  confirmLabel: string
  /** The confirm button's text while the action runs (for example "Deleting…"). */
  pendingLabel?: string
  /** While true both buttons are disabled and Esc does nothing, so the action cannot be sent twice or left half-seen. */
  isPending?: boolean
  /** Why the action failed. Shown in the dialog, so the user can try again or cancel. */
  error?: string | null
  onConfirm: () => void
  onCancel: () => void
}

/**
 * Asks the user to confirm an action that cannot be undone, such as a delete. Its confirm button is red.
 *
 * Built on the HTML <dialog> element opened with showModal(), so the browser dims and blocks the page,
 * keeps focus inside the dialog, closes it with Esc and, when it closes, puts focus back where it was.
 */
export function ConfirmDialog({
  open,
  title,
  message,
  confirmLabel,
  pendingLabel = confirmLabel,
  isPending = false,
  error = null,
  onConfirm,
  onCancel,
}: ConfirmDialogProps) {
  const dialogRef = useRef<HTMLDialogElement>(null)
  const cancelRef = useRef<HTMLButtonElement>(null)
  const titleId = useId()
  const messageId = useId()

  // Keeps the browser's dialog in step with the open prop.
  useEffect(() => {
    const dialog = dialogRef.current
    if (dialog === null) {
      return
    }

    if (open && !dialog.open) {
      dialog.showModal()
      // Focus the safe choice first, so pressing Enter straight away does not confirm.
      cancelRef.current?.focus()
    } else if (!open && dialog.open) {
      dialog.close()
    }
  }, [open])

  // Esc fires "cancel". The browser's own close is prevented so the open prop stays in charge.
  const handleCancelEvent = (event: SyntheticEvent<HTMLDialogElement>) => {
    event.preventDefault()
    if (!isPending) {
      onCancel()
    }
  }

  // Browsers can still close the dialog themselves (for example Chrome after a second Esc in a row).
  // If that happens while the parent thinks it is open, tell the parent, so the two do not disagree.
  const handleClose = () => {
    if (open) {
      onCancel()
    }
  }

  return (
    <dialog
      ref={dialogRef}
      aria-labelledby={titleId}
      aria-describedby={messageId}
      onCancel={handleCancelEvent}
      onClose={handleClose}
      // m-auto: Tailwind's reset removes the margin that centres a dialog by default.
      className="m-auto w-[calc(100%-2rem)] max-w-md rounded-md p-6 shadow-lg backdrop:bg-black/40"
    >
      <h2 id={titleId} className="text-lg font-semibold">
        {title}
      </h2>
      <div id={messageId} className="mt-2 text-stone-700">
        {message}
      </div>

      {error !== null && (
        <div className="mt-4">
          <FormError message={error} />
        </div>
      )}

      <div className="mt-6 flex justify-end gap-3">
        <button
          ref={cancelRef}
          type="button"
          onClick={onCancel}
          disabled={isPending}
          className="rounded-md border border-stone-300 px-4 py-2 font-medium hover:bg-stone-50 disabled:opacity-60"
        >
          Cancel
        </button>
        <button
          type="button"
          onClick={onConfirm}
          disabled={isPending}
          className="rounded-md bg-red-700 px-4 py-2 font-medium text-white hover:bg-red-800 disabled:opacity-60"
        >
          {isPending ? pendingLabel : confirmLabel}
        </button>
      </div>
    </dialog>
  )
}
