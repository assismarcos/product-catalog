import { afterEach, describe, expect, it, vi } from 'vitest'
import { ApiError, http } from '@/api/http'

function respondWith(status: number, body?: unknown, contentType = 'application/json') {
  const init: ResponseInit = { status, headers: body === undefined ? {} : { 'Content-Type': contentType } }
  const fetchMock = vi
    .fn<typeof fetch>()
    .mockResolvedValue(new Response(body === undefined ? null : JSON.stringify(body), init))
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

async function failureOf(request: Promise<unknown>): Promise<ApiError> {
  const error = await request.then(
    () => undefined,
    (e: unknown) => e,
  )
  expect(error).toBeInstanceOf(ApiError)
  return error as ApiError
}

afterEach(() => {
  vi.unstubAllGlobals()
})

describe('http', () => {
  it('get_WhenResponseIsOk_ReturnsParsedJson', async () => {
    // Arrange
    const fetchMock = respondWith(200, [{ id: 1, name: 'Print Products' }])

    // Act
    const result = await http.get('/categories/tree')

    // Assert
    expect(result).toEqual([{ id: 1, name: 'Print Products' }])
    expect(fetchMock).toHaveBeenCalledWith('/api/categories/tree', expect.objectContaining({ method: 'GET' }))
  })

  it('post_WithBody_SendsJsonToTheRelativeApiUrl', async () => {
    // Arrange
    const fetchMock = respondWith(201, { id: 8, name: 'Signage', parentId: 1, level: 2 })

    // Act
    await http.post('/categories', { name: 'Signage', parentId: 1 })

    // Assert
    const [url, init] = fetchMock.mock.calls[0] as [string, RequestInit]
    expect(url).toBe('/api/categories')
    expect(init.method).toBe('POST')
    expect(init.body).toBe(JSON.stringify({ name: 'Signage', parentId: 1 }))
    expect(new Headers(init.headers).get('Content-Type')).toBe('application/json')
  })

  it('delete_WhenResponseIs204_ReturnsUndefined', async () => {
    // AC-6
    respondWith(204)

    const result = await http.delete('/categories/7')

    expect(result).toBeUndefined()
  })

  it('post_WhenProblemDetails409_ThrowsApiErrorWithStatusCodeAndDetail', async () => {
    // AC-2
    const problem = {
      status: 409,
      title: 'Category name taken',
      detail: "A category named 'Business' already exists.",
      code: 'category.name_taken',
    }
    respondWith(409, problem, 'application/problem+json')

    const error = await failureOf(http.post('/categories', { name: 'business', parentId: null }))

    expect(error.status).toBe(409)
    expect(error.code).toBe('category.name_taken')
    expect(error.detail).toBe(problem.detail)
    expect(error.message).toBe(problem.detail)
    expect(error.errors).toEqual({})
  })

  it('post_WhenValidationProblem400_KeepsTheFieldErrors', async () => {
    // AC-1
    const problem = {
      status: 400,
      title: 'One or more validation errors occurred.',
      code: 'validation',
      errors: { Name: ['The Name field is required.'] },
    }
    respondWith(400, problem, 'application/problem+json')

    const error = await failureOf(http.post('/categories', { name: '', parentId: null }))

    expect(error.status).toBe(400)
    expect(error.code).toBe('validation')
    expect(error.errors).toEqual({ Name: ['The Name field is required.'] })
  })

  it('get_WhenErrorBodyIsNotProblemDetails_ThrowsApiErrorWithTheStatus', async () => {
    const badGateway = new Response('<html>Bad Gateway</html>', { status: 502 })
    vi.stubGlobal('fetch', vi.fn<typeof fetch>().mockResolvedValue(badGateway))

    const error = await failureOf(http.get('/products'))

    expect(error.status).toBe(502)
    expect(error.code).toBe('unexpected')
  })

  it('get_WhenServerIsUnreachable_ThrowsApiError', async () => {
    vi.stubGlobal('fetch', vi.fn<typeof fetch>().mockRejectedValue(new TypeError('Failed to fetch')))

    const error = await failureOf(http.get('/products'))

    expect(error.status).toBe(0)
    expect(error.code).toBe('unexpected')
  })
})
