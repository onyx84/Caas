import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createSession, REFRESH_MARGIN_MS } from './session'
import type { AuthTokens } from './types'

const NOW = Date.parse('2026-12-01T10:00:00Z')

function tokens(name: string, expiresInMs: number): AuthTokens {
  return {
    accessToken: `access-${name}`,
    accessTokenExpiresAt: new Date(NOW + expiresInMs).toISOString(),
    refreshToken: `refresh-${name}`,
    refreshTokenExpiresAt: new Date(NOW + 86_400_000).toISOString(),
    tokenType: 'Bearer',
  }
}

describe('session', () => {
  beforeEach(() => sessionStorage.clear())

  const create = (refreshTokens = vi.fn<(token: string) => Promise<AuthTokens>>()) => ({
    refreshTokens,
    session: createSession({ storage: sessionStorage, refreshTokens, now: () => NOW }),
  })

  it('returns the stored token without refreshing while it is fresh', async () => {
    const { session, refreshTokens } = create()
    session.signIn(tokens('a', 5 * 60_000))

    expect(await session.getAccessToken()).toBe('access-a')
    expect(refreshTokens).not.toHaveBeenCalled()
  })

  it('refreshes when the access token is about to expire', async () => {
    const { session, refreshTokens } = create()
    refreshTokens.mockResolvedValue(tokens('b', 5 * 60_000))
    session.signIn(tokens('a', REFRESH_MARGIN_MS - 1))

    expect(await session.getAccessToken()).toBe('access-b')
    expect(refreshTokens).toHaveBeenCalledWith('refresh-a')
  })

  it('shares one refresh between concurrent callers', async () => {
    const { session, refreshTokens } = create()
    refreshTokens.mockResolvedValue(tokens('b', 5 * 60_000))
    session.signIn(tokens('a', 0))

    const results = await Promise.all([session.getAccessToken(), session.getAccessToken(), session.refresh()])

    expect(results).toEqual(['access-b', 'access-b', true])
    expect(refreshTokens).toHaveBeenCalledTimes(1)
  })

  it('signs out and notifies when the refresh fails', async () => {
    const { session, refreshTokens } = create()
    refreshTokens.mockRejectedValue(new Error('401'))
    session.signIn(tokens('a', 0))
    const listener = vi.fn()
    session.subscribe(listener)

    expect(await session.getAccessToken()).toBeNull()
    expect(session.tokens).toBeNull()
    expect(listener).toHaveBeenCalledTimes(1)
  })

  it('survives a reload through sessionStorage', () => {
    create().session.signIn(tokens('a', 60_000))

    expect(create().session.tokens?.accessToken).toBe('access-a')
  })

  it('forgets the tokens on sign-out', () => {
    const { session } = create()
    session.signIn(tokens('a', 60_000))
    session.signOut()

    expect(create().session.tokens).toBeNull()
  })
})
