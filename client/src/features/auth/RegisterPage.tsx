import { type FormEvent, useState } from 'react'
import { Link, Navigate } from 'react-router'
import { FormError } from '../../components/FormError'
import { TextField } from '../../components/TextField'
import { getFieldErrors, getFormErrorMessage } from '../../lib/apiErrors'
import { useAuth } from './AuthContext'
import { useRegister } from './hooks'

export function RegisterPage() {
  const { isSignedIn } = useAuth()
  const register = useRegister()
  const [displayName, setDisplayName] = useState('')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')

  // Also how a successful registration leaves this page: logging in makes isSignedIn true.
  if (isSignedIn) {
    return <Navigate to="/" replace />
  }

  const handleSubmit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    register.mutate({ email, password, displayName })
  }

  const fieldErrors = getFieldErrors(register.error)

  return (
    <section className="mx-auto max-w-sm space-y-6">
      <h1 className="text-2xl font-semibold">Create an account</h1>

      <form onSubmit={handleSubmit} noValidate className="space-y-4">
        <FormError message={getFormErrorMessage(register.error)} />
        <TextField
          label="Your name"
          autoComplete="name"
          value={displayName}
          onChange={(event) => setDisplayName(event.target.value)}
          errors={fieldErrors.displayName}
        />
        <TextField
          label="Email"
          type="email"
          autoComplete="email"
          value={email}
          onChange={(event) => setEmail(event.target.value)}
          errors={fieldErrors.email}
        />
        <TextField
          label="Password"
          type="password"
          autoComplete="new-password"
          value={password}
          onChange={(event) => setPassword(event.target.value)}
          errors={fieldErrors.password}
        />
        <button
          type="submit"
          disabled={register.isPending}
          className="w-full rounded-md bg-rose-700 px-4 py-2 font-medium text-white hover:bg-rose-800 disabled:opacity-60"
        >
          {register.isPending ? 'Creating account…' : 'Create account'}
        </button>
      </form>

      <p className="text-sm">
        Already have an account?{' '}
        <Link to="/login" className="text-rose-700 underline">
          Log in
        </Link>
      </p>
    </section>
  )
}
