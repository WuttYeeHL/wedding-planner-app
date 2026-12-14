import { type InputHTMLAttributes, useId } from 'react'

interface TextFieldProps extends Omit<InputHTMLAttributes<HTMLInputElement>, 'id'> {
  label: string
  /** Validation messages from the API for this field. */
  errors?: string[]
}

/**
 * A labelled input that shows its validation messages underneath.
 * The messages are linked with aria-describedby, so screen readers read them with the field.
 */
export function TextField({ label, errors = [], className, ...inputProps }: TextFieldProps) {
  const id = useId()
  const errorId = `${id}-errors`
  const hasErrors = errors.length > 0

  return (
    <div className="space-y-1">
      <label htmlFor={id} className="block text-sm font-medium">
        {label}
      </label>
      <input
        id={id}
        aria-invalid={hasErrors}
        aria-describedby={hasErrors ? errorId : undefined}
        className={`block w-full rounded-md border px-3 py-2 ${hasErrors ? 'border-red-600' : 'border-stone-300'} ${className ?? ''}`}
        {...inputProps}
      />
      {hasErrors && (
        <ul id={errorId} className="text-sm text-red-700">
          {errors.map((message) => (
            <li key={message}>{message}</li>
          ))}
        </ul>
      )}
    </div>
  )
}
