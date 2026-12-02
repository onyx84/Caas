import type { AuthTokens } from './types'

const STORAGE_KEY = 'caas.session'

/** Refresh this long before the access token expires, so a request never leaves with an expired token. */
export const REFRESH_MARGIN_MS = 30_000

export type RefreshTokens = (refreshToken: string) => Promise<AuthTokens>

export interface Session {
  readonly tokens: AuthTokens | null
  /** A valid access token, refreshing first when it is about to expire; null when signed out. */
  getAccessToken(): Promise<string | null>
  /** Rotates the tokens; signs out when that fails. Concurrent callers share one request, because a refresh token works only once. */
  refresh(): Promise<boolean>
  signIn(tokens: AuthTokens): void
  signOut(): void
  /** Notifies on sign-in and sign-out (including a failed refresh). Returns an unsubscribe function. */
  subscribe(listener: () => void): () => void
}

export interface SessionOptions {
  storage: Storage
  refreshTokens: RefreshTokens
  now?: () => number
}

/** Tokens live in sessionStorage (ADR 0019): they survive a reload but not closing the tab. */
export function createSession({ storage, refreshTokens, now = Date.now }: SessionOptions): Session {
  let tokens = readStoredTokens(storage)
  let inFlightRefresh: Promise<boolean> | null = null
  const listeners = new Set<() => void>()

  const setTokens = (next: AuthTokens | null) => {
    const signedInChanged = (tokens === null) !== (next === null)
    tokens = next
    if (next) storage.setItem(STORAGE_KEY, JSON.stringify(next))
    else storage.removeItem(STORAGE_KEY)
    if (signedInChanged) listeners.forEach((listener) => listener())
  }

  const refresh = (): Promise<boolean> => {
    if (!tokens) return Promise.resolve(false)
    inFlightRefresh ??= refreshTokens(tokens.refreshToken)
      .catch(() => null)
      .then((rotated) => {
        setTokens(rotated)
        return rotated !== null
      })
      .finally(() => {
        inFlightRefresh = null
      })
    return inFlightRefresh
  }

  const isExpiring = (current: AuthTokens) => Date.parse(current.accessTokenExpiresAt) - now() <= REFRESH_MARGIN_MS

  return {
    get tokens() {
      return tokens
    },
    async getAccessToken() {
      if (inFlightRefresh) await inFlightRefresh
      if (tokens && isExpiring(tokens)) await refresh()
      return tokens?.accessToken ?? null
    },
    refresh,
    signIn: (next) => setTokens(next),
    signOut: () => setTokens(null),
    subscribe(listener) {
      listeners.add(listener)
      return () => {
        listeners.delete(listener)
      }
    },
  }
}

function readStoredTokens(storage: Storage): AuthTokens | null {
  try {
    const raw = storage.getItem(STORAGE_KEY)
    return raw ? (JSON.parse(raw) as AuthTokens) : null
  } catch {
    return null
  }
}
