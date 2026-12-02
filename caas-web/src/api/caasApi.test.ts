import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createCaasApi } from './caasApi'
import type { AuthTokens } from './types'

const BASE_URL = 'http://api.test'

function tokens(name: string): AuthTokens {
  return {
    accessToken: `access-${name}`,
    accessTokenExpiresAt: new Date(Date.now() + 15 * 60_000).toISOString(),
    refreshToken: `refresh-${name}`,
    refreshTokenExpiresAt: new Date(Date.now() + 86_400_000).toISOString(),
    tokenType: 'Bearer',
  }
}

const json = (body: unknown, status = 200) => new Response(JSON.stringify(body), { status })
const status = (code: number) => new Response(null, { status: code })

function setup() {
  const fetchFn = vi.fn<typeof fetch>()
  const api = createCaasApi(BASE_URL, sessionStorage, fetchFn)
  const authHeader = (call: number) => (fetchFn.mock.calls[call][1]?.headers as Record<string, string>).Authorization
  return { api, fetchFn, authHeader }
}

describe('caasApi', () => {
  beforeEach(() => sessionStorage.clear())

  it('login stores the tokens and later requests carry the bearer token', async () => {
    const { api, fetchFn, authHeader } = setup()
    fetchFn.mockResolvedValueOnce(json(tokens('a'))).mockResolvedValueOnce(json([]))

    expect(await api.login('alice', 'secret')).toBe(true)
    await api.conversations()

    expect(fetchFn.mock.calls[0][0]).toBe(`${BASE_URL}/api/auth/login`)
    expect(fetchFn.mock.calls[0][1]?.body).toBe(JSON.stringify({ userName: 'alice', password: 'secret' }))
    expect(fetchFn.mock.calls[1][0]).toBe(`${BASE_URL}/api/conversations`)
    expect(authHeader(1)).toBe('Bearer access-a')
  })

  it('login resolves false for rejected credentials', async () => {
    const { api, fetchFn } = setup()
    fetchFn.mockResolvedValueOnce(status(401))

    expect(await api.login('alice', 'wrong')).toBe(false)
    expect(api.session.tokens).toBeNull()
  })

  it('refreshes once and retries a request that got 401', async () => {
    const { api, fetchFn, authHeader } = setup()
    api.session.signIn(tokens('a'))
    fetchFn
      .mockResolvedValueOnce(status(401))
      .mockResolvedValueOnce(json(tokens('b')))
      .mockResolvedValueOnce(json([{ messageId: 'm1' }]))

    const messages = await api.roomMessages('room-1')

    expect(messages).toEqual([{ messageId: 'm1' }])
    expect(fetchFn.mock.calls[1][0]).toBe(`${BASE_URL}/api/auth/refresh`)
    expect(authHeader(2)).toBe('Bearer access-b')
  })

  it('signs out when the refresh after a 401 fails', async () => {
    const { api, fetchFn } = setup()
    api.session.signIn(tokens('a'))
    fetchFn.mockResolvedValueOnce(status(401)).mockResolvedValueOnce(status(401))

    await expect(api.conversations()).rejects.toMatchObject({ status: 401 })
    expect(api.session.tokens).toBeNull()
  })

  it('logout revokes the refresh token and signs out even if the call fails', async () => {
    const { api, fetchFn } = setup()
    api.session.signIn(tokens('a'))
    fetchFn.mockRejectedValueOnce(new TypeError('network down'))

    await api.logout()

    expect(fetchFn.mock.calls[0][1]?.body).toBe(JSON.stringify({ refreshToken: 'refresh-a' }))
    expect(api.session.tokens).toBeNull()
  })

  it('markRoomRead accepts the empty 204 response', async () => {
    const { api, fetchFn } = setup()
    api.session.signIn(tokens('a'))
    fetchFn.mockResolvedValueOnce(status(204))

    await expect(api.markRoomRead('room-1')).resolves.toBeUndefined()
    expect(fetchFn.mock.calls[0][1]?.method).toBe('POST')
  })
})
