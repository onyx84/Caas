import type { Session } from './session'

export class ApiError extends Error {
  readonly status: number

  constructor(status: number, message: string) {
    super(message)
    this.name = 'ApiError'
    this.status = status
  }
}

export interface RequestOptions {
  method?: 'GET' | 'POST'
  body?: unknown
}

export type FetchJson = <T>(path: string, options?: RequestOptions, accessToken?: string | null) => Promise<T>
export type AuthorizedFetch = <T>(path: string, options?: RequestOptions) => Promise<T>

/** A JSON request against the API. Throws {@link ApiError} for non-2xx responses; an empty body resolves to undefined. */
export function createFetchJson(baseUrl: string, fetchFn: typeof fetch = (...args) => fetch(...args)): FetchJson {
  return async <T>(path: string, { method = 'GET', body }: RequestOptions = {}, accessToken?: string | null) => {
    const headers: Record<string, string> = {}
    if (body !== undefined) headers['Content-Type'] = 'application/json'
    if (accessToken) headers.Authorization = `Bearer ${accessToken}`

    const response = await fetchFn(`${baseUrl}${path}`, {
      method,
      headers,
      body: body === undefined ? undefined : JSON.stringify(body),
    })
    if (!response.ok) throw new ApiError(response.status, `${method} ${path} failed with ${response.status}`)

    const text = await response.text()
    return (text ? JSON.parse(text) : undefined) as T
  }
}

/**
 * Sends the session's access token and, on a 401, refreshes once and retries.
 * A failed refresh signs the session out, which sends the UI back to the login page.
 */
export function createAuthorizedFetch(fetchJson: FetchJson, session: Session): AuthorizedFetch {
  return async <T>(path: string, options?: RequestOptions) => {
    try {
      return await fetchJson<T>(path, options, await session.getAccessToken())
    } catch (error) {
      if (!isUnauthorized(error) || !(await session.refresh())) throw error
      return fetchJson<T>(path, options, await session.getAccessToken())
    }
  }
}

export const isUnauthorized = (error: unknown) => error instanceof ApiError && error.status === 401
