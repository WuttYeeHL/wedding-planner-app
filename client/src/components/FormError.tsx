/** An error about the whole form (for example wrong credentials), shown above its fields. */
export function FormError({ message }: { message: string | null }) {
  if (message === null) {
    return null
  }

  // role="alert" makes screen readers announce the message as soon as it appears.
  return (
    <p role="alert" className="rounded-md border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-800">
      {message}
    </p>
  )
}
