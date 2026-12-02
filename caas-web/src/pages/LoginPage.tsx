import { useState, type FormEvent } from 'react'

interface LoginPageProps {
  onLogin(userName: string, password: string): Promise<boolean>
}

export function LoginPage({ onLogin }: LoginPageProps) {
  const [userName, setUserName] = useState('')
  const [password, setPassword] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    setBusy(true)
    setError(null)
    try {
      if (!(await onLogin(userName.trim(), password))) setError('Invalid user name or password.')
    } catch {
      setError('Could not reach the server. Is the API running?')
    } finally {
      setBusy(false)
    }
  }

  return (
    <main className="login">
      <form className="login-card" onSubmit={submit}>
        <h1>CaaS Chat</h1>
        <p className="muted">Sign in to continue</p>

        <label>
          User name or email
          <input
            autoFocus
            autoComplete="username"
            value={userName}
            onChange={(event) => setUserName(event.target.value)}
            required
          />
        </label>
        <label>
          Password
          <input
            type="password"
            autoComplete="current-password"
            value={password}
            onChange={(event) => setPassword(event.target.value)}
            required
          />
        </label>

        {error && (
          <p className="error" role="alert">
            {error}
          </p>
        )}

        <button type="submit" disabled={busy}>
          {busy ? 'Signing in…' : 'Sign in'}
        </button>
      </form>
    </main>
  )
}
