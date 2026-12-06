import type { ProblemDetails } from './types'

// Relative URL: Vite proxies /api in dev and nginx does in Docker, so no CORS is needed (DD-03 §4).
const BASE_URL = '/api'

// Used when a failure carries no ProblemDetails code (proxy error page, server unreachable).
const UNEXPECTED_CODE = 'unexpected'

type Method = 'GET' | 'POST' | 'PUT' | 'DELETE'

export class ApiError extends Error {
  readonly status: number
  readonly code: string
  readonly detail: string | undefined
  readonly errors: Record<string, string[]>

  constructor(status: number, problem: ProblemDetails) {
    super(problem.detail ?? problem.title ?? `Request failed with status ${status}.`)
    this.name = 'ApiError'
    this.status = status
    this.code = problem.code ?? UNEXPECTED_CODE
    this.detail = problem.detail
    this.errors = problem.errors ?? {}
  }
}

function parseProblem(text: string): ProblemDetails {
  try {
    const parsed: unknown = JSON.parse(text)
    return typeof parsed === 'object' && parsed !== null ? (parsed as ProblemDetails) : {}
  } catch {
    return {}
  }
}

async function request<T>(method: Method, path: string, body?: unknown): Promise<T> {
  const headers: Record<string, string> = { Accept: 'application/json' }
  if (body !== undefined) headers['Content-Type'] = 'application/json'

  let response: Response
  try {
    response = await fetch(BASE_URL + path, {
      method,
      headers,
      body: body === undefined ? undefined : JSON.stringify(body),
    })
  } catch {
    // fetch rejects only when no response arrived; callers still get the one error type they handle.
    throw new ApiError(0, { title: 'Network error', detail: 'The server could not be reached.' })
  }

  const text = await response.text()
  if (!response.ok) throw new ApiError(response.status, parseProblem(text))
  return (text ? JSON.parse(text) : undefined) as T
}

export const http = {
  get: <T>(path: string) => request<T>('GET', path),
  post: <T>(path: string, body: unknown) => request<T>('POST', path, body),
  put: <T>(path: string, body: unknown) => request<T>('PUT', path, body),
  delete: (path: string) => request<void>('DELETE', path),
}
