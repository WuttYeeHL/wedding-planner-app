import { fireEvent, render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { useState } from 'react'
import { describe, expect, it, vi } from 'vitest'
import { ConfirmDialog } from './ConfirmDialog'

interface Overrides {
  isPending?: boolean
  error?: string | null
  onConfirm?: () => void
  onCancel?: () => void
}

/** The dialog with fixed text. Returns the user-event instance for clicking. */
function renderDialog(open: boolean, overrides: Overrides = {}) {
  const user = userEvent.setup()
  const view = render(
    <ConfirmDialog
      open={open}
      title="Delete event?"
      message='"Ceremony" will be removed. This cannot be undone.'
      confirmLabel="Delete event"
      pendingLabel="Deleting…"
      onConfirm={vi.fn()}
      onCancel={vi.fn()}
      {...overrides}
    />,
  )

  return { user, ...view }
}

/** Opens the dialog from a button and closes it on Cancel, the way a page will use it. */
function DeleteButtonWithDialog({ onConfirm }: { onConfirm: () => void }) {
  const [open, setOpen] = useState(false)

  return (
    <>
      <button type="button" onClick={() => setOpen(true)}>
        Delete
      </button>
      <ConfirmDialog
        open={open}
        title="Delete event?"
        message="This cannot be undone."
        confirmLabel="Delete event"
        onConfirm={onConfirm}
        onCancel={() => setOpen(false)}
      />
    </>
  )
}

describe('ConfirmDialog', () => {
  it('is hidden while closed', () => {
    renderDialog(false)

    expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
  })

  it('shows the title, message and buttons when open, named for screen readers', () => {
    renderDialog(true)

    const dialog = screen.getByRole('dialog', { name: 'Delete event?' })
    expect(dialog).toHaveAccessibleDescription('"Ceremony" will be removed. This cannot be undone.')
    expect(screen.getByRole('button', { name: 'Cancel' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Delete event' })).toBeInTheDocument()
  })

  it('focuses Cancel when it opens, so Enter does not confirm by accident', () => {
    renderDialog(true)

    expect(screen.getByRole('button', { name: 'Cancel' })).toHaveFocus()
  })

  it('calls onConfirm when the confirm button is clicked', async () => {
    const onConfirm = vi.fn()
    const { user } = renderDialog(true, { onConfirm })

    await user.click(screen.getByRole('button', { name: 'Delete event' }))

    expect(onConfirm).toHaveBeenCalledOnce()
  })

  it('calls onCancel when Cancel is clicked', async () => {
    const onCancel = vi.fn()
    const { user } = renderDialog(true, { onCancel })

    await user.click(screen.getByRole('button', { name: 'Cancel' }))

    expect(onCancel).toHaveBeenCalledOnce()
  })

  it('calls onCancel when Esc is pressed', () => {
    const onCancel = vi.fn()
    renderDialog(true, { onCancel })

    // In a browser, Esc on a modal dialog fires "cancel"; jsdom does not, so the event is fired here.
    fireEvent(screen.getByRole('dialog'), new Event('cancel', { cancelable: true }))

    expect(onCancel).toHaveBeenCalledOnce()
  })

  it('disables both buttons and ignores Esc while the action runs', () => {
    const onCancel = vi.fn()
    renderDialog(true, { isPending: true, onCancel })

    fireEvent(screen.getByRole('dialog'), new Event('cancel', { cancelable: true }))

    expect(screen.getByRole('button', { name: 'Cancel' })).toBeDisabled()
    expect(screen.getByRole('button', { name: 'Deleting…' })).toBeDisabled()
    expect(onCancel).not.toHaveBeenCalled()
  })

  it('shows an error inside the dialog', () => {
    renderDialog(true, { error: 'Something went wrong. Please try again.' })

    expect(screen.getByRole('alert')).toHaveTextContent('Something went wrong. Please try again.')
  })

  it('opens and closes with its parent state', async () => {
    const user = userEvent.setup()
    const onConfirm = vi.fn()
    render(<DeleteButtonWithDialog onConfirm={onConfirm} />)

    await user.click(screen.getByRole('button', { name: 'Delete' }))
    expect(screen.getByRole('dialog', { name: 'Delete event?' })).toBeInTheDocument()

    await user.click(screen.getByRole('button', { name: 'Cancel' }))
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
    expect(onConfirm).not.toHaveBeenCalled()
  })
})
