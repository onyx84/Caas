import { useEffect, useState, useSyncExternalStore } from 'react'
import { createCaasApi } from './api/caasApi'
import type { CurrentUser } from './api/types'
import { ChatPage } from './pages/ChatPage'
import { LoginPage } from './pages/LoginPage'

const api = createCaasApi(import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5074', sessionStorage)

export default function App() {
  const signedIn = useSyncExternalStore(api.session.subscribe, () => api.session.tokens !== null)
  const [user, setUser] = useState<CurrentUser | null>(null)

  useEffect(() => {
    if (!signedIn) return
    let cancelled = false
    api.me().then(
      (me) => !cancelled && setUser(me),
      () => api.session.signOut(),
    )
    return () => {
      cancelled = true
      setUser(null)
    }
  }, [signedIn])

  if (!signedIn) return <LoginPage onLogin={api.login} />
  if (!user) return <p className="empty muted">Loading…</p>
  return <ChatPage api={api} user={user} onLogout={() => void api.logout()} />
}
