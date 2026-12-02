import { ApiError, createAuthorizedFetch, createFetchJson } from './http'
import { createSession, type Session } from './session'
import type { AuthTokens, ChatMessage, Conversation, CurrentUser } from './types'

export const MESSAGE_PAGE_SIZE = 50

export interface CaasApi {
  readonly baseUrl: string
  readonly session: Session
  /** Signs in with a user name or email; resolves false when the credentials are rejected. */
  login(userName: string, password: string): Promise<boolean>
  logout(): Promise<void>
  me(): Promise<CurrentUser>
  conversations(): Promise<Conversation[]>
  /** The latest messages of a room, oldest first. */
  roomMessages(roomId: string): Promise<ChatMessage[]>
  markRoomRead(roomId: string): Promise<void>
}

export function createCaasApi(baseUrl: string, storage: Storage, fetchFn?: typeof fetch): CaasApi {
  const fetchJson = createFetchJson(baseUrl, fetchFn)
  const session = createSession({
    storage,
    refreshTokens: (refreshToken) => fetchJson<AuthTokens>('/api/auth/refresh', { method: 'POST', body: { refreshToken } }),
  })
  const authorized = createAuthorizedFetch(fetchJson, session)

  return {
    baseUrl,
    session,
    async login(userName, password) {
      try {
        session.signIn(await fetchJson<AuthTokens>('/api/auth/login', { method: 'POST', body: { userName, password } }))
        return true
      } catch (error) {
        if (error instanceof ApiError && (error.status === 401 || error.status === 400)) return false
        throw error
      }
    },
    async logout() {
      const refreshToken = session.tokens?.refreshToken
      try {
        if (refreshToken) await authorized('/api/auth/logout', { method: 'POST', body: { refreshToken } })
      } catch {
        // The refresh token simply expires server-side; signing out locally is what matters.
      } finally {
        session.signOut()
      }
    },
    me: () => authorized<CurrentUser>('/api/auth/me'),
    conversations: () => authorized<Conversation[]>('/api/conversations'),
    roomMessages: (roomId) => authorized<ChatMessage[]>(`/api/rooms/${roomId}/messages?limit=${MESSAGE_PAGE_SIZE}`),
    markRoomRead: (roomId) => authorized<void>(`/api/rooms/${roomId}/read`, { method: 'POST' }),
  }
}
