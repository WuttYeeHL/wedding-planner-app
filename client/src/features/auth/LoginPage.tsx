import { type FormEvent, useState } from 'react'
import { Link, Navigate, useLocation } from 'react-router'
import { FormError } from '../../components/FormError'
import { TextField } from '../../components/TextField'
import { getFieldErrors, getFormErrorMessage } from '../../lib/apiErrors'
import { useAuth } from './AuthContext'
import { useLogin } from './hooks'
import type { LoginRedirectState } from './RequireAuth'

export function LoginPage() {
  const { isSignedIn } = useAuth()
  const location = useLocation()
  const login = useLogin()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')

  // Where RequireAuth sent the user from, or the home page when they came here directly.
  const redirectTo = (location.state as LoginRedirectState | null)?.from ?? '/'

  // Also how a successful login leaves this page: storing the token makes isSignedIn true.
  if (isSignedIn) {
    return <Navigate to={redirectTo} replace />
  }

  const handleSubmit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    // No client-side checks: the API validates, and its messages are shown next to the fields.
    login.mutate({ email, password })
  }

  const fieldErrors = getFieldErrors(login.error)

  return (
    <section className="mx-auto max-w-sm space-y-6">
      <h1 className="text-2xl font-semibold">Log in</h1>

      <form onSubmit={handleSubmit} noValidate className="space-y-4">
        <FormError message={getFormErrorMessage(login.error)} />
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
          autoComplete="current-password"
          value={password}
          onChange={(event) => setPassword(event.target.value)}
          errors={fieldErrors.password}
        />
        <button
          type="submit"
          disabled={login.isPending}
          className="w-full rounded-md bg-rose-700 px-4 py-2 font-medium text-white hover:bg-rose-800 disabled:opacity-60"
        >
          {login.isPending ? 'Logging in…' : 'Log in'}
        </button>
      </form>

      <p className="text-sm">
        New here?{' '}
        <Link to="/register" className="text-rose-700 underline">
          Create an account
        </Link>
      </p>
    </section>
  )
}
